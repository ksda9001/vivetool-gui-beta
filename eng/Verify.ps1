[CmdletBinding()]
param(
    [switch]$RequireWack,
    [string]$WackPackagePath
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$repositoryRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$failures = [System.Collections.Generic.List[string]]::new()

function Invoke-Check {
    param(
        [Parameter(Mandatory)][string]$Name,
        [Parameter(Mandatory)][scriptblock]$Action
    )
    Write-Host "CHECK: $Name"
    try {
        & $Action
        Write-Host "PASS:  $Name"
    }
    catch {
        $failures.Add("$Name`: $($_.Exception.Message)")
        Write-Host "FAIL:  $Name - $($_.Exception.Message)" -ForegroundColor Red
    }
}

function Invoke-DotNet {
    param([Parameter(ValueFromRemainingArguments = $true)][string[]]$Arguments)
    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet $($Arguments -join ' ') failed with exit code $LASTEXITCODE."
    }
}

function Get-PeMachine {
    param([Parameter(Mandatory)][string]$Path)
    $stream = [System.IO.File]::Open($Path, [System.IO.FileMode]::Open,
        [System.IO.FileAccess]::Read, [System.IO.FileShare]::Read)
    try {
        $reader = [System.IO.BinaryReader]::new($stream)
        try {
            if ($reader.ReadUInt16() -ne 0x5A4D) { throw "$Path is not a PE file." }
            $stream.Position = 0x3C
            $peOffset = $reader.ReadInt32()
            $stream.Position = $peOffset
            if ($reader.ReadUInt32() -ne 0x00004550) { throw "$Path has no PE signature." }
            return $reader.ReadUInt16()
        }
        finally { $reader.Dispose() }
    }
    finally { $stream.Dispose() }
}

