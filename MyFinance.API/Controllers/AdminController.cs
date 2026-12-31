using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyFinance.Identity;
using MyFinance.Shared.DTOs;

namespace MyFinance.API.Controllers
{
    /// <summary>
    /// Área administrativa de usuários: estatísticas AGREGADAS e a
    /// lista de cadastrados. Só quem está na role "Admin" acessa.
    /// As estatísticas contêm apenas contagens; a lista contém somente
    /// os cinco campos cadastrais aprovados (e-mail, último acesso,
    /// plano, data de cadastro e habilitado) — nenhum dado financeiro
    /// (contas, lançamentos, valores) em nenhuma das rotas.
    /// O token pessoal somente leitura (X-Api-Key) não alcança estas
    /// rotas: elas estão fora da allowlist daquele esquema e ele não
    /// emite role.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class AdminController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        [HttpGet("Estatisticas")]
        public async Task<ActionResult<AdminEstatisticasDto>> ObterEstatisticas()
        {
            var agora = DateTime.UtcNow;
            var desde7 = agora.AddDays(-7);
            var desde30 = agora.AddDays(-30);
            var desde90 = agora.AddDays(-90);

            var usuarios = _userManager.Users;

            // Grupos crus por plano, ainda sem normalizar a chave.
            var gruposPorPlano = await usuarios
                .GroupBy(u => u.PlanoAtual)
                .Select(g => new { Plano = g.Key, Total = g.Count() })
                .ToListAsync();

            var dto = new AdminEstatisticasDto
            {
                TotalUsuarios = await usuarios.CountAsync(),
                UsuariosHabilitados = await usuarios.CountAsync(u => u.Ativo),
                AtivosUltimos7Dias = await usuarios.CountAsync(u => u.UltimoAcessoEm >= desde7),
                AtivosUltimos30Dias = await usuarios.CountAsync(u => u.UltimoAcessoEm >= desde30),
                AtivosUltimos90Dias = await usuarios.CountAsync(u => u.UltimoAcessoEm >= desde90),
                NovosCadastrosUltimos30Dias = await usuarios.CountAsync(u => u.CriadoEm >= desde30),
                // A normalização (nulo/vazio -> "Free") acontece DEPOIS do
                // agrupamento cru, somando os grupos que caem na mesma
                // chave. Normalizar só na chave do ToDictionaryAsync
                // quebrava em produção: plano nulo/vazio e "Free" eram
                // dois grupos distintos virando a mesma chave "Free"
                // (ArgumentException: "An item with the same key has
                // already been added. Key: Free").
                UsuariosPorPlano = gruposPorPlano
                    .GroupBy(x => string.IsNullOrWhiteSpace(x.Plano) ? "Free" : x.Plano.Trim())
                    .ToDictionary(g => g.Key, g => g.Sum(x => x.Total))
            };

            return Ok(dto);
        }

        /// <summary>
        /// Lista de usuários cadastrados, só com os campos cadastrais
        /// aprovados (AdminUsuarioDto). Busca opcional por trecho do
        /// e-mail (sem diferenciar maiúsculas). Ordem: último acesso
        /// mais recente primeiro; quem nunca acessou vai por último
        /// (desempate pelo cadastro mais recente).
        /// </summary>
        [HttpGet("Usuarios")]
        public async Task<ActionResult<List<AdminUsuarioDto>>> ObterUsuarios(
            [FromQuery] string? busca)
        {
            var query = _userManager.Users.AsQueryable();

            if (!string.IsNullOrWhiteSpace(busca))
            {
                var termo = busca.Trim().ToLower();
                query = query.Where(u => u.Email != null
                    && u.Email.ToLower().Contains(termo));
            }

            var usuarios = await query
                .OrderByDescending(u => u.UltimoAcessoEm)
                .ThenByDescending(u => u.CriadoEm)
                .Select(u => new
                {
                    u.Email,
                    u.UltimoAcessoEm,
                    u.PlanoAtual,
                    u.CriadoEm,
                    u.Ativo
                })
                .ToListAsync();

            // Mesma normalização das estatísticas (PR #15): plano
            // nulo/vazio/só espaços é exibido como "Free".
            var lista = usuarios
                .Select(u => new AdminUsuarioDto
                {
                    Email = u.Email ?? string.Empty,
                    UltimoAcessoEm = u.UltimoAcessoEm,
                    PlanoAtual = string.IsNullOrWhiteSpace(u.PlanoAtual)
                        ? "Free"
                        : u.PlanoAtual.Trim(),
                    CriadoEm = u.CriadoEm,
                    Habilitado = u.Ativo
                })
                .ToList();

            return Ok(lista);
        }
    }
}
