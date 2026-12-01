$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot 'DigitalAccessibilityResearch1')
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw 'Please install .NET 10 SDK first.'
}

Write-Host 'AccessLearn - AI (Groq) setup. The key is stored in .NET User Secrets on THIS computer only.'
Write-Host 'Create a key at https://console.groq.com/keys (it starts with gsk_).'
$secure = Read-Host 'Groq API key' -AsSecureString
$ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
try {
    $key = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr).Trim()
    if ($key.Length -lt 20) { throw 'That does not look like a Groq API key.' }
    & dotnet user-secrets set 'Ai:ApiKey' $key | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Could not save Ai:ApiKey.' }
} finally {
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr)
    Remove-Variable key -ErrorAction SilentlyContinue
}
Write-Host 'Saved. Restart the website; the startup log should say "AI explanations enabled".'
