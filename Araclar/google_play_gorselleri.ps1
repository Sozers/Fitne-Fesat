# Google Play mağaza görselleri: 512x512 simge ve 1024x500 tanıtım görseli.
# Görseller oyunun kendi resimlerinden kurulur (ana menü gecesi, tezhip çerçevesi, El Messiri ve Alegreya).
# Kullanım (depo kökünden):  powershell -ExecutionPolicy Bypass -File Araclar\google_play_gorselleri.ps1
param([string]$Kok = (Split-Path -Parent $PSScriptRoot))

Add-Type -AssemblyName System.Drawing
$ErrorActionPreference = 'Stop'

$ui     = Join-Path $Kok 'Assets\FitneVeFesat\UI\Arayuz'
$cikis  = Join-Path $Kok 'Magaza\GooglePlay'
New-Item -ItemType Directory -Force $cikis | Out-Null

function Yeni-Grafik($bmp) {
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.InterpolationMode  = 'HighQualityBicubic'
    $g.SmoothingMode      = 'AntiAlias'
    $g.PixelOffsetMode    = 'HighQuality'
    $g.TextRenderingHint  = 'AntiAliasGridFit'
    $g.CompositingQuality = 'HighQuality'
    return $g
}

# ------------------------------------------------------------------ 512 x 512 simge
$simge = [System.Drawing.Image]::FromFile((Join-Path $ui 'Uygulama\app_icon.png'))
$s512  = New-Object System.Drawing.Bitmap 512, 512, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = Yeni-Grafik $s512
$g.DrawImage($simge, 0, 0, 512, 512)
$g.Dispose(); $simge.Dispose()
$s512.Save((Join-Path $cikis 'simge-512.png'), [System.Drawing.Imaging.ImageFormat]::Png)
$s512.Dispose()

# ------------------------------------------------------------------ 1024 x 500 tanıtım görseli
$W = 1024; $H = 500
$menu    = [System.Drawing.Bitmap]::FromFile((Join-Path $ui 'ArkaPlanlar\bg_menu.png'))   # 1024 x 1792
$cerceve = [System.Drawing.Image]::FromFile((Join-Path $ui 'Parcalar\ui_logo_frame.png')) # 1792 x 1024

$tuval = New-Object System.Drawing.Bitmap $W, $H, ([System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
$g = Yeni-Grafik $tuval

# Zemin: ana menü resminin üst kısmı (yıldızlı gece, köşe tezhipleri, yan altın çizgiler).
# Üst yarı olduğu gibi, alt yarı aynısının dikey aynası: köşeler ve çerçeve ek yeri olmadan kapanır.
$yari = [int]($H / 2)
$ust = New-Object System.Drawing.Rectangle 0, 0, $W, $yari
$g.DrawImage($menu, $ust, $ust, 'Pixel')
$ayna = $menu.Clone($ust, $menu.PixelFormat)
$ayna.RotateFlip('RotateNoneFlipY')
$g.DrawImage($ayna, (New-Object System.Drawing.Rectangle 0, $yari, $W, ($H - $yari)), (New-Object System.Drawing.Rectangle 0, 0, $W, ($H - $yari)), 'Pixel')
$ayna.Dispose()
# Sağda minyatür pano: Boğaz, şehir ve ateş başındaki roller.
$kaynak = New-Object System.Drawing.Rectangle 18, 560, 988, 940
$ph = 410; $pw = [int]($ph * $kaynak.Width / $kaynak.Height)
$px = $W - 58 - $pw; $py = [int](($H - $ph) / 2)
$golge = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(110, 0, 0, 20))
$g.FillRectangle($golge, $px + 6, $py + 8, $pw, $ph)
$g.DrawImage($menu, (New-Object System.Drawing.Rectangle $px, $py, $pw, $ph), $kaynak, 'Pixel')
$altin = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(226, 178, 66)), 6
$koyu  = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(70, 40, 10)), 1.5
$g.DrawRectangle($altin, $px - 3, $py - 3, $pw + 6, $ph + 6)
$g.DrawRectangle($koyu, $px - 7, $py - 7, $pw + 14, $ph + 14)
$g.DrawRectangle($koyu, $px, $py, $pw, $ph)

# Solda başlık: menüdeki tezhip çerçevesi ve oyunun adı.
$fonts = New-Object System.Drawing.Text.PrivateFontCollection
$fonts.AddFontFile((Join-Path $Kok 'Assets\FitneVeFesat\YaziTipleri\ElMessiri\ElMessiri-Bold.ttf'))
$fonts.AddFontFile((Join-Path $Kok 'Assets\FitneVeFesat\Fonts\Alegreya.ttf'))
$messiri  = $fonts.Families | Where-Object { $_.Name -like 'El Messiri*' } | Select-Object -First 1
$alegreya = $fonts.Families | Where-Object { $_.Name -like 'Alegreya*' } | Select-Object -First 1

$sol = $px - 20                       # başlık alanının genişliği
$cw = [int]($sol - 60); $ch = [int]($cw * $cerceve.Height / $cerceve.Width)
$cx = [int](($sol - $cw) / 2) + 10; $cy = 78
$g.DrawImage($cerceve, $cx, $cy, $cw, $ch)

$ortaX = $cx + $cw / 2.0
$ic = New-Object System.Drawing.RectangleF ($cx + $cw * 0.17), ($cy + $ch * 0.385), ($cw * 0.66), ($ch * 0.33)
$ortala = New-Object System.Drawing.StringFormat
$ortala.Alignment = 'Center'; $ortala.LineAlignment = 'Center'
$baslik = 'Fitne&Fesat'
$boy = 64
do {
    $font = New-Object System.Drawing.Font $messiri, $boy, ([System.Drawing.FontStyle]::Bold), ([System.Drawing.GraphicsUnit]::Pixel)
    $olcu = $g.MeasureString($baslik, $font)
    if ($olcu.Width -le $ic.Width) { break }
    $font.Dispose(); $boy -= 2
} while ($boy -gt 20)
$kirmizi = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(128, 18, 18))
# El Messiri harfleri satır kutusunun üst yanına çizer; biraz aşağı alınır.
$ic.Y += $boy * 0.08
$g.DrawString($baslik, $font, $kirmizi, $ic, $ortala)

$krem  = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(247, 234, 204))
$altnY = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(232, 190, 92))
$f1 = New-Object System.Drawing.Font $alegreya, 32, ([System.Drawing.FontStyle]::Italic), ([System.Drawing.GraphicsUnit]::Pixel)
$f2 = New-Object System.Drawing.Font $alegreya, 22, ([System.Drawing.FontStyle]::Regular), ([System.Drawing.GraphicsUnit]::Pixel)
$y = $cy + $ch + 4
# Tırnak: PowerShell ’ işaretini de tek tırnak sayar; çift tırnak kullanılır.
$g.DrawString("Osmanlı’da gizli rol oyunu", $f1, $krem, (New-Object System.Drawing.RectangleF 0, $y, ($sol + 20), 44), $ortala)
$g.DrawString('6–15 kişi · aynı odada · kendi telefonunla', $f2, $altnY, (New-Object System.Drawing.RectangleF 0, ($y + 44), ($sol + 20), 34), $ortala)

$g.Dispose(); $menu.Dispose(); $cerceve.Dispose()
$tuval.Save((Join-Path $cikis 'tanitim-1024x500.png'), [System.Drawing.Imaging.ImageFormat]::Png)
$tuval.Dispose()
Write-Output "Hazır: $cikis"
