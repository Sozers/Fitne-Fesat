# Google Play için imzalı mağaza paketi (AAB) derler.
# Parola ekranda görünmeden sorulur; yalnız bu derleme sürecine ortam değişkeniyle verilir, hiçbir dosyaya yazılmaz.
# Unity Editör bu projeyi açıkken çalışmaz; önce Unity'yi kapatın.
#
# Kullanım:
#   powershell -ExecutionPolicy Bypass -File Araclar\android_magaza_aab.ps1 -SurumKodu 1
# Her Google Play yüklemesinde sürüm kodu bir öncekinden büyük olmalı (1, 2, 3, ...).
param(
    [Parameter(Mandatory = $true)][int]$SurumKodu,
    [string]$Anahtar = '',
    [string]$TakmaAd = 'fitnefesat',
    [string]$Unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.9f1\Editor\Unity.exe'
)
$ErrorActionPreference = 'Stop'
$kok = Split-Path -Parent $PSScriptRoot

# Anahtar: verilmediyse bu klasörün Imza\yukleme.keystore dosyası, o yoksa ana klasörünki.
if (-not $Anahtar) {
    $Anahtar = Join-Path $kok 'Imza\yukleme.keystore'
    if (-not (Test-Path $Anahtar)) { $Anahtar = 'C:\Dev\FitneFesat\Imza\yukleme.keystore' }
}
if (-not (Test-Path $Anahtar)) { throw "Yükleme anahtarı bulunamadı: $Anahtar" }

# Unity derleme sırasında bu iki dosyaya yazar (anahtar yolu, satır sonları); derlemeden sonra eski hâlleri geri konur.
$korunan = @('ProjectSettings\ProjectSettings.asset', 'Assets\Plugins\Android\gradleTemplate.properties') | ForEach-Object { Join-Path $kok $_ }
$yedek = @{}
foreach ($f in $korunan) { if (Test-Path $f) { $yedek[$f] = [IO.File]::ReadAllBytes($f) } }

# Parola: ortamda FF_ANAHTAR_PAROLA hazırsa o kullanılır (ör. otomatik deneme), yoksa gizli sorulur.
$bstr = [IntPtr]::Zero
if (-not $env:FF_ANAHTAR_PAROLA) {
    $guvenli = Read-Host -AsSecureString 'Yükleme anahtarının parolası'
    $bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($guvenli)
}
try {
    $env:FF_ANAHTAR = $Anahtar
    $env:FF_ANAHTAR_ADI = $TakmaAd
    if ($bstr -ne [IntPtr]::Zero) { $env:FF_ANAHTAR_PAROLA = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr) }
    $gunluk = Join-Path $kok 'Logs\derleme_magaza_aab.log'
    New-Item -ItemType Directory -Force (Split-Path $gunluk) | Out-Null
    Write-Output "Derleniyor (sürüm kodu $SurumKodu). Birkaç dakika sürer..."
    $p = Start-Process -FilePath $Unity -Wait -PassThru -NoNewWindow -ArgumentList @(
        '-batchmode', '-quit', '-buildTarget', 'Android',
        '-projectPath', "`"$kok`"",
        '-executeMethod', 'FitneFesat.EditorTools.ProjectSetup.BuildStoreBundleFromEnvironment',
        '-androidSurumKodu', "$SurumKodu",
        '-logFile', "`"$gunluk`"")
}
finally {
    # Parola bellekten ve ortamdan silinir.
    if ($bstr -ne [IntPtr]::Zero) { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr) }
    Remove-Item Env:FF_ANAHTAR_PAROLA, Env:FF_ANAHTAR, Env:FF_ANAHTAR_ADI -ErrorAction SilentlyContinue
    foreach ($f in $yedek.Keys) { [IO.File]::WriteAllBytes($f, $yedek[$f]) }
}

$aab = Join-Path $kok 'Builds\Android\FitneFesat-Magaza.aab'
if ($p.ExitCode -eq 0 -and (Test-Path $aab)) {
    Write-Output "Hazır: $aab ($([math]::Round((Get-Item $aab).Length / 1MB, 1)) MB)"
} else {
    Write-Output "Derleme başarısız (çıkış kodu $($p.ExitCode)). Ayrıntı: $gunluk"
    Select-String -Path $gunluk -Pattern 'BuildFailedException|error CS|Keystore|keystore' | Select-Object -First 5 | ForEach-Object { $_.Line }
    exit 1
}
