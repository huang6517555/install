$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$portable = Join-Path $root 'dist\portable'
$staging = Join-Path $root 'dist\http-service-demo'
$output = Join-Path $root 'dist\Packager-http-service-demo.zip'
$startName = ([char]0x542f) + ([char]0x52a8) + '.bat'
$stopName = ([char]0x505c) + ([char]0x6b62) + '.bat'

if (-not (Test-Path -LiteralPath (Join-Path $portable 'launcher.exe'))) {
    throw 'launcher.exe is missing; run the Release publish first.'
}

if (Test-Path -LiteralPath $staging) { Remove-Item -LiteralPath $staging -Recurse -Force }
if (Test-Path -LiteralPath $output) { Remove-Item -LiteralPath $output -Force }

New-Item -ItemType Directory -Path (Join-Path $staging 'assets\www') -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $portable 'launcher.exe') -Destination (Join-Path $staging 'launcher.exe')
Get-ChildItem -LiteralPath (Join-Path $root 'tests\samples\sample-html-vite\dist') -File | Copy-Item -Destination (Join-Path $staging 'assets\www')

$runtime = @(
    '{',
    '  "schemaVersion": 1,',
    '  "appName": "HTML HTTP demo",',
    '  "mode": "static_only",',
    '  "port": 8080,',
    '  "host": "127.0.0.1",',
    '  "staticDir": "assets/www",',
    '  "spaFallback": true,',
    '  "logFile": "%LOCALAPPDATA%\\Packager\\logs\\html-http-demo.log",',
    '  "pidFile": "service.pid"',
    '}'
)
Set-Content -LiteralPath (Join-Path $staging 'runtime.json') -Encoding utf8 -Value $runtime

$startBat = @(
    '@echo off',
    'chcp 65001 >nul',
    'setlocal',
    'set "PORT=%~1"',
    'if "%PORT%"=="" set "PORT=8080"',
    '"%~dp0launcher.exe" --config "%~dp0runtime.json" --port %PORT%',
    'if errorlevel 1 (',
    '  echo [Packager] service start failed.',
    '  pause',
    ')'
)
Set-Content -LiteralPath (Join-Path $staging $startName) -Encoding utf8 -Value $startBat

$stopBat = @(
    '@echo off',
    'chcp 65001 >nul',
    'setlocal',
    '"%~dp0launcher.exe" --stop --config "%~dp0runtime.json"',
    'if errorlevel 1 (',
    '  echo [Packager] service stop failed.',
    '  pause',
    ')'
)
Set-Content -LiteralPath (Join-Path $staging $stopName) -Encoding utf8 -Value $stopBat

Compress-Archive -Path (Join-Path $staging '*') -DestinationPath $output -CompressionLevel Optimal
Write-Output $output
