$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot

Push-Location $root
try {
    dotnet test Ebanking.slnx
    if ($LASTEXITCODE -ne 0) { throw "dotnet test failed." }

    foreach ($app in @("src/apps/web-customer", "src/apps/web-admin")) {
        if (Test-Path (Join-Path $app "package.json")) {
            Push-Location $app
            try {
                if (Test-Path "package-lock.json") { npm ci } else { npm install }
                if ($LASTEXITCODE -ne 0) { throw "npm dependency installation failed in $app." }
                npm run build
                if ($LASTEXITCODE -ne 0) { throw "Frontend build failed in $app." }
            }
            finally { Pop-Location }
        }
    }

    if (Get-Command docker -ErrorAction SilentlyContinue) {
        docker compose -f deploy/compose/docker-compose.yml config --quiet
        if ($LASTEXITCODE -ne 0) { throw "Docker Compose validation failed." }
    }
    else {
        Write-Warning "Docker is unavailable; skipping Compose validation."
    }
}
finally {
    Pop-Location
}
