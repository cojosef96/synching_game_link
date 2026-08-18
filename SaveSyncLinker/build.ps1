$ErrorActionPreference = 'Stop'

$projectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = Split-Path -Parent $projectRoot
$source = Join-Path $projectRoot 'Program.cs'
$manifest = Join-Path $projectRoot 'app.manifest'
$dist = Join-Path $repoRoot 'dist'
$primaryOutput = Join-Path $repoRoot 'SaveSyncLinker.exe'
$fallbackOutput = Join-Path $repoRoot 'SaveSyncLinker-Syncthing.exe'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'

if (-not (Test-Path -LiteralPath $compiler)) {
    throw "Could not find C# compiler at $compiler"
}

New-Item -ItemType Directory -Path $dist -Force | Out-Null

function Invoke-Build($output) {
    & $compiler `
        /nologo `
        /target:winexe `
        /platform:x64 `
        /optimize+ `
        /win32manifest:$manifest `
        /reference:System.dll `
        /reference:System.Core.dll `
        /reference:System.Drawing.dll `
        /reference:System.Windows.Forms.dll `
        /reference:System.Web.Extensions.dll `
        /out:$output `
        $source

    return $LASTEXITCODE
}

$output = $primaryOutput
$exitCode = Invoke-Build $output
if ($exitCode -ne 0) {
    Write-Warning "Could not write $primaryOutput. It may be open. Building fallback EXE instead."
    $output = $fallbackOutput
    $exitCode = Invoke-Build $output
}

if ($exitCode -ne 0) {
    throw "Build failed with exit code $exitCode"
}

$distOutput = Join-Path $dist (Split-Path -Leaf $output)
Copy-Item -LiteralPath $output -Destination $distOutput -Force
Write-Host "Built $output"
Write-Host "Copied $distOutput"
