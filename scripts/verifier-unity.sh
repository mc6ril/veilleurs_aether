#!/usr/bin/env bash
# Compile le projet et lance les tests dans Unity, sur une copie : le projet peut rester ouvert.
# Usage : scripts/verifier-unity.sh [chemin-de-l-application-à-produire.app]
set -euo pipefail
cd "$(dirname "$0")/.."

VERSION=$(sed -n 's/^m_EditorVersion: //p' ProjectSettings/ProjectVersion.txt)
UNITY="${UNITY:-/Applications/Unity/Hub/Editor/$VERSION/Unity.app/Contents/MacOS/Unity}"
COPY="${VEILLEURS_COPIE:-${TMPDIR:-/tmp}/veilleurs-unity}"
[ -x "$UNITY" ] || { echo "✗ Unity $VERSION introuvable : $UNITY" >&2; exit 1; }

mkdir -p "$COPY"
[ -d "$COPY/Library" ] || { [ -d Library ] && cp -cR Library "$COPY/Library"; } || true
rsync -a --delete Assets "$COPY/"
# Unity réécrit ces deux dossiers dans la copie. Les écraser sans raison lui ferait tout recompiler.
for FOLDER in Packages ProjectSettings; do
  if ! diff -rq "$FOLDER" "$COPY/.source/$FOLDER" >/dev/null 2>&1; then
    mkdir -p "$COPY/.source"
    rsync -a --delete "$FOLDER" "$COPY/"
    rsync -a --delete "$FOLDER" "$COPY/.source/"
  fi
done

run() {
  "$UNITY" -batchmode -projectPath "$COPY" -logFile "$COPY/unity.log" "$@" || {
    grep -E 'error CS|Exception|Aborting|Error building' "$COPY/unity.log" | sort -u | head -40 >&2
    echo "✗ Échec Unity, journal : $COPY/unity.log" >&2
    [ ! -f "$COPY/tests.xml" ] || grep -A6 '<failure>' "$COPY/tests.xml" | head -40 >&2
    exit 1
  }
}

rm -f "$COPY/tests.xml"
run -nographics -runTests -testPlatform EditMode -testResults "$COPY/tests.xml"
sed -n 's/.*<test-run .*total="\([0-9]*\)" passed="\([0-9]*\)" failed="\([0-9]*\)".*/✔ Unity : \2 tests réussis sur \1, \3 en échec/p' "$COPY/tests.xml"

# Unity crée les .meta manquants dans la copie : on les rapporte dans le projet.
(cd "$COPY" && find Assets -name '*.meta' -print0) | while IFS= read -r -d '' META; do
  [ -e "$META" ] || cp "$COPY/$META" "$META"
done

if [ $# -gt 0 ]; then
  run -quit -executeMethod Veilleurs.Editor.PocBuilder.Build -sortie "$1"
  echo "✔ Application : $1"
fi
