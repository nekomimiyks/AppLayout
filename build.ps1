param([string]$Out = 'AppLayout.exe', [switch]$Store, [ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version,
    [string]$StoreAssets)
# Windows標準の .NET Framework 4 C# コンパイラだけでビルドする。
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }

# 採用したPNGからタスクトレイ～高DPI表示用のICOを作る。
Add-Type -AssemblyName System.Drawing
$ico = Join-Path $here 'src\app.ico'
$source = Join-Path $here 'src\assets\applayout.png'
if (-not (Test-Path -LiteralPath $source)) { throw "Icon source not found: $source" }
# 元画像の白い薄膜と外側の光だけを除く。左右から不透明な輪郭に
# 達したところで止め、内側の淡い色や半透明の画素は変更しない。
function Clear-AppLayoutBackdrop([Drawing.Bitmap]$image) {
    $rect = [Drawing.Rectangle]::new(0, 0, $image.Width, $image.Height)
    $data = $image.LockBits($rect, [Drawing.Imaging.ImageLockMode]::ReadWrite, [Drawing.Imaging.PixelFormat]::Format32bppArgb)
    try {
        $length = 4 * $image.Width
        $row = [byte[]]::new($length)
        for ($y = 0; $y -lt $image.Height; $y++) {
            $ptr = [IntPtr]::Add($data.Scan0, $y * $data.Stride)
            [Runtime.InteropServices.Marshal]::Copy($ptr, $row, 0, $length)
            $left = 0
            $right = $length
            while ($left -lt $right -and $row[$left + 3] -lt 96) { $left += 4 }
            while ($right -gt $left -and $row[$right - 1] -lt 96) { $right -= 4 }
            [Array]::Clear($row, 0, $left)
            [Array]::Clear($row, $right, $length - $right)
            [Runtime.InteropServices.Marshal]::Copy($row, 0, $ptr, $length)
        }
    } finally { $image.UnlockBits($data) }
}

function Get-AppLayoutPng([Drawing.Bitmap]$original, [int]$size) {
    $bmp = [Drawing.Bitmap]::new($size, $size)
    $g = [Drawing.Graphics]::FromImage($bmp)
    $ms = [IO.MemoryStream]::new()
    try {
        $g.Clear([Drawing.Color]::Transparent)
        $g.CompositingQuality = [Drawing.Drawing2D.CompositingQuality]::HighQuality
        $g.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $g.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        # 16px 等では縮小補間で輪郭色が画像端までにじむため、最外周は透明に保つ。
        $g.SetClip([Drawing.Rectangle]::new(1, 1, $size - 2, $size - 2))
        $g.DrawImage($original, [Drawing.Rectangle]::new(0, 0, $size, $size))
        $bmp.Save($ms, [Drawing.Imaging.ImageFormat]::Png)
        return ,$ms.ToArray()
    } finally { $g.Dispose(); $bmp.Dispose(); $ms.Dispose() }
}

