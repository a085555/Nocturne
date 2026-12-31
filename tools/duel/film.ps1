# Silent 60 fps film export. Start is an absolute frame and the end is exclusive.
# ./tools/duel/film.ps1 -Name counter -Start 2490 -Frames 120 -Locked -Bare
# ./tools/duel/film.ps1 -Name clash -Start 3360 -Frames 1 -Markers -Raw -NoBuild
[CmdletBinding()]
param(
    [ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Name='Moonlit-Duel-Cinematic',
    [ValidateRange(0,3599)][int]$Start=0,
    [ValidateRange(1,3600)][int]$Frames=3600,
    [ValidateRange(320,7680)][int]$Width=1920,
    [ValidateRange(180,7680)][int]$Height=1080,
    [ValidateSet('Cinematic','Loop')][string]$Ending='Cinematic',
    [switch]$Locked, [switch]$Bare, [switch]$Markers, [switch]$Gray,
    [switch]$NoBuild, [switch]$BuildOnly, [switch]$NoVideo, [switch]$Nvenc,
    [switch]$Raw, [int]$RawFrame=-1,
    [string]$OutputDirectory
)
$ErrorActionPreference='Stop'
if ($Ending -eq 'Loop' -and !$PSBoundParameters.ContainsKey('Name')) { $Name='Moonlit-Duel-Loop' }
if ($Start+$Frames -gt 3600) { throw 'The frame range must stay within [0, 3600).' }
if ($Width%2 -or $Height%2 -or $Width*$Height -gt 8294400) { throw 'Use even dimensions up to 8,294,400 pixels.' }
if ($Raw -and $RawFrame -eq -1) { $RawFrame=$Start }
if ($RawFrame -ne -1 -and ($NoVideo -or $RawFrame -lt $Start -or $RawFrame -ge $Start+$Frames)) {
    throw 'RawFrame must be an absolute frame within the selected video range.'
}
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
if (!$OutputDirectory) { $OutputDirectory=Join-Path $repo 'build\direction' }
$out=(New-Item -ItemType Directory -Force -Path $OutputDirectory).FullName
$src=Join-Path $out 'film-src'
$saved=@{}
foreach ($key in 'LIB','PATH','BLOOD_DB','BLOOD_CC','BLOOD_CPU','TEMP','TMP') {
    $saved[$key]=[Environment]::GetEnvironmentVariable($key,'Process')
}
Push-Location $out
try {
    if (!$NoBuild) {
        # A configured Blood + clang developer shell works without the local bundle.
        $tools='E:\Nocturne-BuildTools-blood-0.0.28'
        if (Test-Path -LiteralPath "$tools\bin\blood.exe") {
            $msvc='Contents\VC\Tools\MSVC\14.52.37025\lib\x64'
            $env:LIB="$tools\vc\$msvc;$tools\deps\$msvc;$tools\sdk\c\um\x64;$tools\sdk\c\ucrt\x64"
            $env:Path="$tools\bin;$tools\llvm\bin;$env:Path"
            $env:BLOOD_CC="$tools\llvm\bin\clang.exe"
        }
        $env:BLOOD_CPU='x86-64'
        $env:BLOOD_DB=Join-Path $env:TEMP ('nocturne-film-db-' + (Split-Path $out -Leaf))
        $env:TEMP=Join-Path $out 'film-scratch'
        $env:TMP=$env:TEMP
        [void](New-Item -ItemType Directory -Force -Path $src,$env:TEMP)
        Get-ChildItem -LiteralPath "$repo\blood" -File -Filter '*.blood' | Copy-Item -Destination $src -Force
        Copy-Item -LiteralPath "$PSScriptRoot\film.blood" -Destination "$src\main.blood" -Force
        $pkg="$src\package.blood"
        $data=[IO.File]::ReadAllText($pkg)
        if (!$data.Contains('"GetStdHandle"')) { $data=$data.Replace('"WriteFile"','"GetStdHandle", "WriteFile"') }
        $data=$data.Replace('["-Wl,/SUBSYSTEM:WINDOWS"]','[]')
        [IO.File]::WriteAllText($pkg,$data,[Text.UTF8Encoding]::new($false))
        Push-Location $src
        try {
            & blood check
            if ($LASTEXITCODE) { throw 'Film source check failed.' }
            & blood build --release --opt 3 -o "$out\film.exe"
            if ($LASTEXITCODE) { throw 'Film build failed.' }
        } finally { Pop-Location }
    }
    if (!$BuildOnly) {
        $params=@($Name,$Start,$Frames,$Width,$Height,[int]($Ending -eq 'Cinematic'),[int][bool]$Locked,
            [int][bool]$Bare,[int][bool]$Markers,[int][bool]$NoVideo)
        if ($NoVideo) { & .\film.exe @params }
        else { & node "$PSScriptRoot\film.cjs" @params ([int][bool]$Gray) ([int][bool]$Nvenc) $RawFrame }
        if ($LASTEXITCODE) { throw "Film export failed with exit code $LASTEXITCODE." }
    }
} finally {
    Pop-Location
    foreach ($key in $saved.Keys) { [Environment]::SetEnvironmentVariable($key,$saved[$key],'Process') }
}
