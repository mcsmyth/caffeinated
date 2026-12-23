$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

$dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
if (-not $dotnet) {
    $env:DOTNET_ROOT = Join-Path $env:LOCALAPPDATA 'Microsoft\dotnet'
    $env:PATH = "$env:DOTNET_ROOT;$env:PATH"
}

dotnet run --project src\Amphetamine\Amphetamine.csproj -- --write-icon src\Amphetamine\app.ico
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

dotnet publish src\Amphetamine\Amphetamine.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$isccCandidates = @(
    (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'),
    (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe'),
    (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe')
)
$iscc = $isccCandidates | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1
if (-not $iscc) {
    throw 'Inno Setup 6 was not found. Install it from https://jrsoftware.org/isinfo.php and rerun this script.'
}

New-Item -ItemType Directory -Force -Path (Join-Path $root 'dist') | Out-Null
& $iscc (Join-Path $root 'installer\Caffeinated.iss')
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$setup = Join-Path $root 'dist\CaffeinatedSetup.exe'
if (-not (Test-Path $setup)) {
    throw "Installer was not produced at $setup"
}

Write-Host "Installer written to $setup"
