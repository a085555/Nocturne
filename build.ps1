param([switch]$Test,[switch]$Quick,[string]$Clip,[switch]$Classic)
$ErrorActionPreference = 'Stop'
# Preserve the existing -Quick shortcut for the classic compile-only check.
if (-not $Classic -and -not $Quick) {
    & "$PSScriptRoot\build-blood.ps1" -Test:$Test -Clip $Clip
    return
}

# The classic edition is still available for existing installations.
Set-Location -LiteralPath $PSScriptRoot
foreach ($name in 'build','dist','previews') {
    [void](New-Item -Path $name -ItemType Directory -Force)
}
$framework = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$sdk = (Get-Command dotnet.exe).Source | Split-Path
$compiler = Join-Path $sdk "sdk\$(& dotnet --version)\Roslyn\bincore\csc.dll"
$refs = @('mscorlib','System','System.Core','System.Drawing','System.Windows.Forms','System.Xaml','System.Xml','Microsoft.CSharp','WPF\PresentationFramework','WPF\PresentationCore','WPF\WindowsBase')
$common = @('/noconfig','/nostdlib+','/nologo','/optimize+','/platform:anycpu','/langversion:latest','/deterministic+') + @($refs | ForEach-Object {"/r:$framework\$_.dll"})
function Invoke-Compiler {
    & dotnet $compiler @common @args
    if ($LASTEXITCODE) { throw 'Build failed.' }
}
if (Test-Path 'tools\Sculpt.cs') {
    Invoke-Compiler /target:exe /out:build\Sculpt.exe tools\Sculpt.cs
    & .\build\Sculpt.exe
    if ($LASTEXITCODE) { throw 'Asset generation failed.' }
}
$files = @(Get-ChildItem 'src\*.cs' | ForEach-Object FullName)
if (Test-Path 'src\Studio.xaml') { $files += '/resource:src\Studio.xaml,Studio.xaml' }
if (Test-Path 'build\bone.bin') { $files += '/resource:build\bone.bin,bone.bin' }
if (Test-Path 'build\Nocturne.ico') { $files += '/win32icon:build\Nocturne.ico' }
if (Test-Path 'src\app.manifest') { $files += '/win32manifest:src\app.manifest' }
if (Test-Path 'src\App.cs') {
    if ($Clip) {
        $source = Get-Item -LiteralPath $Clip
        if (!$source.Exists) { throw 'The selected clip could not be opened.' }
        & ffmpeg -loglevel error -y -i $source.FullName -an -vf 'fps=30,scale=498:210' -frames:v 94 -pix_fmt rgb24 -f rawvideo build\frames.rgb
        if ($LASTEXITCODE) { throw 'Clip conversion failed.' }
        Invoke-Compiler /target:exe /out:build\Pack.exe tools\Pack.cs
        & .\build\Pack.exe
        if ($LASTEXITCODE) { throw 'Frame packing failed.' }
        $files += '/resource:build\vision.bin,vision.bin'
        Invoke-Compiler /target:winexe /out:dist\Nocturne-Personal.exe @files
    } else {
        Invoke-Compiler /target:winexe /out:dist\Nocturne.exe @files
    }
}
if ($Test) {
    Invoke-Compiler /target:exe /out:build\Proof.exe /main:Nocturne.Proof tools\Proof.cs @files
    if (!$Quick) {
        foreach ($mode in '--scenes','--studio','--sizes') {
            & .\build\Proof.exe $mode
            if ($LASTEXITCODE) { throw 'Check failed.' }
        }
    }
}
