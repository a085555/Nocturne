# Run after the public resource packer, before verification and upload.
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$file = Join-Path $root 'dist\Nocturne-Blood.exe'
$source = [IO.File]::ReadAllText((Join-Path $root 'blood\trust.blood'))
$version = [regex]::Match($source,'BLOOD_TAG: str = "(blood-v[0-9]+\.[0-9]+\.[0-9]+(?:-beta\.[0-9]+)?)"').Groups[1].Value
$expected = [regex]::Match($source,'RELEASE_KEY: str = "([A-F0-9]{144})"').Groups[1].Value
if (!$version -or $version.Length -gt 32 -or !$expected) { throw 'Missing release identity' }
$package = [IO.File]::ReadAllText((Join-Path $root 'blood\package.blood'))
if (!$package.Contains('version: "' + $version.Substring(7) + '"')) { throw 'Package version mismatch' }
$exe = [IO.File]::ReadAllBytes($file)
if ($exe.Length -lt 1024 -or [Text.Encoding]::ASCII.GetString($exe,0,2) -ne 'MZ' -or
    [Text.Encoding]::ASCII.GetString($exe,$exe.Length-112,16) -eq 'Nocturne:Blood:1') {
    throw 'Rebuild the public executable before signing'
}
$key = [System.Security.Cryptography.CngKey]::Open('Nocturne-Blood-Release-P256-v1',[System.Security.Cryptography.CngProvider]::MicrosoftSoftwareKeyStorageProvider)
try {
    $public = $key.Export([System.Security.Cryptography.CngKeyBlobFormat]::EccPublicBlob)
    if ([BitConverter]::ToString($public).Replace('-','') -ne $expected) { throw 'Wrong signing key' }
    $signer = [System.Security.Cryptography.ECDsaCng]::new($key)
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        $stamp = [Text.Encoding]::ASCII.GetBytes('Nocturne:Blood:1' + $version.PadRight(32))
        $null = $sha.TransformBlock($exe,0,$exe.Length,$null,0)
        $null = $sha.TransformFinalBlock($stamp,0,$stamp.Length)
        $sig = $signer.SignHash($sha.Hash)
        if ($sig.Length -ne 64 -or !$signer.VerifyHash($sha.Hash,$sig)) { throw 'Signature check failed' }
        $stream = [IO.File]::Open($file,'Append','Write','None')
        try {
            $stream.Write($stamp,0,$stamp.Length)
            $stream.Write($sig,0,$sig.Length)
            $stream.Flush($true)
        } finally { $stream.Dispose() }
    } finally { $signer.Dispose(); $sha.Dispose() }
} finally { $key.Dispose() }
"Signed $version"
(Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash
