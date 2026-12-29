using MediatR;
using MyFinance.Application.DTOs;
using MyFinance.Application.Queries;
using MyFinance.Domain.Interfaces;

namespace MyFinance.Application.Handlers
{
    public class ObterCategoriasHandler : IRequestHandler<ObterCategoriasQuery, IEnumerable<CategoriaDto>>
    {
        private readonly ICategoriaRepository _repository;

        public ObterCategoriasHandler(ICategoriaRepository repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<CategoriaDto>> Handle(ObterCategoriasQuery request, CancellationToken cancellationToken)
        {
            var categorias = await _repository.GetAllAsync();

            // Categorias de sistema ("Outros") são ocultas da lista comum.
            var listaCategoriasDto = categorias
                .Where(c => !c.EhSistema)
                .Select(c => new CategoriaDto
            {
                Id = c.Id,
                Nome = c.Nome,
                Tipo = c.Tipo.ToString(),
                Ativo = c.Ativo,
                EhSistema = c.EhSistema
            });

             if (request.ApenasAtivos)
             {
                 listaCategoriasDto.Where(c => c.Ativo);
             }

             return listaCategoriasDto;
        }
    }
}