using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyFinance.API.Security;
using MyFinance.Identity;
using MyFinance.Identity.SecurityContext;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace MyFinance.API.Controllers
{
    /// <summary>
    /// Gerencia tokens pessoais somente leitura do usuário autenticado por JWT.
    /// Um token pessoal nunca pode criar, listar ou revogar outros tokens.
    /// </summary>
    [ApiController]
    [Route("api/personal-access-tokens")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class PersonalAccessTokensController : ControllerBase
    {
        private readonly SecurityDbContext _securityDbContext;

        public PersonalAccessTokensController(SecurityDbContext securityDbContext)
        {
            _securityDbContext = securityDbContext;
        }

        public record CreatePersonalAccessTokenRequest(
            [Required, StringLength(100, MinimumLength = 3)] string Name,
            [Range(1, 365)] int ExpiresInDays = 90);

        [HttpPost]
        public async Task<IActionResult> Create(CreatePersonalAccessTokenRequest request)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized();
            }

            var token = PersonalAccessTokenHasher.CreateToken();
            var accessToken = new PersonalAccessToken
            {
                UserId = userId,
                Name = request.Name.Trim(),
                TokenHash = PersonalAccessTokenHasher.Hash(token),
                ExpiresAtUtc = DateTime.UtcNow.AddDays(request.ExpiresInDays)
            };

            _securityDbContext.PersonalAccessTokens.Add(accessToken);
            await _securityDbContext.SaveChangesAsync();

            return Ok(new
            {
                accessToken.Id,
                accessToken.Name,
                Token = token,
                Scope = PersonalAccessTokenDefaults.ReadOnlyScope,
                accessToken.ExpiresAtUtc,
                Warning = "Guarde este token agora. Ele não será exibido novamente."
            });
        }

        [HttpGet]
        public async Task<IActionResult> List()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized();
            }

            var tokens = await _securityDbContext.PersonalAccessTokens
                .AsNoTracking()
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.CreatedAtUtc)
                .Select(x => new
                {
                    x.Id,
                    x.Name,
                    x.CreatedAtUtc,
                    x.ExpiresAtUtc,
                    x.RevokedAtUtc,
                    x.LastUsedAtUtc
                })
                .ToListAsync();

            return Ok(tokens);
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Revoke(Guid id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized();
            }

            var accessToken = await _securityDbContext.PersonalAccessTokens
                .FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);
            if (accessToken is null)
            {
                return NotFound();
            }

            accessToken.RevokedAtUtc ??= DateTime.UtcNow;
            await _securityDbContext.SaveChangesAsync();
            return NoContent();
        }
    }
}
