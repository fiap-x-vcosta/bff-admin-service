# bff-admin-service

BFF do backoffice (`bff-admin`) do sistema FIAP X. Org [`fiap-x-vcosta`](https://github.com/fiap-x-vcosta).

Canon de produto: [`docs`](https://github.com/fiap-x-vcosta/docs) (RNF04, RF25–RF28, [ADR 009](https://github.com/fiap-x-vcosta/docs/blob/main/adrs/009-backoffice-bff-dedicado.md)). Entrada pública prevista: Gateway do GKE em `api.vcosta-fiap.online` path **`/bff-admin`**.

## Escopo

- API HTTP pública do backoffice; agrega `autenticacao` e `assinatura` via HTTP interno
- Todas as rotas de produto exigem `role=admin`; login com conta sem `role=admin` responde **403**
- Listagem de usuários devolve o **plano** vigente; falha parcial de limites → `plano: null`
- **Sem** Cloud SQL, Pub/Sub, Redis ou buckets de mídia
- Smoke GCP via [`e2e`](https://github.com/fiap-x-vcosta/e2e) (`demo-up` / `demo-down`)
- Collection Requestly: [`docs/requestly/bff-admin.requestly.json`](docs/requestly/bff-admin.requestly.json) (var `bffAdminBaseUrl`; collection **sem** `environments`)

## PathBase e contrato HTTP

A API usa `UsePathBase("/bff-admin")`.

| Método | Path público | Notas |
|--------|--------------|--------|
| GET | `/bff-admin/health` | Liveness, anônimo |
| POST | `/bff-admin/auth/login` | Proxy → `autenticacao`; credencial inválida repassa o status; `role≠admin` → **403** sem token |
| GET | `/bff-admin/usuarios?limit&cursor&email` | JWT + `role=admin`; lista `autenticacao` + plano via `GET /system/assinatura/limites/{userId}` |
| PUT | `/bff-admin/usuarios/{userId}/plano` | JWT + `role=admin`; body `{ "plano": "padrao" }` |
| GET | `/bff-admin/planos` | JWT + `role=admin` |
| GET | `/bff-admin/planos/{nome}` | JWT + `role=admin` |
| POST | `/bff-admin/planos` | JWT + `role=admin` |
| PUT | `/bff-admin/planos/{nome}` | JWT + `role=admin`; substitui os 5 limites |
| DELETE | `/bff-admin/planos/{nome}` | JWT + `role=admin`; `204`; `409` se houver assinante |

Sem token → **401**. Token com `role=user` → **403**. Sem proxy de registro nem de JWKS.

### CORS

Origem de Production: só `https://admin.vcosta-fiap.online`. Headers: `Authorization`, `Content-Type`. Métodos: `GET`, `POST`, `PUT`, `DELETE`. Sem cookies.

### Rate limit

ASP.NET, por IP, **300 req / 60 s** nas rotas de produto — `429` com Problem Details. `/health` fica de fora.

## Layout

Clean Architecture: `Domain` ← `Application` ← `Infrastructure` / `Api`. Controllers em `Business/`.

## Local

Pré-requisito: `autenticacao` em `:8081` (seed admin) e `assinatura` em `:8088`.

```bash
cp .env.example .env
export NUGET_AUTH_TOKEN=…  # PAT read:packages
dotnet restore bff-admin-service.sln
dotnet run --project src/Api/Api.csproj
curl -fsS http://localhost:8089/bff-admin/health
```

Compose com imagem (profile `app`, porta **8089**):

```bash
export NUGET_AUTH_TOKEN=…
docker compose --profile app up -d --build
curl -fsS http://localhost:8089/bff-admin/health
```

Requestly: importe a collection e defina `bffAdminBaseUrl=http://localhost:8089/bff-admin`. Login admin grava `token` no environment da workspace.

## Testes

```bash
export NUGET_AUTH_TOKEN=… # se necessário
dotnet test tests/UnitTests/UnitTests.csproj -c Release \
  /p:CollectCoverage=true \
  /p:CoverletOutputFormat=cobertura \
  /p:CoverletOutput=../../test-results/coverage/coverage \
  /p:ExcludeByFile=**/Program.cs%2c**/ServiceCollectionExtensions.cs%2c**/WebApplicationExtensions.cs \
  /p:Threshold=80 \
  /p:ThresholdType=line%2Cbranch \
  /p:ThresholdStat=minimum
dotnet test tests/IntegrationTests/IntegrationTests.csproj -c Release
```

## CI

- `ci-dotnet` no PR via [`actions`](https://github.com/fiap-x-vcosta/actions); SonarCloud também no `push` da `main`
- Projeto SonarCloud: `fiap-x-vcosta_bff-admin-service`

## Restore com `building-blocks`

Autentique o feed GitHub Packages da org (PAT com `read:packages`, sem commitar o token):

```bash
dotnet nuget add source https://nuget.pkg.github.com/fiap-x-vcosta/index.json \
  --name github \
  --username SEU_USUARIO_GITHUB \
  --password SEU_PAT \
  --store-password-in-clear-text
```

O `nuget.config` mapeia o pacote `building-blocks` para o feed `github`.
