#!/bin/bash
# Fitne&Fesat: Unity Build Automation iOS derlemesinden sonra .ipa dosyasını App Store Connect'e
# (TestFlight) yükler. Bulut hedefinin "Post-build script" alanına: Araclar/ios_testflight_yukle.sh
#
# Hedefin ortam değişkenleri (gizlidir, depoya yazılmaz):
#   ASC_KEY_ID      App Store Connect API anahtarının kimliği
#   ASC_ISSUER_ID   API sayfasındaki "Issuer ID"
#   ASC_KEY_BASE64  AuthKey_<kimlik>.p8 dosyasının tek satır Base64 hali
# Windows'ta Base64 için (PowerShell):
#   [Convert]::ToBase64String([IO.File]::ReadAllBytes("AuthKey_XXXX.p8"))
#
# Bu dosya LF satır sonlarıyla saklanır (.gitattributes); CRLF olursa Mac'te çalışmaz.
set -u

IPA="${UNITY_PLAYER_PATH:-}"
# Bulut, derleme başarısız olsa da bu betiği çalıştırır; o zaman yüklenecek dosya yoktur.
if [ -z "$IPA" ] || [ ! -f "$IPA" ]; then
  echo "Fitne&Fesat: yüklenecek .ipa yok, yükleme atlandı."
  exit 0
fi

KEY_ID="$(printf '%s' "${ASC_KEY_ID:-}" | tr -d '[:space:]')"
ISSUER="$(printf '%s' "${ASC_ISSUER_ID:-}" | tr -d '[:space:]')"
KEY_B64="$(printf '%s' "${ASC_KEY_BASE64:-}" | tr -d '[:space:]')"
if [ -z "$KEY_ID" ] || [ -z "$ISSUER" ] || [ -z "$KEY_B64" ]; then
  echo "Fitne&Fesat: ASC_KEY_ID, ASC_ISSUER_ID ve ASC_KEY_BASE64 gerekli; yükleme yapılmadı."
  exit 1
fi

KEY_DIR="$HOME/.appstoreconnect/private_keys"
KEY_FILE="$KEY_DIR/AuthKey_${KEY_ID}.p8"
LOG="$(mktemp)"
trap 'rm -f "$KEY_FILE" "$LOG"' EXIT

mkdir -p "$KEY_DIR"
if ! printf '%s' "$KEY_B64" | base64 --decode > "$KEY_FILE" 2>/dev/null || ! grep -q "BEGIN PRIVATE KEY" "$KEY_FILE"; then
  echo "Fitne&Fesat: ASC_KEY_BASE64 geçerli bir .p8 anahtarı değil."
  exit 1
fi
chmod 600 "$KEY_FILE"
export API_PRIVATE_KEYS_DIR="$KEY_DIR"

echo "Fitne&Fesat: $(basename "$IPA") App Store Connect'e yükleniyor..."
xcrun altool --upload-app --type ios --file "$IPA" --apiKey "$KEY_ID" --apiIssuer "$ISSUER" 2>&1 | tee "$LOG"
STATUS=${PIPESTATUS[0]}
if [ "$STATUS" -ne 0 ] || grep -q -E "ERROR ITMS-|UPLOAD FAILED|Failed to upload" "$LOG"; then
  echo "Fitne&Fesat: yükleme başarısız (yukarıdaki iletiye bakın)."
  exit 1
fi
echo "Fitne&Fesat: yüklendi. App Store Connect birkaç dakikada işleyip TestFlight'ta gösterir."
