#!/bin/bash
# Baut die drei Dateien fuer ein Release: Android (signiert), Windows, Linux.
# Aufruf: bash verteilung/Release_Bauen.sh
#
# Fragt nur nach dem Passwort des Schluessels und speichert es nirgends. Die
# Version kommt aus src/PoGoExchange/Directory.Build.props.
# Schluesseldatei und Ergebnis liegen neben dem Projektordner, also ausserhalb
# des Repositorys. Andere Orte: SCHLUESSEL bzw. ZIEL vor dem Aufruf setzen.

set -u -o pipefail

projekt="$(cd "$(dirname "$0")/.." && pwd)"
eltern="$(dirname "$projekt")"
schluessel="${SCHLUESSEL:-$eltern/3b_Schluessel_PoGoExchange/pogoexchange-release.keystore}"
ziel="${ZIEL:-$eltern/3c_Release_PoGoExchange}"
alias_name="pogoexchange"
sdk="${ANDROID_HOME:-$HOME/Android/Sdk}"
jdk="${JAVA_HOME:-/usr/lib/jvm/java-21-openjdk-amd64}"

desktop="PoGoExchange.Desktop/PoGoExchange.Desktop.csproj"
android="PoGoExchange.Android/PoGoExchange.Android.csproj"
tests="PoGoExchange.Tests/PoGoExchange.Tests.csproj"

# Kein Hintergrundprozess soll das Passwort nach dem Bau noch im Speicher haben
export MSBUILDDISABLENODEREUSE=1

arbeit="$(mktemp -d)"
trap 'rm -rf "$arbeit"' EXIT

abbruch() {
  echo "Abbruch: $1"
  exit 1
}

# Fuehrt einen Befehl aus und zeigt seine Ausgabe nur bei einem Fehler
ausfuehren() {
  local schritt="$1"
  shift
  if "$@" > "$arbeit/ausgabe.txt" 2>&1; then
    echo "$schritt: True"
  else
    echo "$schritt: False"
    grep -E 'error|\[FAIL\]' "$arbeit/ausgabe.txt" | sort -u | head -n 20
    echo "--- letzte Zeilen der Ausgabe ---"
    tail -n 15 "$arbeit/ausgabe.txt"
    abbruch "$schritt fehlgeschlagen"
  fi
}

echo "=== Voraussetzungen ==="
for befehl in dotnet zip tar sha256sum; do
  command -v "$befehl" > /dev/null || abbruch "Programm fehlt: $befehl"
done
[ -x "$jdk/bin/keytool" ] || abbruch "JDK nicht gefunden: $jdk"
[ -f "$schluessel" ] || abbruch "Schluesseldatei nicht gefunden: $schluessel"
bau_werkzeuge="$(ls -d "$sdk"/build-tools/*/ 2> /dev/null | sort -V | tail -n 1)"
[ -f "${bau_werkzeuge}lib/apksigner.jar" ] || abbruch "Android-SDK nicht gefunden: $sdk"
cd "$projekt/src/PoGoExchange" || abbruch "Quellordner nicht gefunden"
version="$(dotnet msbuild "$desktop" -getProperty:Version | tr -d '\r')"
[[ "$version" =~ ^[0-9]+\.[0-9]+\.[0-9]+\.[0-9]+$ ]] || abbruch "Version unlesbar: $version"
echo "Version: $version"
echo "Schluesseldatei: $schluessel"

IFS= read -rsp "Passwort des Release-Schluessels: " passwort
echo
[ -n "$passwort" ] || abbruch "kein Passwort eingegeben"
# Gleich hier pruefen, nicht erst nach Minuten beim Signieren
if ! POGO_PASSWORT="$passwort" "$jdk/bin/keytool" -list -v -keystore "$schluessel" \
  -alias "$alias_name" -storepass:env POGO_PASSWORT > "$arbeit/schluessel.txt" 2>&1; then
  abbruch "Schluessel laesst sich nicht oeffnen (Passwort oder Alias falsch)"
fi
soll="$(grep -m 1 'SHA256:' "$arbeit/schluessel.txt" | sed 's/.*SHA256://' \
  | tr -d ' :\r' | tr 'A-F' 'a-f')"
