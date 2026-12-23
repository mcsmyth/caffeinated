$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

dotnet build Amphetamine.sln -c Release
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

dotnet publish src\Amphetamine\Amphetamine.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "Published to $root\publish\Amphetamine.exe"
