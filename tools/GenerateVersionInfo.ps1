# Parse version_info.txt and emit AssemblyInfo attributes so csc.exe embeds a Win32 version resource.
# Usage: powershell -NoProfile -ExecutionPolicy Bypass -File tools\GenerateVersionInfo.ps1 <version_info.txt> <out.cs>
param(
    [Parameter(Mandatory = $true)][string]$VersionInfoPath,
    [Parameter(Mandatory = $true)][string]$OutPath
)

$ErrorActionPreference = 'Stop'

if (-not (Test-Path -LiteralPath $VersionInfoPath)) {
    Write-Error "version_info.txt not found: $VersionInfoPath"
    exit 1
}

$text = [System.IO.File]::ReadAllText($VersionInfoPath, [System.Text.Encoding]::UTF8)

function Get-Field([string]$name) {
    $pattern = "StringStruct\('" + [regex]::Escape($name) + "',\s*'((?:[^']|'')*)'\)"
    $m = [regex]::Match($text, $pattern)
    if ($m.Success) {
        return $m.Groups[1].Value.Replace("''", "'")
    }
    return ''
}

function Escape-CSharp([string]$value) {
    if ($null -eq $value) { return '' }
    return $value.Replace('\', '\\').Replace('"', '\"')
}

$fileDescription = Get-Field 'FileDescription'
$comments = Get-Field 'Comments'
$company = Get-Field 'CompanyName'
$product = Get-Field 'ProductName'
$copyright = Get-Field 'LegalCopyright'
$fileVersion = Get-Field 'FileVersion'
$productVersion = Get-Field 'ProductVersion'

if ([string]::IsNullOrWhiteSpace($fileVersion)) {
    Write-Error 'FileVersion is empty in version_info.txt'
    exit 1
}

$lines = @()
$lines += '// Auto-generated from version_info.txt by tools\GenerateVersionInfo.ps1. Do not edit.'
$lines += 'using System.Reflection;'
$lines += ''
$lines += '[assembly: AssemblyTitle("' + (Escape-CSharp $fileDescription) + '")]'
$lines += '[assembly: AssemblyDescription("' + (Escape-CSharp $comments) + '")]'
$lines += '[assembly: AssemblyCompany("' + (Escape-CSharp $company) + '")]'
$lines += '[assembly: AssemblyProduct("' + (Escape-CSharp $product) + '")]'
$lines += '[assembly: AssemblyCopyright("' + (Escape-CSharp $copyright) + '")]'
$lines += '[assembly: AssemblyVersion("' + (Escape-CSharp $fileVersion) + '")]'
$lines += '[assembly: AssemblyFileVersion("' + (Escape-CSharp $fileVersion) + '")]'
$lines += '[assembly: AssemblyInformationalVersion("' + (Escape-CSharp $productVersion) + '")]'
$lines += ''

$dir = Split-Path -Parent $OutPath
if ($dir -and -not (Test-Path -LiteralPath $dir)) {
    New-Item -ItemType Directory -Path $dir | Out-Null
}
# UTF-8 with BOM so csc reads Chinese fields correctly
[System.IO.File]::WriteAllLines($OutPath, $lines, (New-Object System.Text.UTF8Encoding($true)))
exit 0
