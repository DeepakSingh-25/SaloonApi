# Sets a new six-digit admin security code. Only its salted hash is saved. Restart the API afterwards.
param([string]$Settings = (Join-Path $PSScriptRoot '..\src\Presentation\Beauty.Api\appsettings.json'))
$ErrorActionPreference = 'Stop'
function ConvertTo-Plain($secure) { (New-Object Net.NetworkCredential('', $secure)).Password }
$code = ConvertTo-Plain (Read-Host 'New six-digit code' -AsSecureString)
if ($code -notmatch '^[0-9]{6}$') { Write-Host 'Enter exactly six digits. Nothing was changed.'; return }
if ($code -cne (ConvertTo-Plain (Read-Host 'Same code again' -AsSecureString))) { Write-Host 'The codes do not match. Nothing was changed.'; return }
$salt = New-Object byte[] 16
$random = [Security.Cryptography.RandomNumberGenerator]::Create()
$random.GetBytes($salt)
$kdf = New-Object Security.Cryptography.Rfc2898DeriveBytes($code, $salt, 210000, [Security.Cryptography.HashAlgorithmName]::SHA256)
$hash = $kdf.GetBytes(32)
function ConvertTo-Hex($bytes) { [BitConverter]::ToString($bytes).Replace('-', '') }
$path = (Resolve-Path $Settings).Path
$text = [IO.File]::ReadAllText($path)
foreach ($pair in @(@('CodeSalt', (ConvertTo-Hex $salt)), @('CodeHash', (ConvertTo-Hex $hash)))) {
    $pattern = '("' + $pair[0] + '"\s*:\s*")[^"]*(")'
    if ([regex]::Matches($text, $pattern).Count -ne 1) { throw "$($pair[0]) was not found in $path" }
    $text = [regex]::Replace($text, $pattern, ('${1}' + $pair[1] + '${2}'))
}
[IO.File]::WriteAllText($path, $text)
Write-Host 'New code saved. Restart the API to use it.'
