$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot 'DigitalAccessibilityResearch1')
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw 'Please install .NET 10 SDK first.'
}

function Read-Secret([string]$prompt) {
    $secure = Read-Host $prompt -AsSecureString
    $ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
    try { return [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr) }
    finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr) }
}

Write-Host 'AccessLearn - MongoDB Atlas setup (values are stored in .NET User Secrets on THIS computer only)'
Write-Host ''
Write-Host 'Paste the Atlas connection string (Connect > Drivers > C#/.NET), with your real password instead of <db_password>.'
Write-Host 'If the password contains special characters such as @ : / ? # %, URL-encode them (e.g. @ -> %40).'
$connection = Read-Secret 'MongoDB connection string'
if (-not ($connection -match '^mongodb(\+srv)?://')) { throw 'The connection string must start with mongodb+srv:// or mongodb://' }
if ($connection -match '<db_password>|<password>') { throw 'Replace <db_password> with the real database user password.' }

& dotnet user-secrets set 'MongoDb:ConnectionString' $connection | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Could not save MongoDb:ConnectionString.' }
Remove-Variable connection

$database = Read-Host 'Database name (press Enter for "accesslearn")'
if ([string]::IsNullOrWhiteSpace($database)) { $database = 'accesslearn' }
& dotnet user-secrets set 'MongoDb:DatabaseName' $database | Out-Null

Write-Host ''
Write-Host 'Optional: demo learners (fake accounts @demo.accesslearn.example with quiz history for dashboards).'
$demo = Read-Host 'Create demo learners? (y/N)'
if ($demo -match '^[yY]') {
    $password = Read-Secret 'Shared demo learner password (8+ chars, upper/lowercase letters and a number)'
    if ($password.Length -lt 8 -or $password -cnotmatch '[A-Z]' -or $password -cnotmatch '[a-z]' -or $password -notmatch '\d') {
        throw 'Password must contain 8+ characters, upper and lower case letters, and a number.'
    }
    & dotnet user-secrets set 'DemoSeed:Password' $password | Out-Null
    Remove-Variable password
    Write-Host 'Demo learners will be created on the next start (Development environment only).'
}

Write-Host ''
Write-Host 'Done. Next: run SETUP_ADMIN.bat if you need an Admin account, then START_ACCESSLEARN.bat.'
