param(
    [string]$GameDir,
    [string]$HarmonyPath
)

$ErrorActionPreference = "Stop"
$modRoot = Split-Path -Parent $PSScriptRoot

if (-not $GameDir) {
    $candidates = @()
    if (${env:ProgramFiles(x86)}) {
        $candidates += Join-Path ${env:ProgramFiles(x86)} "Steam\steamapps\common\RimWorld"
    }
    if ($env:ProgramFiles) {
        $candidates += Join-Path $env:ProgramFiles "Steam\steamapps\common\RimWorld"
    }

    $GameDir = $candidates | Where-Object {
        (Test-Path (Join-Path $_ "Assembly-CSharp.dll")) -and
        (Test-Path (Join-Path $_ "Waylith.dll")) -and
        (Test-Path (Join-Path $_ "UnityStubs.dll"))
    } | Select-Object -First 1
}

if (-not $GameDir) {
    throw "RimWorld installation directory not found. Pass -GameDir pointing to the game root."
}

$requiredAssemblies = @("Assembly-CSharp.dll", "Waylith.dll", "UnityStubs.dll")
foreach ($assembly in $requiredAssemblies) {
    if (-not (Test-Path (Join-Path $GameDir $assembly))) {
        throw "$assembly not found in '$GameDir'."
    }
}

if (-not $HarmonyPath) {
    $harmonyCandidates = @(
        (Join-Path $GameDir "0Harmony.dll"),
        (Join-Path $GameDir "Mods\Harmony\Current\Assemblies\0Harmony.dll"),
        (Join-Path $GameDir "Mods\Harmony\Assemblies\0Harmony.dll"),
        (Join-Path $GameDir "..\..\workshop\content\294100\2009463077\Current\Assemblies\0Harmony.dll"),
        (Join-Path $GameDir "..\..\workshop\content\294100\2009463077\Assemblies\0Harmony.dll")
    )
    $HarmonyPath = $harmonyCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
}

if (-not $HarmonyPath -or -not (Test-Path $HarmonyPath)) {
    throw "0Harmony.dll not found. Pass -HarmonyPath pointing to the DLL from the installed Harmony mod."
}

dotnet build (Join-Path $modRoot "Source\ApogeeImplants.csproj") `
    "-p:GameDir=$GameDir" `
    "-p:HarmonyPath=$HarmonyPath" `
    "-p:RestoreIgnoreFailedSources=true"

if ($LASTEXITCODE -ne 0) {
    throw "Apogee Implant Suite build failed with exit code $LASTEXITCODE."
}

Write-Host "Built $modRoot\Assemblies\ApogeeImplants.dll"
