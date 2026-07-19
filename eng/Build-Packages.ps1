[CmdletBinding()]
param(
    [switch]$Unsigned,
    [string]$OutputDirectory = 'artifacts'
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$repositoryRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$outputRoot = if ([System.IO.Path]::IsPathRooted($OutputDirectory)) {
    [System.IO.Path]::GetFullPath($OutputDirectory)
} else {
    [System.IO.Path]::GetFullPath((Join-Path $repositoryRoot $OutputDirectory))
}

if (-not $outputRoot.StartsWith($repositoryRoot + [System.IO.Path]::DirectorySeparatorChar,
        [System.StringComparison]::OrdinalIgnoreCase)) {
    throw 'OutputDirectory must be inside the repository.'
}

if (Test-Path -LiteralPath $outputRoot) {
    Remove-Item -LiteralPath $outputRoot -Recurse -Force
}
[System.IO.Directory]::CreateDirectory($outputRoot) | Out-Null

function Invoke-DotNet {
    param([Parameter(ValueFromRemainingArguments = $true)][string[]]$Arguments)
    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet $($Arguments -join ' ') failed with exit code $LASTEXITCODE."
    }
}

function Find-MakeAppx {
    $kitsRoot = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\bin'
    $candidate = Get-ChildItem -LiteralPath $kitsRoot -Directory |
        Sort-Object Name -Descending |
        ForEach-Object { Join-Path $_.FullName 'x64\makeappx.exe' } |
        Where-Object { Test-Path -LiteralPath $_ } |
        Select-Object -First 1
    if (-not $candidate) {
        throw 'makeappx.exe was not found in the Windows 10 SDK.'
    }
    return $candidate
}

& (Join-Path $PSScriptRoot 'GenerateAssets.ps1')

Invoke-DotNet restore (Join-Path $repositoryRoot 'ViVeManager.slnx')
Invoke-DotNet test (Join-Path $repositoryRoot 'ViVeManager.slnx') '-c' 'Release' '--no-restore'

$architectures = @(
    @{ Platform = 'x64'; Rid = 'win-x64'; Manifest = 'x64' },
    @{ Platform = 'ARM64'; Rid = 'win-arm64'; Manifest = 'arm64' }
)
$makeAppx = Find-MakeAppx
$storeDirectory = Join-Path $outputRoot 'store'
$bundleInput = Join-Path $outputRoot 'bundle-input'
[System.IO.Directory]::CreateDirectory($storeDirectory) | Out-Null
[System.IO.Directory]::CreateDirectory($bundleInput) | Out-Null

foreach ($architecture in $architectures) {
    $directDirectory = Join-Path $outputRoot ("direct\" + $architecture.Manifest)
    [System.IO.Directory]::CreateDirectory($directDirectory) | Out-Null

    Invoke-DotNet publish (Join-Path $repositoryRoot 'src\ViVeManager.App\ViVeManager.App.csproj') `
        '-c' 'Release' '-r' $architecture.Rid '--self-contained' 'true' `
        ("-p:Platform=$($architecture.Platform)") '-p:WindowsPackageType=None' `
        '-p:WindowsAppSDKSelfContained=true' '-p:PublishSingleFile=false' `
        '-p:PublishTrimmed=false' '-o' $directDirectory
    Invoke-DotNet publish (Join-Path $repositoryRoot 'src\ViVeManager.Broker\ViVeManager.Broker.csproj') `
        '-c' 'Release' '-r' $architecture.Rid '--self-contained' 'true' `
        ("-p:Platform=$($architecture.Platform)") '-p:PublishSingleFile=true' `
        '-p:PublishTrimmed=false' '-o' $directDirectory

    Get-ChildItem -LiteralPath $directDirectory -Filter '*.pdb' -File | Remove-Item -Force

    Copy-Item -LiteralPath (Join-Path $repositoryRoot 'LICENSE') -Destination $directDirectory
    Copy-Item -LiteralPath (Join-Path $repositoryRoot 'THIRD_PARTY_NOTICES.md') -Destination $directDirectory

    foreach ($required in @('ViVeManager.App.exe', 'ViVeManager.Broker.exe', 'LICENSE', 'THIRD_PARTY_NOTICES.md')) {
        if (-not (Test-Path -LiteralPath (Join-Path $directDirectory $required))) {
            throw "Missing $required in $directDirectory"
        }
    }

    $layoutDirectory = Join-Path $outputRoot ("layout\" + $architecture.Manifest)
    Copy-Item -LiteralPath $directDirectory -Destination $layoutDirectory -Recurse
    $manifestSource = Join-Path $repositoryRoot 'src\ViVeManager.App\Package.appxmanifest'
    $manifestText = [System.IO.File]::ReadAllText($manifestSource)
    $manifestText = $manifestText.Replace('ProcessorArchitecture="neutral"',
        'ProcessorArchitecture="' + $architecture.Manifest + '"')
    [System.IO.File]::WriteAllText((Join-Path $layoutDirectory 'AppxManifest.xml'), $manifestText,
        [System.Text.UTF8Encoding]::new($false))

    $msixPath = Join-Path $storeDirectory ("ViVeManager_1.0.0.0_" + $architecture.Manifest + '.msix')
    & $makeAppx pack /d $layoutDirectory /p $msixPath /o
    if ($LASTEXITCODE -ne 0) { throw "makeappx pack failed for $($architecture.Manifest)." }
    Copy-Item -LiteralPath $msixPath -Destination $bundleInput
}

$bundlePath = Join-Path $storeDirectory 'ViVeManager_1.0.0.0_x64_arm64.msixbundle'
& $makeAppx bundle /d $bundleInput /p $bundlePath /o
if ($LASTEXITCODE -ne 0) { throw 'makeappx bundle failed.' }
if (-not (Test-Path -LiteralPath $bundlePath)) { throw 'MSIX bundle was not created.' }

Write-Host "Direct x64:   $(Join-Path $outputRoot 'direct\x64')"
Write-Host "Direct ARM64: $(Join-Path $outputRoot 'direct\arm64')"
Write-Host "Store bundle: $bundlePath"
if ($Unsigned) { Write-Host 'Signing: SKIPPED (unsigned package requested)' }
