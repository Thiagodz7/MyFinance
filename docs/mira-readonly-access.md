# Acesso somente leitura para assistente (Mira)

Este recurso cria um token pessoal (`X-Api-Key`) para leitura dos dados
financeiros de **um único usuário**: o dono que criou o token estando
autenticado com seu JWT normal.

## Garantias

- O token guarda apenas o hash SHA-256 no banco; o valor puro aparece uma vez.
- As claims emitidas carregam o `UserId` do dono, então os filtros globais
  por usuário de Contas, Categorias e Lançamentos continuam valendo.
- Somente `GET`/`HEAD` são aceitos com este token.
- Allowlist de rotas: `/api/Contas`, `/api/Categorias`, `/api/Dashboard` e
  `/api/Lancamentos`. Perfil e gerenciamento de tokens ficam fora.
- Criar, listar e revogar tokens exige JWT normal; um token pessoal não
  consegue gerenciar outros tokens.
- Tokens expiram (padrão: 90 dias, máximo: 365) e podem ser revogados.

## Criar um token (após o deploy)

Autenticado como o próprio usuário, via JWT:

```http
POST /api/personal-access-tokens
Authorization: Bearer <jwt-do-usuario>
Content-Type: application/json

{ "name": "Mira - leitura", "expiresInDays": 90 }
```

Guarde o token retornado em um cofre de segredos. Nunca envie por chat,
e-mail ou commit.

## Usar

```http
GET /api/Contas
X-Api-Key: mf_pat_...
```

## Revogar

```http
DELETE /api/personal-access-tokens/{id}
Authorization: Bearer <jwt-do-usuario>
```

## Plano de rollback do deploy

Antes do merge:

1. Registrar o SHA atual da `master`.
2. Fazer backup do banco de produção na VPS.
3. Confirmar que login JWT e `GET /api/Contas` funcionam em produção.

Após o deploy, validar:

1. Login JWT continua funcionando.
2. Token pessoal criado pelo dono lê `GET /api/Contas` com 200.
3. `POST /api/Contas` com token pessoal retorna 401.
4. `GET /api/Perfil` com token pessoal retorna 401.

Se qualquer validação crítica falhar:

1. Revogar os tokens pessoais criados.
2. Reverter o merge na `master` (`git revert -m 1 <merge-sha>`) e fazer push; o GitHub Actions reconstrói e redeploya o código anterior.
3. Não é necessário desfazer a migration: ela apenas cria a tabela `PersonalAccessTokens`, que o código anterior ignora. A tabela pode ser removida depois, com calma, se desejado.
4. Restaurar o backup do banco somente se houver dano a dados existentes, o que esta migration aditiva não deve causar.
