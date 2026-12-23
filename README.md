# bff-admin-service

BFF do backoffice (`bff-admin`) do sistema FIAP X. Org [`fiap-x-vcosta`](https://github.com/fiap-x-vcosta).

Canon de produto: [`docs`](https://github.com/fiap-x-vcosta/docs) (RNF04, [ADR 009](https://github.com/fiap-x-vcosta/docs/blob/main/adrs/009-backoffice-bff-dedicado.md)). Entrada pública prevista: Gateway do GKE em `api.vcosta-fiap.online` path **`/bff-admin`**.

## Escopo

- API HTTP pública do backoffice; agrega `autenticacao` e `assinatura` via HTTP interno
- Todas as rotas de produto exigem `role=admin`; login com conta sem `role=admin` responde **403**
- **Sem** Cloud SQL, Pub/Sub, Redis ou buckets de mídia
- Smoke GCP via [`e2e`](https://github.com/fiap-x-vcosta/e2e) (`demo-up` / `demo-down`)

## PathBase e contrato HTTP

A API usa `UsePathBase("/bff-admin")`.

| Método | Path público | Notas |
|--------|--------------|--------|
| GET | `/bff-admin/health` | Liveness |

## Layout

Clean Architecture: `Domain` ← `Application` ← `Infrastructure` / `Api`. Controllers em `Business/`.

## Local

```bash
export NUGET_AUTH_TOKEN=…  # PAT read:packages
dotnet restore bff-admin-service.sln
dotnet run --project src/Api/Api.csproj
curl -fsS http://localhost:8089/bff-admin/health
```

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
