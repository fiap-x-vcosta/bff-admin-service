# Guia para agentes — `bff-admin-service` (FIAP X)

BFF do backoffice do sistema FIAP X (`bff-admin`). Org [`fiap-x-vcosta`](https://github.com/fiap-x-vcosta).

## Antes de mudar código

1. Não inventar requisito fora do [`docs`](https://github.com/fiap-x-vcosta/docs) + decisões já publicadas na org.
2. **Git:** nunca commit/push direto em `main` — branch → PR → merge humano (ver [`.cursor/rules/git-workflow.mdc`](.cursor/rules/git-workflow.mdc)).
3. Naming: proibida a string que combina o produto com “videos” em camel/kebab/snake. Preferir `fiap-x`, `processamento`, `midia`, `frames`, `bff-admin`.
4. README autocontido na org — sem links para material fora do Git da org.
5. Canon de produto: [`fiap-x-vcosta/docs`](https://github.com/fiap-x-vcosta/docs).

## Layout

| Peça | Papel |
|------|--------|
| `src/Domain` | Exceptions de domínio (sem SQL) |
| `src/Application` | Options, ports, MediatR |
| `src/Infrastructure` | Gateways HTTP tipados |
| `src/Api` | Controllers `Business/`, PathBase `/bff-admin`, JWT, Problem Details |
| `tests/UnitTests` | Unitários (gate Coverlet 80% line/branch) |
| `tests/IntegrationTests` | HTTP health sob `/bff-admin` |
| `terraform/` | Cloud Armor `bff-admin-armor` + SM `bff-admin-service-app-config` |
| `k8s/` | Deployment/Service/`HTTPRoute`/`GCPBackendPolicy`/`HealthCheckPolicy` `bff-admin`; KSA `bff-admin-service` |
| `Dockerfile` | BuildKit + secret `nuget_token` |
| `docker-compose.yml` | API (profile `app`, porta 8089) |
| `docs/requestly/` | Collection **sem** `environments` |
| `.github/workflows/` | `ci-dotnet` + `ci-terraform`; `build-push`; `deploy` / `tf-*` manuais |
| `nuget.config` | `building-blocks` → GitHub Packages (`%NUGET_AUTH_TOKEN%`) |

Dependências apontam para dentro. Sem comentários narrativos em C#. Sem Cloud SQL, Pub/Sub ou Redis. Apply/destroy/deploy GCP só com confirmação humana. Smoke canônico via e2e.

## Regras canônicas (resumo)

- PathBase público `/bff-admin`; rotas de produto sem prefixo de nome de repo
- Login com conta sem `role=admin` → **403**; demais rotas de produto exigem JWT + `role=admin`
- Account id / KSA / imagem: `bff-admin-service`; Service k8s: `bff-admin`
- Rate limit: Armor só `/bff-admin/auth/*`; produto via rate limiter ASP.NET (429 com CORS); local sem Armor
- Sem smoke próprio — smoke via [`e2e`](https://github.com/fiap-x-vcosta/e2e)

## Comandos

```bash
export NUGET_AUTH_TOKEN=… # PAT read:packages
dotnet restore bff-admin-service.sln
dotnet build bff-admin-service.sln -c Release
dotnet test tests/UnitTests/UnitTests.csproj -c Release \
  /p:CollectCoverage=true \
  /p:CoverletOutputFormat=cobertura \
  /p:CoverletOutput=../../test-results/coverage/coverage \
  /p:Include=[Domain]*%2c[Application]*%2c[Infrastructure]*%2c[Api]* \
  /p:ExcludeByFile=**/Program.cs%2c**/ServiceCollectionExtensions.cs%2c**/WebApplicationExtensions.cs \
  /p:Threshold=80 \
  /p:ThresholdType=line%2Cbranch \
  /p:ThresholdStat=minimum
dotnet test tests/IntegrationTests/IntegrationTests.csproj -c Release

cd terraform
terraform fmt -check
terraform init -backend=false
terraform validate
```
