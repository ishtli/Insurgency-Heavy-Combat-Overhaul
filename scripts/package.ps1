param([string]$Version='1.1.0',[string]$BuildDirectory)
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
. (Join-Path $PSScriptRoot 'common.ps1')
if($Version -notmatch '^\d+\.\d+(?:\.\d+)?$'){throw 'Use a numeric release version'}
$built=if($BuildDirectory){[IO.Path]::GetFullPath($BuildDirectory)}else{Join-Path $repo 'artifacts\build'}
$dist=Join-Path $repo 'dist'
$package=Join-Path $dist ('Insurgency-Heavy-Combat-Overhaul-'+$Version)
if(Test-Path -LiteralPath $package){throw 'Package directory already exists; use a fresh output/version'}
foreach($required in @('InsurgencyLAN.exe','server-plugins\tactical_assist.smx','server-plugins\SuicideBomber.smx','server-plugins\gamedata\insurgency.games.txt')){if(-not (Test-Path -LiteralPath (Join-Path $built $required))){throw "Missing build output: $required"}}
[IO.Directory]::CreateDirectory($package)|Out-Null
Copy-Item -LiteralPath (Join-Path $built 'InsurgencyLAN.exe') -Destination $package
Copy-Item -LiteralPath (Join-Path $built 'server-plugins') -Destination $package -Recurse
Copy-Item -LiteralPath (Join-Path $built 'presets') -Destination $package -Recurse
foreach($name in @('README.md','LICENSE','CHANGELOG.md','dependencies.json')){Copy-Item -LiteralPath (Join-Path $repo $name) -Destination $package}
foreach($dir in @('docs','LICENSES')){Copy-Item -LiteralPath (Join-Path $repo $dir) -Destination $package -Recurse}
$source=Join-Path $package 'source'
[IO.Directory]::CreateDirectory($source)|Out-Null
foreach($dir in @('src','vendor','gamedata','tests','scripts')){Copy-Item -LiteralPath (Join-Path $repo $dir) -Destination $source -Recurse}
foreach($name in @('README.md','LICENSE','CHANGELOG.md','dependencies.json')){Copy-Item -LiteralPath (Join-Path $repo $name) -Destination $source}
foreach($dir in @('docs','LICENSES')){Copy-Item -LiteralPath (Join-Path $repo $dir) -Destination $source -Recurse}
$forbidden=@(Get-ChildItem -LiteralPath $package -Recurse -File|Where-Object {$_.Extension -in @('.log','.jsonl','.dmp','.mdmp','.vpk','.bsp','.nav') -or $_.Name -match '(?i)rcon-secret|host-readiness|hit-study|working-handoff|healthkit\.(sp|smx)$'})
if($forbidden.Count){throw 'Personal data, game assets or excluded medical files found in package'}
$files=@(Get-ChildItem -LiteralPath $package -Recurse -File|Sort-Object FullName|ForEach-Object {[ordered]@{Path=$_.FullName.Substring($package.Length+1).Replace('\','/');Bytes=$_.Length;SHA256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash}})
[IO.File]::WriteAllText((Join-Path $package 'manifest-sha256.json'),($files|ConvertTo-Json -Depth 4),[Text.UTF8Encoding]::new($false))
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive=$package+'-windows.zip'
if(Test-Path -LiteralPath $archive){throw 'Release ZIP already exists'}
[IO.Compression.ZipFile]::CreateFromDirectory($package,$archive,[IO.Compression.CompressionLevel]::Optimal,$true)
$hash=(Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant()
[IO.File]::WriteAllText((Join-Path $dist 'SHA256SUMS.txt'),($hash+'  '+[IO.Path]::GetFileName($archive)+"`n"),[Text.UTF8Encoding]::new($false))
Write-Output "Package complete: $archive"
