param(
    [string]$GameDir = $env:DSP_GAME_DIR,
    [string]$Csc = $env:CSC_EXE
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($GameDir)) {
    throw "GameDir is required. Pass -GameDir or set DSP_GAME_DIR to the Dyson Sphere Program folder."
}
if (-not (Test-Path $GameDir)) {
    throw "GameDir not found: $GameDir"
}

if ([string]::IsNullOrWhiteSpace($Csc)) {
    $cmd = Get-Command csc.exe -ErrorAction SilentlyContinue
    if ($cmd) { $Csc = $cmd.Source }
}
if ([string]::IsNullOrWhiteSpace($Csc) -or -not (Test-Path $Csc)) {
    throw "A C# 9-capable csc.exe is required. Pass -Csc or set CSC_EXE (for example from Microsoft.Net.Compilers.Toolset)."
}

$refDir = Join-Path ${env:ProgramFiles(x86)} "Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8"
if (-not (Test-Path $refDir)) {
    throw ".NET Framework 4.8 reference assemblies not found: $refDir"
}

$refs = @(
    "$refDir\mscorlib.dll",
    "$refDir\System.dll",
    "$refDir\System.Core.dll",
    "$refDir\System.Xml.dll",
    "$refDir\System.Xml.Linq.dll",
    "$refDir\System.Runtime.Serialization.dll",
    "$GameDir\DSPGAME_Data\Managed\netstandard.dll",
    "$GameDir\DSPGAME_Data\Managed\UnityEngine.dll",
    "$GameDir\BepInEx\core\BepInEx.dll",
    "$GameDir\BepInEx\core\0Harmony.dll",
    "$GameDir\DSPGAME_Data\Managed\Assembly-CSharp.dll",
    "$GameDir\DSPGAME_Data\Managed\Newtonsoft.Json.dll",
    "$GameDir\DSPGAME_Data\Managed\UnityEngine.CoreModule.dll",
    "$GameDir\DSPGAME_Data\Managed\UnityEngine.UI.dll",
    "$GameDir\DSPGAME_Data\Managed\UnityEngine.UIModule.dll",
    "$GameDir\DSPGAME_Data\Managed\UnityEngine.IMGUIModule.dll",
    "$GameDir\DSPGAME_Data\Managed\UnityEngine.InputLegacyModule.dll",
    "$GameDir\DSPGAME_Data\Managed\UnityEngine.TextRenderingModule.dll"
)

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$sourceRoot = Join-Path $root "src"
$out = Join-Path $root "bin\StationLogicRules.dll"
New-Item -ItemType Directory -Force (Split-Path -Parent $out) | Out-Null

$files = Get-ChildItem $sourceRoot -Recurse -Filter *.cs |
    Where-Object { $_.FullName -notmatch "\\bin\\|\\obj\\|\\testdata\\" } |
    ForEach-Object { $_.FullName }

$cargs = @("/nologo", "/target:library", "/langversion:9.0", "/nostdlib+", "/out:$out")
foreach ($r in $refs) { $cargs += "/r:$r" }
$cargs += $files

& $Csc @cargs
if ($LASTEXITCODE -ne 0) { throw "Build failed with exit code $LASTEXITCODE" }
Write-Host "Built: $out"
