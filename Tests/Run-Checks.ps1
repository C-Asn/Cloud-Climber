$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) { throw 'Install .NET Framework or use dotnet run --project Tests/CloudClimber.Tests.csproj with SDK 8+.' }
$outputDir = Join-Path $PSScriptRoot 'bin'
New-Item -ItemType Directory -Force -Path $outputDir | Out-Null
$outputFile = Join-Path $outputDir 'CloudClimber.Tests.exe'
& $compiler /nologo "/out:$outputFile" (Join-Path $projectRoot 'Assets\Scripts\CloudClimber.Core.cs') (Join-Path $projectRoot 'Assets\Scripts\CloudClimber.Survival.cs') (Join-Path $projectRoot 'Assets\Scripts\CloudClimber.Wind.cs') (Join-Path $PSScriptRoot 'Program.cs') (Join-Path $PSScriptRoot 'SurvivalChecks.cs') (Join-Path $PSScriptRoot 'WindChecks.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed.' }
& $outputFile
if ($LASTEXITCODE -ne 0) { throw 'Gameplay checks failed.' }
