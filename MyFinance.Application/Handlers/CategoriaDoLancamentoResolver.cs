using MyFinance.Domain.Entities;
using MyFinance.Domain.Interfaces;

namespace MyFinance.Application.Handlers
{
    // Resolve a categoria efetiva de um lançamento (criação e edição).
    // - Categoria informada: precisa existir no escopo do usuário atual
    //   (o repositório aplica o filtro global por UserId) e ter o tipo
    //   compatível com o sinal do valor.
    // - Sem categoria (Guid.Empty): usa a categoria de sistema "Outros"
    //   do tipo do lançamento, criando-a sob demanda para o usuário atual.
    public static class CategoriaDoLancamentoResolver
    {
        public static TipoCategoria TipoDoValor(decimal valor)
        {
            return valor >= 0 ? TipoCategoria.Receita : TipoCategoria.Despesa;
        }

        public static async Task<Categoria> ResolverAsync(
            ICategoriaRepository categoriaRepository,
            Guid categoriaId,
            decimal valor)
        {
            var tipoEsperado = TipoDoValor(valor);

            if (categoriaId != Guid.Empty)
            {
                var categoria = await categoriaRepository.GetByIdAsync(categoriaId);

                if (categoria == null)
                    throw new Exception("Categoria não encontrada.");

                if (categoria.Tipo != tipoEsperado)
                    throw new Exception("A categoria não corresponde ao tipo do lançamento (receita/despesa).");

                return categoria;
            }

            var categoriaSistema = await categoriaRepository.GetCategoriaSistemaAsync(tipoEsperado);

            if (categoriaSistema == null)
            {
                categoriaSistema = Categoria.CriarCategoriaSistema(tipoEsperado);
                await categoriaRepository.AddAsync(categoriaSistema);
            }

            return categoriaSistema;
        }
    }
}
