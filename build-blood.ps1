param(
    [string]$Clip,
    [switch]$Test
)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
function Invoke-Blood {
    & blood @args
    if ($LASTEXITCODE) { throw "Blood failed with exit code $LASTEXITCODE." }
}
function Add-NocturneResources([string]$Name, [string]$Frames) {
    $output = Join-Path $root "dist\$Name.exe"
    $tmp = Join-Path $root "build\$Name.exe"
    Copy-Item -LiteralPath "$root\build\blood-native.exe" -Destination $tmp -Force
    $params = @($tmp, "$root\blood\assets\Nocturne.ico", "$root\blood\assets\bone.deflate")
    if ($Frames) { $params += $Frames }
    & "$root\build\blood-pack.exe" @params
    if ($LASTEXITCODE) { throw "Resource packing failed with exit code $LASTEXITCODE." }
    Copy-Item -LiteralPath $tmp -Destination $output -Force
    Write-Host "Built $output"
}

$previousCpu = $env:BLOOD_CPU
try {
    $env:BLOOD_CPU = 'x86-64'
    [void](New-Item -ItemType Directory -Force -Path "$root\build","$root\dist")
    if ($Clip) { $Clip = (Resolve-Path -LiteralPath $Clip).Path }
    $db = $env:BLOOD_DB
    if ($db) { $env:BLOOD_DB = "$db-pack" }
    Push-Location "$root\tools\blood-pack"
    try {
        Invoke-Blood check
        Invoke-Blood build --release -o "$root\build\blood-pack.exe"
    } finally { Pop-Location; $env:BLOOD_DB = $db }
    Push-Location "$root\blood"
    try {
        Invoke-Blood check
        if ($Test) {
            Invoke-Blood lint
            Invoke-Blood test
        }
        Invoke-Blood build --release --opt 3 -o "$root\build\blood-native.exe"
    } finally { Pop-Location }
    # Always package the public build from a fresh, clip-free executable.
    Add-NocturneResources 'Nocturne-Blood' ''
    if ($Clip) {
        $frames = Join-Path $root 'build\blood-personal.rgb'
        & ffmpeg -loglevel error -y -i $Clip -an -vf 'fps=30,scale=498:210' -frames:v 94 -pix_fmt rgb24 -f rawvideo $frames
        if ($LASTEXITCODE -or (Get-Item -LiteralPath $frames).Length -ne 29491560) {
            throw 'The local clip must contain at least 94 frames at 30 fps.'
        }
        Add-NocturneResources 'Nocturne-Blood-Personal' $frames
    }
} finally { $env:BLOOD_CPU = $previousCpu }
