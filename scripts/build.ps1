param(
    [string]$ManagedDir
)

$ErrorActionPreference = "Stop"
$modRoot = Split-Path -Parent $PSScriptRoot

if (-not $ManagedDir) {
    $candidates = @()
    if (${env:ProgramFiles(x86)}) {
        $candidates += Join-Path ${env:ProgramFiles(x86)} "Steam\steamapps\common\RimWorld\RimWorldWin64_Data\Managed"
    }
    if ($env:ProgramFiles) {
        $candidates += Join-Path $env:ProgramFiles "Steam\steamapps\common\RimWorld\RimWorldWin64_Data\Managed"
    }

    $ManagedDir = $candidates | Where-Object { Test-Path (Join-Path $_ "Assembly-CSharp.dll") } | Select-Object -First 1
}

if (-not $ManagedDir -or -not (Test-Path (Join-Path $ManagedDir "Assembly-CSharp.dll"))) {
    throw "RimWorld Managed directory not found. Pass -ManagedDir pointing to RimWorldWin64_Data\Managed."
}

$harmonyDll = Join-Path $ManagedDir "0Harmony.dll"
if (-not (Test-Path $harmonyDll)) {
    throw "0Harmony.dll not found in '$ManagedDir'. Set -ManagedDir to the Managed directory containing RimWorld and Harmony assemblies."
}

dotnet build (Join-Path $modRoot "Source\ApogeeImplants.csproj") `
    "-p:GameManagedDir=$ManagedDir" `
    "-p:RestoreIgnoreFailedSources=true"

if ($LASTEXITCODE -ne 0) {
    throw "Apogee Implant Suite build failed with exit code $LASTEXITCODE."
}

Write-Host "Built $modRoot\Assemblies\ApogeeImplants.dll"