Push-Location $repositoryRoot
try {
    Invoke-Check 'Formatting' {
        Invoke-DotNet format 'ViVeManager.slnx' '--verify-no-changes' '--no-restore'
    }

    Invoke-Check 'Upstream license headers' {
        $files = Get-ChildItem 'src\ViVeManager.Interop\Upstream' -Filter '*.cs' -File
        if ($files.Count -lt 6) { throw 'Required ViVe source files are missing.' }
        foreach ($file in $files) {
            $prefix = [System.IO.File]::ReadAllText($file.FullName)
            if (-not $prefix.Contains('ViVe - Windows feature configuration library') -or
                -not $prefix.Contains('GNU General Public License')) {
                throw "$($file.Name) is missing its ViVe GPL notice."
            }
        }
    }

    Invoke-Check 'No unsolicited network or analytics code' {
        & rg -n -i 'HttpClient|WebClient|ApplicationInsights|GoogleAnalytics|Sentry|TelemetryClient' src tests
        if ($LASTEXITCODE -eq 0) { throw 'Network or analytics API reference found in owned source.' }
        if ($LASTEXITCODE -ne 1) { throw "rg failed with exit code $LASTEXITCODE." }
    }

    Invoke-Check 'Built-in language key parity' {
        $english = Get-Content 'src\ViVeManager.App\Localization\en-US.json' -Raw | ConvertFrom-Json -AsHashtable
        $chinese = Get-Content 'src\ViVeManager.App\Localization\zh-CN.json' -Raw | ConvertFrom-Json -AsHashtable
        $enKeys = @($english.strings.Keys | Sort-Object)
        $zhKeys = @($chinese.strings.Keys | Sort-Object)
        if (($enKeys -join "`n") -ne ($zhKeys -join "`n")) {
            throw 'English and Simplified Chinese key sets differ.'
        }
    }

    Invoke-Check 'Manifest policy' {
        $manifest = Get-Content 'src\ViVeManager.App\Package.appxmanifest' -Raw
        foreach ($required in @('MinVersion="10.0.19041.0"', 'Name="runFullTrust"',
                'Name="allowElevation"', 'ProcessorArchitecture="neutral"')) {
            if (-not $manifest.Contains($required)) { throw "Manifest is missing $required." }
        }
        if ($manifest -match 'ProcessorArchitecture="x86"') { throw 'x86 is not allowed.' }
    }

    Invoke-Check 'Release tests' {
        Invoke-DotNet test 'ViVeManager.slnx' '-c' 'Release' '--no-restore'
    }

    Invoke-Check 'x64 WinUI build' {
        Invoke-DotNet build 'src\ViVeManager.App' '-c' 'Release' '-p:Platform=x64' '-r' 'win-x64' '--no-restore'
    }

    Invoke-Check 'ARM64 WinUI cross-build' {
        Invoke-DotNet build 'src\ViVeManager.App' '-c' 'Release' '-p:Platform=ARM64' '-r' 'win-arm64' '--no-restore'
    }

    Invoke-Check 'Assets, direct releases, and Store bundle' {
        & (Join-Path $PSScriptRoot 'Build-Packages.ps1') -Unsigned
        if ($LASTEXITCODE -ne 0) { throw "Build-Packages.ps1 failed with exit code $LASTEXITCODE." }
    }

    Invoke-Check 'PE architecture matrix' {
        $expectations = @(
            @{ Path = 'artifacts\direct\x64\ViVeManager.App.exe'; Machine = 0x8664 },
            @{ Path = 'artifacts\direct\x64\ViVeManager.Broker.exe'; Machine = 0x8664 },
            @{ Path = 'artifacts\direct\arm64\ViVeManager.App.exe'; Machine = 0xAA64 },
            @{ Path = 'artifacts\direct\arm64\ViVeManager.Broker.exe'; Machine = 0xAA64 }
        )
        foreach ($expectation in $expectations) {
            if (-not (Test-Path -LiteralPath $expectation.Path)) { throw "Missing $($expectation.Path)." }
            $actual = Get-PeMachine $expectation.Path
            if ($actual -ne $expectation.Machine) {
                throw "$($expectation.Path) has PE machine 0x$($actual.ToString('X4'))."
            }
        }
    }

    Invoke-Check 'Bundle contains x64 and ARM64 only' {
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $bundles = @(Get-ChildItem 'artifacts\store\*.msixbundle')
        if ($bundles.Count -ne 1) { throw "Expected one bundle, found $($bundles.Count)." }
        $bundle = $bundles[0]
        $archive = [System.IO.Compression.ZipFile]::OpenRead($bundle.FullName)
        try {
            $entry = $archive.Entries | Where-Object FullName -eq 'AppxMetadata/AppxBundleManifest.xml'
            if (-not $entry) { throw 'Bundle manifest is missing.' }
            $reader = [System.IO.StreamReader]::new($entry.Open())
            try { $xml = $reader.ReadToEnd() } finally { $reader.Dispose() }
        }
        finally { $archive.Dispose() }
        if ($xml -notmatch 'Architecture="x64"' -or $xml -notmatch 'Architecture="arm64"') {
            throw 'Bundle is missing x64 or ARM64.'
        }
        if ($xml -match 'Architecture="x86"') { throw 'Bundle unexpectedly contains x86.' }
    }

    $appCert = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\App Certification Kit\appcert.exe'
    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = [Security.Principal.WindowsPrincipal]::new($identity)
    $isAdministrator = $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
    if ((Test-Path -LiteralPath $appCert) -and $isAdministrator) {
        Invoke-Check 'Windows App Certification Kit' {
            if ($WackPackagePath) {
                $packagePath = [System.IO.Path]::GetFullPath($WackPackagePath)
                if (-not (Test-Path -LiteralPath $packagePath -PathType Leaf)) {
                    throw "WACK package was not found: $packagePath"
                }
            }
            else {
                $bundles = @(Get-ChildItem 'artifacts\store\*.msixbundle')
                if ($bundles.Count -ne 1) { throw "Expected one bundle, found $($bundles.Count)." }
                $packagePath = $bundles[0].FullName
            }
            $report = Join-Path $repositoryRoot 'artifacts\store\wack-report.xml'
            if (Test-Path -LiteralPath $report) { Remove-Item -LiteralPath $report -Force }
            $reset = Start-Process -FilePath $appCert -ArgumentList 'reset' -Wait -PassThru -WindowStyle Hidden
            if ($reset.ExitCode -ne 0) { throw "WACK reset failed with exit code $($reset.ExitCode)." }
            $arguments = "test -appxpackagepath `"$packagePath`" -reportoutputpath `"$report`""
            $test = Start-Process -FilePath $appCert -ArgumentList $arguments -Wait -PassThru -WindowStyle Hidden
            if ($test.ExitCode -ne 0) { throw "WACK failed with exit code $($test.ExitCode)." }
            if (-not (Test-Path -LiteralPath $report) -or (Get-Item $report).Length -eq 0) {
                throw 'WACK returned without creating a report.'
            }
        }
    }
    else {
        $reason = if (-not (Test-Path -LiteralPath $appCert)) {
            'appcert.exe is not installed'
        }
        else {
            'an elevated active user session is required'
        }
        if ($RequireWack) {
            $failures.Add("Windows App Certification Kit: $reason.")
            Write-Host "FAIL:  Windows App Certification Kit - $reason." -ForegroundColor Red
        }
        else {
            Write-Host "WACK: SKIPPED ($reason; rerun as administrator with -RequireWack and optionally -WackPackagePath)"
        }
    }
}
finally {
    Pop-Location
}

Write-Host "Verification failures: $($failures.Count)"
foreach ($failure in $failures) { Write-Host " - $failure" -ForegroundColor Red }
if ($failures.Count -gt 0) { exit 1 }
exit 0