[ ${#soll} -eq 64 ] || abbruch "Fingerabdruck des Schluessels nicht lesbar"
echo "Passwort richtig: True"

echo "=== Tests ==="
ausfuehren "Tests erfolgreich" dotnet test "$tests" -nologo

name="PoGoExchange_$version"

# $1 = Kennung der Plattform fuer .NET, $2 = Ordner fuer das Ergebnis
# Die .pdb-Dateien stammen von Skia und HarfBuzz (100 MB, nur zur Fehlersuche)
desktop_bauen() {
  dotnet publish "$desktop" -c Release -r "$1" --self-contained true \
    -p:PublishSingleFile=true -p:DebugType=none -nologo -o "$2/$name" \
    && rm -f "$2/$name"/*.pdb \
    && cp "$projekt/LICENSE" "$2/$name/LICENSE.txt"
}

echo "=== Windows ==="
ausfuehren "Build erfolgreich" desktop_bauen win-x64 "$arbeit/windows"
[ -f "$arbeit/windows/$name/PoGoExchange.Desktop.exe" ] || abbruch "EXE fehlt"

echo "=== Linux ==="
ausfuehren "Build erfolgreich" desktop_bauen linux-x64 "$arbeit/linux"
# Dateimanager halten die Endung ".Desktop" fuer eine Verknuepfung (.desktop) und
# starten das Programm dann nicht per Doppelklick
mv "$arbeit/linux/$name/PoGoExchange.Desktop" "$arbeit/linux/$name/PoGoExchange" \
  || abbruch "Programmdatei fehlt"
chmod +x "$arbeit/linux/$name/PoGoExchange"

echo "=== Android (dauert einige Minuten) ==="
# Immer frisch bauen, damit keine mit dem Debug-Schluessel signierte APK uebrig ist
rm -rf PoGoExchange.Android/bin/Release PoGoExchange.Android/obj/Release
export POGO_PASSWORT="$passwort"
ausfuehren "Build erfolgreich" dotnet build "$android" -c Release -t:SignAndroidPackage \
  -nologo "-p:AndroidSdkDirectory=$sdk" "-p:JavaSdkDirectory=$jdk" \
  -p:AndroidKeyStore=true "-p:AndroidSigningKeyStore=$schluessel" \
  "-p:AndroidSigningKeyAlias=$alias_name" \
  -p:AndroidSigningStorePass=env:POGO_PASSWORT -p:AndroidSigningKeyPass=env:POGO_PASSWORT
unset POGO_PASSWORT passwort

apk="$(ls PoGoExchange.Android/bin/Release/net*-android/*-Signed.apk 2> /dev/null | head -n 1)"
[ -f "$apk" ] || abbruch "signierte APK nicht gefunden"

"$jdk/bin/java" -jar "${bau_werkzeuge}lib/apksigner.jar" verify --print-certs "$apk" \
  > "$arbeit/signatur.txt" 2>&1 || abbruch "Signatur der APK ungueltig"
ist="$(grep -m 1 'certificate SHA-256 digest:' "$arbeit/signatur.txt" \
  | sed 's/.*digest: *//' | tr -d ' \r')"
[ "$ist" = "$soll" ] || abbruch "APK ist nicht mit dem Release-Schluessel signiert"
echo "Mit Release-Schluessel signiert: True"

"${bau_werkzeuge}aapt2" dump badging "$apk" > "$arbeit/apk.txt" 2>&1 \
  || abbruch "Angaben der APK nicht lesbar"
grep -q "versionName='$version'" "$arbeit/apk.txt" || abbruch "falsche Version in der APK"
if grep -q 'application-debuggable' "$arbeit/apk.txt"; then
  abbruch "APK ist ein Debug-Build"
fi
echo "Version in der APK richtig: True"

echo "=== Lizenzen ==="
pakete="${NUGET_PACKAGES:-$HOME/.nuget/packages}"
lizenzen="$arbeit/LIZENZEN_DRITTER.txt"
cp "$projekt/LIZENZEN_DRITTER.txt" "$lizenzen" || abbruch "LIZENZEN_DRITTER.txt fehlt"
printf '\n\nTEIL 3: MITGELIEFERTE HINWEISE\n==============================\n' >> "$lizenzen"
# $1 = Paket (neueste Version im NuGet-Ordner), $2 = Datei mit den Hinweisen darin
hinweise_anhaengen() {
  local ordner datei
  ordner="$(ls -d "$pakete/$1"/*/ 2> /dev/null | sort -V | tail -n 1)"
  datei="$(find "${ordner:-/nicht-vorhanden}" -maxdepth 1 -iname "$2" 2> /dev/null | head -n 1)"
  [ -s "$datei" ] || abbruch "Lizenzhinweise fehlen: $1 ($2)"
  printf '\n----- %s -----\n\n' "$1" >> "$lizenzen"
  tr -d '\r' < "$datei" >> "$lizenzen"
  echo "$1: True"
}
hinweise_anhaengen microsoft.netcore.app.runtime.linux-x64 third-party-notices.txt
# Dieselbe Datei liegt auch HarfBuzzSharp und den Paketen fuer Windows und Android bei
hinweise_anhaengen skiasharp.nativeassets.linux third-party-notices.txt
hinweise_anhaengen avalonia.angle.windows.natives license
cp "$lizenzen" "$arbeit/windows/$name/" || abbruch "Lizenzdatei nicht kopiert"
cp "$lizenzen" "$arbeit/linux/$name/" || abbruch "Lizenzdatei nicht kopiert"

echo "=== Dateien ==="
ausgabe="$ziel/$version"
mkdir -p "$ausgabe" || abbruch "Zielordner nicht anlegbar: $ausgabe"
# Fuer die APK: Die Lizenzdatei liegt beim Release daneben
cp "$lizenzen" "$ausgabe/" || abbruch "Lizenzdatei nicht kopiert"
# zip ergaenzt ein vorhandenes Archiv, statt es zu ersetzen
rm -f "$ausgabe/${name}_Windows.zip"
cp "$apk" "$ausgabe/${name}_Android.apk" || abbruch "APK nicht kopiert"
(cd "$arbeit/windows" && zip -qr "$ausgabe/${name}_Windows.zip" "$name") \
  || abbruch "ZIP nicht erstellt"
tar -czf "$ausgabe/${name}_Linux.tar.gz" -C "$arbeit/linux" "$name" \
  || abbruch "tar.gz nicht erstellt"
cd "$ausgabe" || abbruch "Zielordner nicht lesbar"
sha256sum "${name}_Android.apk" "${name}_Windows.zip" "${name}_Linux.tar.gz" \
  > SHA256SUMS.txt || abbruch "Pruefsummen nicht erstellt"
for datei in "${name}_Android.apk" "${name}_Windows.zip" "${name}_Linux.tar.gz"; do
  echo "$datei: $(du -h "$datei" | cut -f1)"
done
echo "Ordner: $ausgabe"
echo "Fingerabdruck (SHA256): $soll"
