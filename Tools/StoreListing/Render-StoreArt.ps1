$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$source = Join-Path $repo 'Assets/_Project/Art/Menu/Resources/MainMenuArtwork.png'
$output = Join-Path $repo 'Art/StoreListing/en-US'
New-Item -ItemType Directory -Path $output -Force | Out-Null

function Draw-TitleLine($graphics, [string]$word, [single]$size, [single]$top, [string]$color) {
    $path = [Drawing.Drawing2D.GraphicsPath]::new()
    $ink = [Drawing.Pen]::new([Drawing.ColorTranslator]::FromHtml('#051c2c'), 10)
    $fill = [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml($color))
    try {
        $path.AddString($word, [Drawing.FontFamily]::new('Arial Black'), 0, $size,
            [Drawing.PointF]::new(0, $top), [Drawing.StringFormat]::GenericTypographic)
        $bounds = $path.GetBounds()
        $position = [Drawing.Drawing2D.Matrix]::new()
        try {
            $position.Translate(-$bounds.X, 0)
            $position.Scale([Math]::Min(1, 274 / $bounds.Width), 1, [Drawing.Drawing2D.MatrixOrder]::Append)
            $path.Transform($position)
        } finally {
            $position.Dispose()
        }
        $ink.LineJoin = [Drawing.Drawing2D.LineJoin]::Round
        $graphics.DrawPath($ink, $path)
        $graphics.FillPath($fill, $path)
    } finally {
        $path.Dispose()
        $ink.Dispose()
        $fill.Dispose()
    }
}

$art = [Drawing.Image]::FromFile($source)
$icon = [Drawing.Bitmap]::new(512, 512, [Drawing.Imaging.PixelFormat]::Format32bppArgb)
$feature = [Drawing.Bitmap]::new(1024, 500, [Drawing.Imaging.PixelFormat]::Format24bppRgb)
$iconGraphics = [Drawing.Graphics]::FromImage($icon)
$featureGraphics = [Drawing.Graphics]::FromImage($feature)
try {
    $iconGraphics.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $iconGraphics.DrawImage($art, [Drawing.Rectangle]::new(0, 0, 512, 512),
        [Drawing.Rectangle]::new(914, 236, 574, 574), [Drawing.GraphicsUnit]::Pixel)
    $icon.Save((Join-Path $output 'app-icon.png'), [Drawing.Imaging.ImageFormat]::Png)

    $featureGraphics.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $featureGraphics.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $featureGraphics.DrawImage($art, [Drawing.Rectangle]::new(0, 0, 1024, 500),
        [Drawing.Rectangle]::new(0, 154, 1536, 750), [Drawing.GraphicsUnit]::Pixel)
    $featureGraphics.TranslateTransform(38, 141)
    $featureGraphics.RotateTransform(-5.5)
    Draw-TitleLine $featureGraphics 'WOBBLE' 66 0 '#fff6de'
    Draw-TitleLine $featureGraphics 'BRAWL' 80 66 '#c6f23d'
    $feature.Save((Join-Path $output 'feature-graphic.png'), [Drawing.Imaging.ImageFormat]::Png)
} finally {
    $iconGraphics.Dispose()
    $featureGraphics.Dispose()
    $icon.Dispose()
    $feature.Dispose()
    $art.Dispose()
}
Write-Output "Rendered both Google Play graphics to $output"
