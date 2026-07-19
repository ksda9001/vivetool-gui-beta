[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

Add-Type -AssemblyName System.Drawing

$repositoryRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$assetDirectory = Join-Path $repositoryRoot 'src\ViVeManager.App\Assets'
[System.IO.Directory]::CreateDirectory($assetDirectory) | Out-Null

$assets = [ordered]@{
    'StoreLogo.png'        = @(50, 50)
    'Square44x44Logo.png'  = @(44, 44)
    'Square150x150Logo.png'= @(150, 150)
    'Wide310x150Logo.png'  = @(310, 150)
    'SplashScreen.png'     = @(620, 300)
}

foreach ($entry in $assets.GetEnumerator()) {
    $width = [int]$entry.Value[0]
    $height = [int]$entry.Value[1]
    $path = Join-Path $assetDirectory $entry.Key
    $bitmap = [System.Drawing.Bitmap]::new($width, $height)
    try {
        $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
        try {
            $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
            $graphics.Clear([System.Drawing.ColorTranslator]::FromHtml('#0F6CBD'))
            $markSize = [Math]::Min($width, $height) * 0.50
            $centerX = $width / 2.0
            $top = ($height - $markSize) / 2.0
            $bottom = $top + $markSize
            $penWidth = [Math]::Max(3.0, [Math]::Min($width, $height) * 0.12)
            $pen = [System.Drawing.Pen]::new([System.Drawing.Color]::White, $penWidth)
            try {
                $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
                $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
                $graphics.DrawLine($pen, $centerX - ($markSize * 0.42), $top, $centerX, $bottom)
                $graphics.DrawLine($pen, $centerX, $bottom, $centerX + ($markSize * 0.42), $top)
            }
            finally {
                $pen.Dispose()
            }
        }
        finally {
            $graphics.Dispose()
        }
        $bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    }
    finally {
        $bitmap.Dispose()
    }

    $check = [System.Drawing.Image]::FromFile($path)
    try {
        if ($check.Width -ne $width -or $check.Height -ne $height) {
            throw "Generated asset $($entry.Key) has unexpected dimensions."
        }
    }
    finally {
        $check.Dispose()
    }
}

Write-Host "Generated $($assets.Count) deterministic assets in $assetDirectory"
