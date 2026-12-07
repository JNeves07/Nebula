# Deploy da API no Azure Container Apps

O site público continua no GitHub Pages (`https://jneves07.github.io/Nebula/`).
Esta pasta publica apenas a **API** em um host compatível com container/.NET.

## O que este deploy cria

- Azure Container Apps (ingress HTTPS público)
- Azure Files montado em `/data` (persistência do `nebula.db`)
- Log Analytics Workspace
- Storage Account para o compartilhamento de arquivos

O template usa `minReplicas=1` e `maxReplicas=1` de propósito. O Nebula usa SQLite
em arquivo, então manter uma única réplica evita gravações concorrentes no mesmo banco.

## Pré-requisitos

- Conta Azure com permissão para criar recursos (Azure for Students funciona, mas algumas
  regiões/SKUs podem ser limitadas)
- Azure CLI instalado: https://learn.microsoft.com/cli/azure/install-azure-cli
- Python 3 (usado pelo script para gerar segredos)
- A imagem do container publicada (o workflow `.github/workflows/publish-image.yml` publica em GHCR)

## 1. Publicar a imagem

Faça push na `main` (ou rode manualmente o workflow "Publish container image").
Isso publica:

- `ghcr.io/jneves07/nebula:latest`
- `ghcr.io/jneves07/nebula:<sha>`

Confirme que o pacote está público no GitHub (Packages) ou ajuste o deploy para usar
credenciais de registro.

## 2. Login no Azure

```powershell
az login
az account show
```

Se a sua assinatura só permitir regiões específicas, use `brazilsouth` ou `eastus2`
(ajuste o parâmetro `-Location`).

## 3. Deploy

No Windows PowerShell, na raiz do repositório:

```powershell
./deploy/azure/deploy.ps1 `
  -ResourceGroup rg-nebula `
  -Location brazilsouth `
  -Image ghcr.io/jneves07/nebula:latest `
  -CorsAllowedOrigins "https://jneves07.github.io"
```

O script gera `JWT_KEY` e uma senha de seed (se o seed estiver ligado) e imprime os
valores ao final. Guarde-os com segurança.

A saída inclui `appUrl`, `healthUrl` e `swaggerUrl`.

## 4. Validar

```powershell
$base = "https://SEU-APP.azurecontainerapps.io"
curl "$base/health"
python scripts/smoke_api.py --base-url $base --password "SUA_SEED_DEMO_PASSWORD"
```

O smoke test deve terminar com `12/12 cenários aprovados, 0 falhas`.

## 5. Endurecer após a demonstração

Depois de validar e popular o banco, rode novamente com seed e Swagger desligados:

```powershell
./deploy/azure/deploy.ps1 `
  -ResourceGroup rg-nebula `
  -Location brazilsouth `
  -Image ghcr.io/jneves07/nebula:latest `
  -JwtKey "O_MESMO_JWT_KEY_DA_PRIMEIRA_EXECUCAO" `
  -SwaggerEnabled:$false `
  -SeedEnabled:$false `
  -CorsAllowedOrigins "https://jneves07.github.io"
```

Importante: reutilize o **mesmo** `JWT_KEY` se quiser manter sessões válidas; use um
novo se quiser invalidar tokens existentes.

## Deploy manual (sem script)

```powershell
az group create --name rg-nebula --location brazilsouth
az deployment group create `
  --resource-group rg-nebula `
  --template-file deploy/azure/main.bicep `
  --parameters @deploy/azure/main.parameters.example.jsonc
```

## Atualizar para uma nova versão

Depois que um novo `:latest` for publicado:

```powershell
az containerapp update --name nebula-api --resource-group rg-nebula --image ghcr.io/jneves07/nebula:latest
```

Ou rode o script de deploy novamente.

## Observações

- **CORS**: o parâmetro `corsAllowedOrigins` libera o GitHub Pages. Se o front passar a
  chamar a API de outro domínio, inclua a origem separada por vírgula.
- **Segurança**: `Security__RequireHttps=true` e `Security__TrustAllForwardedHeaders=true`
  são configurados pelo template, porque o Container Apps termina TLS no ingress.
- **Persistência**: o banco fica no Azure Files. Não escalone para múltiplas réplicas
  sem migrar o banco para PostgreSQL/SQL Server.
- **Custo**: remova tudo com `az group delete --name rg-nebula --yes --no-wait` quando
  não precisar mais.