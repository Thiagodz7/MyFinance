using Microsoft.EntityFrameworkCore;
using MyFinance.Identity.SecurityContext;
using System.Security.Claims;

namespace MyFinance.API.Security
{
    /// <summary>
    /// Atualiza o UltimoAcessoEm do usuário autenticado via JWT, com
    /// throttle: só grava se o último registro tiver 6h ou mais (ou for
    /// nulo). A leitura é por chave primária e a escrita é rara, então o
    /// custo por requisição é desprezível.
    ///
    /// Não roda para o token pessoal somente leitura (X-Api-Key): aquele
    /// esquema emite a claim "auth_method" e fica fora daqui — o uso da
    /// assistente não conta como acesso do dono nem de ninguém.
    /// Qualquer falha aqui é registrada em log e NUNCA derruba a requisição.
    /// </summary>
    public class RegistroUltimoAcessoMiddleware
    {
        private static readonly TimeSpan Throttle = TimeSpan.FromHours(6);

        private readonly RequestDelegate _next;
        private readonly ILogger<RegistroUltimoAcessoMiddleware> _logger;

        public RegistroUltimoAcessoMiddleware(RequestDelegate next, ILogger<RegistroUltimoAcessoMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context, SecurityDbContext securityDbContext)
        {
            try
            {
                var user = context.User;
                var autenticado = user?.Identity?.IsAuthenticated == true;
                var viaTokenPessoal = user?.HasClaim(PersonalAccessTokenDefaults.ScopeClaimType,
                    PersonalAccessTokenDefaults.ReadOnlyScope) == true;

                if (autenticado && !viaTokenPessoal && !context.Request.Path.StartsWithSegments("/api/Auth"))
                {
                    var userId = user!.FindFirst(ClaimTypes.NameIdentifier)?.Value
                                 ?? user.FindFirst("sub")?.Value;

                    if (!string.IsNullOrEmpty(userId))
                    {
                        var agora = DateTime.UtcNow;
                        var usuario = await securityDbContext.Users.FirstOrDefaultAsync(u => u.Id == userId);
                        if (usuario != null &&
                            (usuario.UltimoAcessoEm == null || agora - usuario.UltimoAcessoEm.Value >= Throttle))
                        {
                            usuario.UltimoAcessoEm = agora;
                            await securityDbContext.SaveChangesAsync();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Falha ao registrar último acesso (ignorado).");
            }

            await _next(context);
        }
    }
}
