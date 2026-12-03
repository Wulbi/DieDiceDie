# Cuts the Null T-pose concept sheet into one image per view for Tripo multiview input.
# Usage: powershell -File crop_tripo_views.ps1 <sheet.png> <outDir>
# The sheet (1536x1024) holds FRONT | SIDE | BACK figures at y 14-770, labels at y 796-816 and the CENSORED prop
# below; feeding the whole sheet to an image-to-3D model would turn all of that into one mesh.
# The SIDE figure faces the viewer's right, so it shows the character's RIGHT side -> right.png.
# Each figure is cut tight (measured boxes below) and centred on a background-coloured canvas with a margin,
# because the front and side figures are only 14 px apart on the sheet.
param([Parameter(Mandatory)][string]$Sheet, [Parameter(Mandatory)][string]$OutDir)
Add-Type -AssemblyName System.Drawing
$Margin = 40
$views = @(
  @{ Name = 'front'; X0 = 16;  X1 = 626  },
  @{ Name = 'right'; X0 = 640; X1 = 838  },
  @{ Name = 'back';  X0 = 912; X1 = 1522 }
)
$Y0 = 14; $Y1 = 770
New-Item -ItemType Directory -Force $OutDir | Out-Null
$src = [System.Drawing.Bitmap]::new($Sheet)
try {
  $bg = $src.GetPixel(5, 5)
  foreach ($v in $views) {
    $w = $v.X1 - $v.X0; $h = $Y1 - $Y0
    $dst = [System.Drawing.Bitmap]::new($w + 2 * $Margin, $h + 2 * $Margin, [System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
    $g = [System.Drawing.Graphics]::FromImage($dst)
    $g.Clear($bg)
    $g.DrawImage($src, [System.Drawing.Rectangle]::new($Margin, $Margin, $w, $h),
                 [System.Drawing.Rectangle]::new($v.X0, $Y0, $w, $h), [System.Drawing.GraphicsUnit]::Pixel)
    $g.Dispose()
    $out = Join-Path $OutDir ($v.Name + '.png')
    $dst.Save($out, [System.Drawing.Imaging.ImageFormat]::Png)
    "{0}: {1}x{2}, {3} bytes" -f $out, $dst.Width, $dst.Height, (Get-Item $out).Length
    $dst.Dispose()
  }
} finally { $src.Dispose() }
