# Exports the game for Windows with one command.
#
# Usage (from anywhere):
#   pwsh -File scripts/export-windows.ps1            # release build
#   pwsh -File scripts/export-windows.ps1 -Debug     # debug build (console window, debug template)
#
# Needs the Godot 4.7 .NET editor under tools/ (gitignored, see CLAUDE.md "Engine binary") and the
# .NET export templates installed in %APPDATA%\Godot\export_templates\4.7.stable.mono.
# The output goes to build/windows/ in the repo root, which is gitignored.

param(
    [switch]$Debug
)

$ErrorActionPreference = 'Stop'

$repo = Split-Path -Parent $PSScriptRoot
$godot = Join-Path $repo 'tools/Godot_v4.7-stable_mono_win64/Godot_v4.7-stable_mono_win64_console.exe'
$project = Join-Path $repo 'src/Game'
$outDir = Join-Path $repo 'build/windows'
$out = Join-Path $outDir 'Domina.exe'
$templates = Join-Path $env:APPDATA 'Godot/export_templates/4.7.stable.mono'

if (-not (Test-Path $godot)) { throw "Godot editor not found: $godot" }
if (-not (Test-Path $templates)) { throw ".NET export templates not installed: $templates" }

New-Item -ItemType Directory -Force $outDir | Out-Null

# A stale exe must not pass for a fresh one when an export fails without a non-zero exit code.
Remove-Item -Force -ErrorAction SilentlyContinue $out, (Join-Path $outDir 'Domina.pck')
# The assemblies folder is rebuilt too: an export only adds files, so one left out stays behind.
Get-ChildItem $outDir -Directory -Filter 'data_*' | Remove-Item -Recurse -Force

$mode = if ($Debug) { '--export-debug' } else { '--export-release' }
$started = Get-Date

& $godot --headless --path $project $mode 'Windows Desktop' $out
if ($LASTEXITCODE -ne 0) { throw "Godot export failed with exit code $LASTEXITCODE" }
if (-not (Test-Path $out)) { throw "Godot reported success but $out does not exist" }

# The engine and the runtime are MIT: their notices travel with every copy of the game.
Copy-Item -Force (Join-Path $repo 'THIRD-PARTY-NOTICES.md') $outDir
Copy-Item -Recurse -Force (Join-Path $repo 'licenses') $outDir
# The fonts' OFL texts sit beside the fonts in the repo; Godot does not export .txt files.
Copy-Item -Force (Join-Path $project 'Fonts/OFL-*.txt') (Join-Path $outDir 'licenses')

$seconds = [int]((Get-Date) - $started).TotalSeconds
Write-Host "Exported $out in $seconds s"
