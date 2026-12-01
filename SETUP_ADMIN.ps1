$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot 'DigitalAccessibilityResearch1')
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw 'Please install .NET 10 SDK before configuring an Admin account.'
}
Write-Host 'AccessLearn - Local Development Admin Setup'
$email = Read-Host 'Admin email (e.g. admin@localhost.test)'
if (-not ($email -match '^[^@\s]+@[^@\s]+\.[^@\s]+$')) { throw 'Please enter a valid email address.' }
$secret = Read-Host 'Admin password (8+ chars, upper/lowercase letters and a number)' -AsSecureString
$ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secret)
try {
    $password = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr)
    if ($password.Length -lt 8 -or $password -cnotmatch '[A-Z]' -or $password -cnotmatch '[a-z]' -or $password -notmatch '\d') {
        throw 'Password must contain 8+ characters, upper and lower case letters, and a number.'
    }
    & dotnet user-secrets set 'AdminSeed:Email' $email
    if ($LASTEXITCODE -ne 0) { throw 'Could not save the admin email.' }
    & dotnet user-secrets set 'AdminSeed:Password' $password
    if ($LASTEXITCODE -ne 0) { throw 'Could not save the admin password.' }
} finally {
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr)
    Remove-Variable password -ErrorAction SilentlyContinue
}
Write-Host 'Admin configured. Start the website with START_ACCESSLEARN.bat; sign in with the email and password you set.'
Write-Host 'The password is stored in ASP.NET Core User Secrets on THIS computer, not in the project ZIP.'
