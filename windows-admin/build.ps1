# Builds the x64 Windows app. A missing .NET 10 SDK is installed for this user only.
$ErrorActionPreference = 'Stop'

$project = Join-Path $PSScriptRoot 'NutrinSports.Admin.csproj'
$output = Join-Path $PSScriptRoot 'publish'
if (-not (Test-Path -LiteralPath $project -PathType Leaf)) {
    throw "Admin project not found: $project. Download the branch containing windows-admin."
}
if (-not $env:LOCALAPPDATA) {
    throw 'LOCALAPPDATA is not set. Run this command on Windows.'
}

$sdkDir = Join-Path $env:LOCALAPPDATA 'NutrinSports\dotnet'
$localDotnet = Join-Path $sdkDir 'dotnet.exe'
$candidates = @($localDotnet)
$pathCommand = Get-Command dotnet.exe -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
if ($pathCommand) { $candidates += $pathCommand.Source }
if ($env:ProgramFiles) { $candidates += (Join-Path $env:ProgramFiles 'dotnet\dotnet.exe') }

$dotnet = $null
foreach ($candidate in ($candidates | Select-Object -Unique)) {
    if (Test-Path -LiteralPath $candidate -PathType Leaf) {
        $sdks = & $candidate --list-sdks
        if ($LASTEXITCODE -eq 0 -and ($sdks -match '^10\.0\.')) {
            $dotnet = $candidate
            break
        }
    }
}

if (-not $dotnet) {
    Write-Host 'Downloading the .NET 10 SDK for the current Windows user...'
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
    $installer = Join-Path ([IO.Path]::GetTempPath()) ("dotnet-install-{0}.ps1" -f [guid]::NewGuid())
    try {
        Invoke-WebRequest -UseBasicParsing -Uri 'https://dot.net/v1/dotnet-install.ps1' -OutFile $installer
        $signature = Get-AuthenticodeSignature -LiteralPath $installer
        if ($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notmatch 'CN=Microsoft Corporation(,|$)') {
            throw 'Microsoft installer signature could not be verified.'
        }
        & $installer -Channel '10.0' -Architecture 'x64' -InstallDir $sdkDir -NoPath
        if (-not (Test-Path -LiteralPath $localDotnet -PathType Leaf)) {
            throw 'The .NET SDK installation did not produce dotnet.exe.'
        }
        $sdks = & $localDotnet --list-sdks
        if ($LASTEXITCODE -ne 0 -or -not ($sdks -match '^10\.0\.')) {
            throw 'The .NET 10 SDK installation could not be verified.'
        }
        $dotnet = $localDotnet
    }
    finally {
        if (Test-Path -LiteralPath $installer) { Remove-Item -LiteralPath $installer -Force }
    }
}

Write-Host 'Building NutrinSports Admin for Windows x64...'
& $dotnet publish $project -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o $output
if ($LASTEXITCODE -ne 0) { throw "Build failed with exit code $LASTEXITCODE." }
Write-Host "Build complete: $(Join-Path $output 'NutrinSports.Admin.exe')"
