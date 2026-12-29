using MyFinance.Domain.Interfaces;

namespace MyFinance.Domain.Entities
{
    public class Categoria : BaseEntity, IEntityComDono
    {
        public string Nome { get; private set; } = string.Empty;
        public TipoCategoria Tipo { get; set; }
        public bool Ativo { get; private set; }
        public bool EhSistema { get; private set; }
        public string UserId { get; private set; } = string.Empty;
        public Categoria(string nome, TipoCategoria tipo)
        {
            if (string.IsNullOrWhiteSpace(nome))
                throw new Exception("O nome da categoria é obrigatório.");

            if((int)tipo < 0 || (int)tipo > 1)
                throw new Exception("Tipo de categoria inválido.");

            Nome = nome;
            Tipo = tipo;
            Ativo = true;
        }

        // Categoria de sistema "Outros": criada sob demanda, por usuário e por tipo.
        // É oculta dos fluxos comuns e não pode ser editada, inativada ou excluída.
        public static Categoria CriarCategoriaSistema(TipoCategoria tipo)
        {
            if ((int)tipo < 0 || (int)tipo > 1)
                throw new Exception("Tipo de categoria inválido.");

            return new Categoria
            {
                Nome = "Outros",
                Tipo = tipo,
                Ativo = true,
                EhSistema = true
            };
        }

        public void Atualizar(string nome, TipoCategoria tipo)
        {
            if (EhSistema)
                throw new Exception("A categoria de sistema não pode ser editada.");

            Nome = nome;
            Tipo = tipo;
        }

        public void AlterarStatus(bool ativo)
        {
            if (EhSistema)
                throw new Exception("A categoria de sistema não pode ser inativada.");

            Ativo = ativo;
        }

        public void AssociarUsuario(string userId)
        {
            if (string.IsNullOrEmpty(UserId))
            {
                UserId = userId;
            }
        }

        protected Categoria() { } 
    }

    public enum TipoCategoria
    {
        Receita,
        Despesa
    }
}
