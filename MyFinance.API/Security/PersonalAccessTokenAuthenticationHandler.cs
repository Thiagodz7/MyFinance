using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MyFinance.Identity.SecurityContext;
using System.Security.Claims;
using System.Text.Encodings.Web;

namespace MyFinance.API.Security
{
    /// <summary>
    /// Autentica tokens pessoais somente leitura.
    /// O token pertence a exatamente um usuário e as claims emitidas carregam o
    /// UserId desse dono, preservando os filtros globais por usuário do AppDbContext.
    /// Qualquer método diferente de GET/HEAD é recusado neste esquema.
    /// </summary>
    public class PersonalAccessTokenAuthenticationHandler
        : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        private readonly SecurityDbContext _securityDbContext;

        public PersonalAccessTokenAuthenticationHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            SecurityDbContext securityDbContext)
            : base(options, logger, encoder)
        {
            _securityDbContext = securityDbContext;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue(PersonalAccessTokenDefaults.HeaderName, out var values))
            {
                return AuthenticateResult.NoResult();
            }

            if (!HttpMethods.IsGet(Request.Method) && !HttpMethods.IsHead(Request.Method))
            {
                Logger.LogWarning("PAT recusado: método {Method} não é leitura.", Request.Method);
                return AuthenticateResult.Fail("Personal access tokens are read-only.");
            }

            // Allowlist deliberadamente pequena: dados financeiros de leitura.
            // Perfil (CPF/CNPJ etc.) e gerenciamento de tokens ficam fora.
            var path = Request.Path.Value ?? string.Empty;
            var allowed = new[] { "/api/Contas", "/api/Categorias", "/api/Dashboard", "/api/Lancamentos" }
                .Any(prefix => path.Equals(prefix, StringComparison.OrdinalIgnoreCase) ||
                               path.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase));
            if (!allowed)
            {
                Logger.LogWarning("PAT recusado: rota {Path} fora da allowlist.", path);
                return AuthenticateResult.Fail("Personal access token scope does not allow this endpoint.");
            }

            var token = values.ToString().Trim();
            if (!token.StartsWith(PersonalAccessTokenDefaults.TokenPrefix, StringComparison.Ordinal))
            {
                Logger.LogWarning("PAT recusado: prefixo inválido.");
                return AuthenticateResult.Fail("Invalid personal access token.");
            }

            var hash = PersonalAccessTokenHasher.Hash(token);
            Logger.LogInformation("PAT recebido para {Method} {Path}; hash começa com {HashPrefix}.", Request.Method, path, hash[..8]);
            var now = DateTime.UtcNow;
            var accessToken = await _securityDbContext.PersonalAccessTokens
                .FirstOrDefaultAsync(x =>
                    x.TokenHash == hash &&
                    x.RevokedAtUtc == null &&
                    x.ExpiresAtUtc > now);

            if (accessToken is null)
            {
                Logger.LogWarning("PAT recusado: token não encontrado, expirado ou revogado.");
                return AuthenticateResult.Fail("Invalid, expired or revoked personal access token.");
            }

            accessToken.LastUsedAtUtc = now;
            await _securityDbContext.SaveChangesAsync();

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, accessToken.UserId),
                new Claim(PersonalAccessTokenDefaults.ScopeClaimType, PersonalAccessTokenDefaults.ReadOnlyScope),
                new Claim("auth_method", PersonalAccessTokenDefaults.AuthenticationScheme)
            };
            var identity = new ClaimsIdentity(claims, Scheme.Name);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, Scheme.Name);
            Logger.LogInformation("PAT aceito para o usuário dono do token.");
            return AuthenticateResult.Success(ticket);
        }
    }
}
