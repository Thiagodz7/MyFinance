using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyFinance.Application.Queries;

namespace MyFinance.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class DashboardController : ControllerBase
    {
        private readonly IMediator _mediator;

        public DashboardController(IMediator mediator)
        {
            _mediator = mediator;
        }

        // Parâmetros opcionais: sem nenhum deles, o comportamento é o histórico
        // (mês/ano atuais, sem filtros).
        [HttpGet("{contaId}")]
        public async Task<IActionResult> ObterDashboard(
            Guid contaId,
            [FromQuery] int? mes,
            [FromQuery] int? ano,
            [FromQuery] string? tipo,
            [FromQuery] string? situacao,
            [FromQuery] Guid? categoriaId)
        {
            var result = await _mediator.Send(new ObterDashboardQuery(contaId, mes, ano, tipo, situacao, categoriaId));
            return Ok(result);
        }
    }
}