$targetSizes = 16,20,24,30,32,36,40,48,60,64,72,80,96,256
if ($StoreAssets -or !(Test-Path -LiteralPath $ico) -or
    (Get-Item -LiteralPath $source).LastWriteTimeUtc -gt (Get-Item -LiteralPath $ico).LastWriteTimeUtc -or
    (Get-Item -LiteralPath $PSCommandPath).LastWriteTimeUtc -gt (Get-Item -LiteralPath $ico).LastWriteTimeUtc) {
    $original = [System.Drawing.Image]::FromFile($source)
    try {
        Clear-AppLayoutBackdrop $original
        $sizes = @($targetSizes + 128 | Sort-Object)
        $pngs = foreach ($size in $sizes) {
            $png = Get-AppLayoutPng $original $size
            if ($StoreAssets -and $size -in $targetSizes) {
                foreach ($suffix in '', '_altform-unplated', '_altform-lightunplated') {
                    $name = "Square44x44Logo.targetsize-$size$suffix.png"
                    [IO.File]::WriteAllBytes((Join-Path $StoreAssets $name), $png)
                }
            }
            ,$png
        }
        if ($StoreAssets) {
            $logos = @{ StoreLogo = 50; Square150x150Logo = 150; Square44x44Logo = 44 }
            foreach ($logo in $logos.Keys) {
                foreach ($scale in 100,125,150,200,250,300,400) {
                    $pixels = [math]::Ceiling($logos[$logo] * $scale / 100)
                    $name = "$logo.scale-$scale.png"
                    [IO.File]::WriteAllBytes((Join-Path $StoreAssets $name), (Get-AppLayoutPng $original $pixels))
                }
            }
        }
        $writer = New-Object System.IO.BinaryWriter ([System.IO.File]::Create($ico))
        try {
            $writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$sizes.Count)
            $offset = 6 + 16 * $sizes.Count
            for ($i = 0; $i -lt $sizes.Count; $i++) {
                $dimension = if ($sizes[$i] -ge 256) { 0 } else { $sizes[$i] }
                $writer.Write([byte]$dimension); $writer.Write([byte]$dimension)
                $writer.Write([byte]0); $writer.Write([byte]0)
                $writer.Write([uint16]1); $writer.Write([uint16]32)
                $writer.Write([uint32]$pngs[$i].Length); $writer.Write([uint32]$offset)
                $offset += $pngs[$i].Length
            }
            foreach ($png in $pngs) { $writer.Write($png) }
        } finally { $writer.Dispose() }
    } finally { $original.Dispose() }
}

$outPath = if ([System.IO.Path]::IsPathRooted($Out)) { $Out } else { Join-Path $here $Out }
$uiDir = Join-Path $here 'src\ui'

$src = @(Get-ChildItem -LiteralPath (Join-Path $here 'src\core') -Filter '*.cs' | ForEach-Object { $_.FullName })
$src += @(Get-ChildItem -LiteralPath $uiDir -Filter '*.cs' | ForEach-Object { $_.FullName })
$resources = @(Get-ChildItem -LiteralPath (Join-Path $here 'src\locales') -Filter '*.json' | ForEach-Object { '/resource:' + $_.FullName + ',AppLayout.Locales.' + $_.Name })
$storeArgs = @()
if ($Store) {
    $metadata = Join-Path $env:WINDIR 'System32\WinMetadata'
    $runtime = Join-Path (Split-Path -Parent $csc) 'System.Runtime.WindowsRuntime.dll'
    $storeArgs = @('/define:STORE_BUILD', "/r:$runtime",
        ('/r:' + (Join-Path $env:WINDIR 'Microsoft.NET\assembly\GAC_MSIL\System.Runtime\v4.0_4.0.0.0__b03f5f7f11d50a3a\System.Runtime.dll')),
        ('/r:' + (Join-Path $metadata 'Windows.ApplicationModel.winmd')),
        ('/r:' + (Join-Path $metadata 'Windows.Services.winmd')),
        ('/r:' + (Join-Path $metadata 'Windows.Foundation.winmd')))
}
$versionResource = $null
try {
    if ($Version -and -not $Store) {
        $versionResource = Join-Path ([IO.Path]::GetDirectoryName($outPath)) ('.appversion-' + [Guid]::NewGuid().ToString('N'))
        [IO.File]::WriteAllText($versionResource, $Version, [Text.Encoding]::ASCII)
        $resources += "/resource:$versionResource,AppLayout.ReleaseVersion"
    }
    & $csc /nologo /target:winexe /optimize+ /platform:anycpu "/out:$outPath" "/win32icon:$ico" "/resource:$ico,AppLayout.AppIcon.ico" `
      /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
      /r:System.Runtime.Serialization.dll $storeArgs $resources $src
    if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
} finally {
    if ($versionResource) { Remove-Item -LiteralPath $versionResource -ErrorAction SilentlyContinue }
}
Write-Output "Build complete: $outPath"
