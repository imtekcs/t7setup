[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string] $Path,
    [Parameter(Mandatory = $true)]
    [string] $CertificateThumbprint
)

$ErrorActionPreference = "Stop"
$certificate = Get-ChildItem "Cert:\CurrentUser\My\$CertificateThumbprint"
if ($null -eq $certificate) {
    throw "Signing certificate '$CertificateThumbprint' was not found."
}

Get-ChildItem -Path $Path -Filter "*.exe" -Recurse | ForEach-Object {
    Set-AuthenticodeSignature -FilePath $_.FullName -Certificate $certificate -TimestampServer "http://timestamp.digicert.com"
}
