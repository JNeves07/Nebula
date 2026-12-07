param(
  [string]$ResourceGroup = "rg-nebula",
  [string]$Location = "brazilsouth",
  [string]$Image = "ghcr.io/jneves07/nebula:latest",
  [string]$Name = "nebula",
  [string]$JwtKey = "",
  [string]$SeedDemoPassword = "",
  [string]$CorsAllowedOrigins = "https://jneves07.github.io",
  [bool]$SwaggerEnabled = $true,
  [bool]$SeedEnabled = $true
)

$ErrorActionPreference = "Stop"

if (-not (Get-Command az -ErrorAction SilentlyContinue)) {
  throw "Azure CLI (az) not found. Install it first: https://learn.microsoft.com/cli/azure/install-azure-cli"
}

if ([string]::IsNullOrWhiteSpace($JwtKey)) {
  $JwtKey = python -c "import secrets; print(secrets.token_urlsafe(48))"
}

if ($SeedEnabled -and [string]::IsNullOrWhiteSpace($SeedDemoPassword)) {
  $SeedDemoPassword = "Nebula#Demo2026!" + (python -c "import secrets; print(secrets.token_hex(3))")
}

Write-Host "Creating resource group $ResourceGroup in $Location..." -ForegroundColor Cyan
az group create --name $ResourceGroup --location $Location --output none

Write-Host "Deploying Nebula Container App..." -ForegroundColor Cyan
az deployment group create `
  --resource-group $ResourceGroup `
  --template-file "$PSScriptRoot/main.bicep" `
  --parameters `
      name=$Name `
      location=$Location `
      image=$Image `
      jwtKey=$JwtKey `
      seedDemoPassword=$SeedDemoPassword `
      swaggerEnabled=$SwaggerEnabled `
      seedEnabled=$SeedEnabled `
      corsAllowedOrigins=$CorsAllowedOrigins `
  --query "properties.outputs" `
  --output jsonc

Write-Host ""
Write-Host "Save these values securely:" -ForegroundColor Yellow
Write-Host "JWT_KEY=$JwtKey"
if ($SeedEnabled) { Write-Host "SEED_DEMO_PASSWORD=$SeedDemoPassword" }
Write-Host ""
Write-Host "After the first boot with demo data, redeploy with SeedEnabled=false and SwaggerEnabled=false." -ForegroundColor Yellow
