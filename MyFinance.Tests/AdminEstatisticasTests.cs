using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using MyFinance.Identity;
using MyFinance.Identity.SecurityContext;
using MyFinance.Infrastructure.Data;
using MyFinance.Shared.DTOs;
using Xunit;

namespace MyFinance.Tests;

/// <summary>
/// Sobe a API de verdade (WebApplicationFactory) com os dois bancos em
/// memória e valida a área Admin de ponta a ponta:
/// anônimo -> 401, usuário comum -> 403, Admin -> 200 só com contagens,
/// e o JSON nunca carrega dado pessoal de nenhum usuário semeado.
/// </summary>
public class AdminEstatisticasTests : IClassFixture<AdminEstatisticasTests.ApiFactory>
{
    private const string SenhaTeste = "Teste@12345";
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public AdminEstatisticasTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public class ApiFactory : WebApplicationFactory<Program>
    {
        private readonly string _banco = Guid.NewGuid().ToString();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("JwtSettings:Segredo", "segredo-de-teste-bem-longo-para-hmac-sha256-0123456789");
            builder.UseSetting("JwtSettings:Emissor", "MyFinance.Tests");
            builder.UseSetting("JwtSettings:Publico", "MyFinance.Tests");

            builder.ConfigureServices(services =>
            {
                // Bancos em memória no lugar do SQL Server.
                services.RemoveAll<DbContextOptions<SecurityDbContext>>();
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<Microsoft.EntityFrameworkCore.Infrastructure.IDbContextOptionsConfiguration<SecurityDbContext>>();
                services.RemoveAll<Microsoft.EntityFrameworkCore.Infrastructure.IDbContextOptionsConfiguration<AppDbContext>>();
                services.AddDbContext<SecurityDbContext>(options =>
                    options.UseInMemoryDatabase($"security-{_banco}"));
                services.AddDbContext<AppDbContext>(options =>
                    options.UseInMemoryDatabase($"app-{_banco}"));

                // Sem RabbitMQ nos testes: o bus do MassTransit não sobe.
                services.RemoveAll<IHostedService>();
            });
        }

