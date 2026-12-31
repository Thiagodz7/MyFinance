using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyFinance.Identity;
using MyFinance.Shared.DTOs;

namespace MyFinance.API.Controllers
{
    /// <summary>
    /// Estatísticas administrativas AGREGADAS de usuários.
    /// Só quem está na role "Admin" acessa. A resposta contém apenas
    /// contagens — nenhum dado pessoal, financeiro ou lista de usuários.
    /// O token pessoal somente leitura (X-Api-Key) não alcança esta rota:
    /// ela está fora da allowlist daquele esquema e ele não emite role.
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
    }
}
