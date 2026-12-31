# Estatísticas de usuários para o Admin (menu Sistema)

Área administrativa mínima para o dono do sistema saber quantos usuários
o MyFinance tem e quantos estão ativos — **sem expor dados de nenhum
cliente**.

## O que a tela mostra

Menu **Configurações → Sistema** (rota `/sistema`), visível só para quem
está na role `Admin`. Cards com contagens agregadas:

- Total de usuários cadastrados
- Contas habilitadas (`Ativo = true`)
- Novos cadastros nos últimos 30 dias (por `CriadoEm`)
- Ativos nos últimos 7 / 30 / 90 dias (por `UltimoAcessoEm`)
- Usuários por plano (`PlanoAtual` → contagem)

Abaixo dos cards, a **lista de usuários cadastrados**, com busca por
e-mail (trecho, sem diferenciar maiúsculas). Por usuário, SOMENTE:

- E-mail
- Último acesso (`UltimoAcessoEm`; "Nunca acessou" quando nulo)
- Plano (`PlanoAtual`, normalizado: vazio/espaços aparece como `Free`,
  mesma regra das estatísticas)
- Data de cadastro (`CriadoEm`; cadastros anteriores a esta versão
  guardam a data padrão da migration e aparecem como desconhecida)
- Habilitado (`Ativo`)

Ordem da lista: último acesso mais recente primeiro; quem nunca
acessou vai por último (desempate pelo cadastro mais recente).

## Privacidade — o que retorna e o que NUNCA retorna

O endpoint `GET /api/Admin/Estatisticas` devolve **somente** o DTO
`AdminEstatisticasDto`, que contém apenas inteiros e um dicionário
plano → contagem. Ele nunca retorna, em nenhum campo:

- nome, e-mail, CPF, CNPJ, telefone ou data de nascimento de qualquer usuário;
- lista de usuários (nem IDs);
- contas, lançamentos, categorias, valores ou saldos de ninguém.

O endpoint `GET /api/Admin/Usuarios` (parâmetro opcional `busca`,
trecho do e-mail) devolve a lista de `AdminUsuarioDto`, com **somente**
os cinco campos cadastrais aprovados pelo dono do sistema: e-mail,
último acesso, plano, data de cadastro e habilitado. É a única rota da
área Admin que expõe e-mails, e só para a role `Admin` — é assim por
decisão expressa do dono, que precisa saber quem está cadastrado. Ele
nunca retorna, em nenhum campo:

- nome, CPF, CNPJ, telefone ou data de nascimento de qualquer usuário;
- IDs de usuário;
- contas, lançamentos, categorias, valores ou saldos de ninguém
  (nenhum dado financeiro, em nenhuma hipótese).

Proteções de acesso:

- `[Authorize(Roles = "Admin")]` no controller: sem login → 401; logado
  sem a role → 403.
- As roles passam a viajar no JWT (`role`) no login; sem role no token,
  ninguém chega ao endpoint nem vê o menu (`AuthorizeView Roles="Admin"`
  no layout + `[Authorize(Roles = "Admin")]` na página).
- O token pessoal somente leitura da assistente (Mira, `X-Api-Key`) **não**
  alcança esta rota: ela está fora da allowlist daquele esquema, ele não
  emite role alguma, e o middleware de último acesso o ignora — o uso da
  assistente não conta como acesso de nenhum usuário.

## Como os dados nascem

- `ApplicationUser.CriadoEm` (DateTime, UTC): setado no cadastro
  (`POST /api/Auth/nova-conta`). Usuários anteriores a esta versão ficam
  com o valor padrão da migration (0001-01-01) — não contam como "novos".
- `ApplicationUser.UltimoAcessoEm` (DateTime?, UTC): atualizado no login
  com sucesso e, com **throttle de 6 horas**, pelo middleware
  `RegistroUltimoAcessoMiddleware` em requisições autenticadas via JWT.
  Falha nesse registro é só logada e nunca derruba a requisição.

> **Ressalva importante:** "ativos nos últimos 7/30/90 dias" só conta a
> partir do deploy desta versão. Não existe histórico de acesso anterior,
> então os primeiros dias subestimam a atividade real.

## Como promover o Thiago a Admin (passo único, fora do código)

Nenhum e-mail é hardcoded. A promoção é um passo manual único no banco
de produção, **depois do deploy** (as tabelas de roles já são do
ASP.NET Identity). Executar no banco do MyFinance, conferindo antes o
e-mail da conta do dono:

```sql
-- 1) Criar a role, se ainda não existir
INSERT INTO AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
SELECT NEWID(), 'Admin', 'ADMIN', NEWID()
WHERE NOT EXISTS (SELECT 1 FROM AspNetRoles WHERE NormalizedName = 'ADMIN');

-- 2) Vincular o usuário dono à role (trocar pelo e-mail dele)
INSERT INTO AspNetUserRoles (UserId, RoleId)
SELECT u.Id, r.Id
FROM AspNetUsers u, AspNetRoles r
WHERE u.NormalizedEmail = 'EMAIL_DO_DONO' AND r.NormalizedName = 'ADMIN'
  AND NOT EXISTS (SELECT 1 FROM AspNetUserRoles ur
                  WHERE ur.UserId = u.Id AND ur.RoleId = r.Id);
```

Depois disso, **sair e entrar de novo** no app: a role só entra no JWT
emitido num login novo. O menu Sistema aparece e o endpoint libera.

## Rollback

Antes do merge: backup do banco de produção (padrão dos planos
anteriores), porque o merge dispara deploy automático e a API aplica a
migration do Identity na subida.

Se precisar voltar:

1. Reverter o merge na `master` (novo deploy com o código anterior).
2. A migration `AdicionarCriadoEmUltimoAcessoUsuario` tem `Down` que
   remove as duas colunas (`CriadoEm`, `UltimoAcessoEm`) de `AspNetUsers`;
   aplicá-la via `dotnet ef database update <migration-anterior>` no
   `SecurityDbContext`, ou restaurar o backup pré-deploy.
3. A role `Admin` criada manualmente pode ficar no banco sem efeito
   (o código antigo ignora roles) ou ser removida de `AspNetUserRoles`/
   `AspNetRoles`.

## Validação desta entrega

- Build Release da solution: 0 erros.
- Testes automatizados (`MyFinance.Tests`): contrato do DTO (nenhum campo
  pessoal), autorização do endpoint (sem role → 403; anônimo → 401;
  Admin → 200 com só contagens) e agregação correta das contagens.
  A lista de usuários tem a mesma cobertura: autorização (401/403/200),
  contrato do `AdminUsuarioDto` (só os cinco campos aprovados), campos
  corretos dos usuários semeados (incl. plano normalizado) e filtro da
  busca por e-mail.
  No ambiente da Mira o `dotnet test` (vstest) não roda — o canal TCP de
  loopback do testhost é bloqueado pela sandbox —, então os mesmos
  cenários foram executados e aprovados num harness de console equivalente
  (mesma factory, mesmos bancos em memória, mesmas asserções: 19/19).
- Migration gerada pela ferramenta (`dotnet ef`), Up com só as 2 colunas
  novas e Down removendo as 2; `has-pending-model-changes` limpo.
- Não validado aqui: inspeção visual renderizada da página e migration
  aplicada em SQL Server real (só em banco em memória nos testes).
