[CmdletBinding()]
param(
    [string]$NanoCadSdkPath = 'C:/Program Files/Nanosoft/nanoCAD x64 26.0/bin',
    [switch]$Check
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Push-Location $root
try {
    & dotnet build nanocad/NanoCadCS.csproj -c Release "-p:NanoCadSdkPath=$NanoCadSdkPath" --nologo
    if ($LASTEXITCODE) { throw 'nanoCAD build failed.' }
    if ($Check) {
        & dotnet build tests/preview/Preview.csproj -c Release -p:TargetFrameworks=net6.0 --nologo
        if ($LASTEXITCODE) { throw 'Game checks build failed.' }
        Push-Location tests/preview
        try {
            foreach ($checkName in @('--compat','--input','--controls','--language','--health','--crouch','--rounds','--gameplay24')) {
                & dotnet bin/Release/net6.0/Preview.dll $checkName
                if ($LASTEXITCODE) { throw "Game check failed: $checkName" }
            }
        } finally { Pop-Location }
        & dotnet build tests/checks/MessagePumpChecks.csproj -c Release -p:TargetFrameworks=net6.0-windows --nologo
        if ($LASTEXITCODE) { throw 'Message pump checks build failed.' }
        & dotnet tests/checks/bin/Release/net6.0-windows/MessagePumpChecks.dll
        if ($LASTEXITCODE) { throw 'Message pump checks failed.' }
    }
    $destination = Join-Path $root ('dist/package-' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Force $destination | Out-Null
    Copy-Item nanocad/bin/Release/net6.0-windows/NanoCADCS.dll $destination -Force
    Copy-Item README.nanoCAD.md $destination -Force
    Copy-Item README.md $destination -Force
    Copy-Item THIRD-PARTY.txt $destination -Force
    Compress-Archive -Path "$destination/NanoCADCS.dll","$destination/README.nanoCAD.md","$destination/README.md","$destination/THIRD-PARTY.txt" -DestinationPath dist/NanoCADCS-1.1.3-nanoCAD26.zip -Force
    Write-Output "Package: $(Join-Path $root 'dist/NanoCADCS-1.1.3-nanoCAD26.zip')"
} finally { Pop-Location }