        public async Task SemearAsync()
        {
            using var scope = Services.CreateScope();
            var sp = scope.ServiceProvider;

            var security = sp.GetRequiredService<SecurityDbContext>();
            await security.Database.EnsureCreatedAsync();

            var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
            if (!await roleManager.RoleExistsAsync("Admin"))
                await roleManager.CreateAsync(new IdentityRole("Admin"));

            var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();
            if (await userManager.FindByEmailAsync("dono@teste.local") != null) return;

            var agora = DateTime.UtcNow;

            var dono = new ApplicationUser
            {
                UserName = "dono@teste.local",
                Email = "dono@teste.local",
                EmailConfirmed = true,
                NomeCompleto = "Dono Secreto",
                CPF = "11111111111",
                CriadoEm = agora.AddDays(-40),
                UltimoAcessoEm = agora.AddDays(-1)
            };
            await userManager.CreateAsync(dono, SenhaTeste);
            await userManager.AddToRoleAsync(dono, "Admin");

            var comumRecente = new ApplicationUser
            {
                UserName = "comum@teste.local",
                Email = "comum@teste.local",
                EmailConfirmed = true,
                NomeCompleto = "Usuario Comum Secreto",
                CPF = "22222222222",
                CriadoEm = agora.AddDays(-10),
                UltimoAcessoEm = agora.AddDays(-2),
                PlanoAtual = "Free"
            };
            await userManager.CreateAsync(comumRecente, SenhaTeste);

            var inativoAntigo = new ApplicationUser
            {
                UserName = "antigo@teste.local",
                Email = "antigo@teste.local",
                EmailConfirmed = true,
                NomeCompleto = "Usuario Antigo Secreto",
                Ativo = false,
                CriadoEm = agora.AddDays(-200),
                UltimoAcessoEm = agora.AddDays(-120),
                PlanoAtual = "Pro"
            };
            await userManager.CreateAsync(inativoAntigo, SenhaTeste);
        }
    }

    private async Task<string> LoginAsync(string email)
    {
        var response = await _client.PostAsJsonAsync("/api/Auth/entrar",
            new { email, password = SenhaTeste });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadAsStringAsync()).Trim('"');
    }

    [Fact]
    public async Task Anonimo_recebe_401()
    {
        var response = await _client.GetAsync("/api/Admin/Estatisticas");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Usuario_sem_role_Admin_recebe_403()
    {
        await _factory.SemearAsync();
        var token = await LoginAsync("comum@teste.local");

        using var req = new HttpRequestMessage(HttpMethod.Get, "/api/Admin/Estatisticas");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await _client.SendAsync(req);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Admin_recebe_200_so_com_contagens_agregadas()
    {
        await _factory.SemearAsync();
        var token = await LoginAsync("dono@teste.local");

        using var req = new HttpRequestMessage(HttpMethod.Get, "/api/Admin/Estatisticas");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await _client.SendAsync(req);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();

        // Nenhum dado pessoal dos usuários semeados pode aparecer.
        foreach (var proibido in new[]
                 {
                     "Dono Secreto", "Usuario Comum Secreto", "Usuario Antigo Secreto",
                     "dono@teste.local", "comum@teste.local", "antigo@teste.local",
                     "11111111111", "22222222222"
                 })
        {
            Assert.DoesNotContain(proibido, json, StringComparison.OrdinalIgnoreCase);
        }

        var dto = JsonSerializer.Deserialize<AdminEstatisticasDto>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        Assert.NotNull(dto);
        Assert.Equal(3, dto!.TotalUsuarios);
        Assert.Equal(2, dto.UsuariosHabilitados);
        Assert.Equal(2, dto.AtivosUltimos7Dias);
        Assert.Equal(2, dto.AtivosUltimos30Dias);
        Assert.Equal(2, dto.AtivosUltimos90Dias);
        Assert.Equal(1, dto.NovosCadastrosUltimos30Dias);
        Assert.Equal(2, dto.UsuariosPorPlano["Free"]);
        Assert.Equal(1, dto.UsuariosPorPlano["Pro"]);
    }

    [Fact]
    public void Dto_de_estatisticas_nao_tem_nenhum_campo_pessoal()
    {
        var propriedades = typeof(AdminEstatisticasDto).GetProperties()
            .Select(p => p.Name)
            .OrderBy(n => n)
            .ToArray();

        Assert.Equal(new[]
        {
            "AtivosUltimos30Dias",
            "AtivosUltimos7Dias",
            "AtivosUltimos90Dias",
            "NovosCadastrosUltimos30Dias",
            "TotalUsuarios",
            "UsuariosHabilitados",
            "UsuariosPorPlano"
        }, propriedades);

        foreach (var nome in propriedades)
        {
            foreach (var proibido in new[] { "Nome", "Email", "Cpf", "Cnpj", "Telefone", "Usuario", "Lista" })
            {
                // Nomes de contagem com "Usuarios" (TotalUsuarios,
                // UsuariosPorPlano...) são permitidos; dado de um
                // usuário, não. (Correção do guard: StartsWith deixava
                // TotalUsuarios de fora e o teste falhava na master.)
                if (nome.Contains("Usuarios") && proibido == "Usuario") continue;
                Assert.DoesNotContain(proibido, nome, StringComparison.OrdinalIgnoreCase);
            }
        }
    }
}

/// <summary>
/// Regressão do 500 em produção (30/12/2026): usuários legados com
/// PlanoAtual vazio convivendo com usuários "Free" faziam o
/// ToDictionaryAsync do endpoint lançar ArgumentException ("An item
/// with the same key has already been added. Key: Free"), porque o
/// agrupamento era pelo valor cru e a normalização vinha só na chave.
/// O endpoint tem que responder 200 somando vazio + espaços + "Free".
/// (PlanoAtual nulo não é semeável: a coluna é NOT NULL com default
/// "" desde a migration que a criou — legado em produção é "" mesmo.
/// A correção no controller cobre nulo também, por segurança.)
/// </summary>
public class AdminEstatisticasPlanoVazioTests
    : IClassFixture<AdminEstatisticasPlanoVazioTests.ApiFactoryPlanoVazio>
{
    private const string SenhaTeste = "Teste@12345";
    private readonly ApiFactoryPlanoVazio _factory;
    private readonly HttpClient _client;

    public AdminEstatisticasPlanoVazioTests(ApiFactoryPlanoVazio factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public class ApiFactoryPlanoVazio : AdminEstatisticasTests.ApiFactory
    {
        public async Task SemearPlanoVazioAsync()
        {
            using var scope = Services.CreateScope();
            var sp = scope.ServiceProvider;

            var security = sp.GetRequiredService<SecurityDbContext>();
            await security.Database.EnsureCreatedAsync();

            var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
            if (!await roleManager.RoleExistsAsync("Admin"))
                await roleManager.CreateAsync(new IdentityRole("Admin"));

            var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();
            if (await userManager.FindByEmailAsync("admin-plano@teste.local") != null) return;

            // O próprio Admin entra na contagem: plano vazio conta como Free.
            var admin = new ApplicationUser
            {
                UserName = "admin-plano@teste.local",
                Email = "admin-plano@teste.local",
                EmailConfirmed = true,
                NomeCompleto = "Admin Plano Vazio",
                PlanoAtual = ""
            };
            await userManager.CreateAsync(admin, SenhaTeste);
            await userManager.AddToRoleAsync(admin, "Admin");

            var espaco = new ApplicationUser
            {
                UserName = "espaco@teste.local",
                Email = "espaco@teste.local",
                EmailConfirmed = true,
                NomeCompleto = "Usuario Plano Espaco",
                PlanoAtual = "   "
            };
            await userManager.CreateAsync(espaco, SenhaTeste);

            var free = new ApplicationUser
            {
                UserName = "free@teste.local",
                Email = "free@teste.local",
                EmailConfirmed = true,
                NomeCompleto = "Usuario Plano Free",
                PlanoAtual = "Free"
            };
            await userManager.CreateAsync(free, SenhaTeste);

            var pro = new ApplicationUser
            {
                UserName = "pro@teste.local",
                Email = "pro@teste.local",
                EmailConfirmed = true,
                NomeCompleto = "Usuario Plano Pro",
                PlanoAtual = "Pro"
            };
            await userManager.CreateAsync(pro, SenhaTeste);
        }
    }

    private async Task<string> LoginAsync(string email)
    {
        var response = await _client.PostAsJsonAsync("/api/Auth/entrar",
            new { email, password = SenhaTeste });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadAsStringAsync()).Trim('"');
    }

    [Fact]
    public async Task Admin_recebe_200_com_planos_vazio_espaco_e_free_somados()
    {
        await _factory.SemearPlanoVazioAsync();
        var token = await LoginAsync("admin-plano@teste.local");

        using var req = new HttpRequestMessage(HttpMethod.Get, "/api/Admin/Estatisticas");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await _client.SendAsync(req);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var dto = JsonSerializer.Deserialize<AdminEstatisticasDto>(
            await response.Content.ReadAsStringAsync(),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        Assert.NotNull(dto);
        Assert.Equal(4, dto!.TotalUsuarios);
        Assert.Equal(2, dto.UsuariosPorPlano.Count);
        // vazio (Admin) + só espaços + "Free" somados numa chave só.
        Assert.Equal(3, dto.UsuariosPorPlano["Free"]);
        Assert.Equal(1, dto.UsuariosPorPlano["Pro"]);
    }
}
