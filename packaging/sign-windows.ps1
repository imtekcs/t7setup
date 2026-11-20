[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string] $Path,
    [Parameter(Mandatory = $true)]
    [string] $CertificateThumbprint,
    [string] $TimestampServer = "http://timestamp.digicert.com"
)

$ErrorActionPreference = "Stop"
if ($env:OS -ne 'Windows_NT') { throw 'Windows signing requires Windows.' }
$certificate = Get-Item -LiteralPath "Cert:\CurrentUser\My\$CertificateThumbprint"
if (-not $certificate.HasPrivateKey) { throw 'The certificate has no accessible private key.' }
$now = Get-Date
if ($now -lt $certificate.NotBefore -or $now -gt $certificate.NotAfter) { throw 'The signing certificate is not currently valid.' }
$codeSigning = @($certificate.EnhancedKeyUsageList | Where-Object { $_.ObjectId.Value -eq '1.3.6.1.5.5.7.3.3' })
if ($codeSigning.Count -eq 0) { throw 'A certificate with the Code Signing usage is required.' }
$item = Get-Item -LiteralPath $Path
$files = if ($item.PSIsContainer) { @(Get-ChildItem -LiteralPath $item.FullName -Filter '*.exe' -Recurse -File) } else { @($item) }
if ($files.Count -eq 0) { throw 'No executable files were found to sign.' }
foreach ($file in $files) {
    if ($file.Extension -ne '.exe') { throw "Not a Windows executable: $($file.FullName)" }
    $signature = Set-AuthenticodeSignature -LiteralPath $file.FullName -Certificate $certificate -HashAlgorithm SHA256 -TimestampServer $TimestampServer
    if ($signature.Status -ne 'Valid') { throw "Signing failed for '$($file.FullName)': $($signature.StatusMessage)" }
    $verified = Get-AuthenticodeSignature -LiteralPath $file.FullName
    if ($verified.Status -ne 'Valid' -or $null -eq $verified.TimeStamperCertificate) {
        throw "A valid timestamped signature was not verified for '$($file.FullName)'."
    }
    Write-Host "Verified timestamped signature: $($file.FullName)"
}
