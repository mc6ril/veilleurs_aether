#!/usr/bin/env bash
# Compile le projet et lance les tests dans Unity, sur des copies : le projet peut rester ouvert.
# EditMode (règles, adapters) et PlayMode (la vraie scène, avec de vrais clics) tournent en même temps,
# chacun sur sa copie, car Unity n'ouvre pas deux fois le même projet.
# Usage : scripts/verifier-unity.sh [chemin-de-l-application-à-produire.app]
set -euo pipefail
cd "$(dirname "$0")/.."

# Unity lirait un chemin relatif depuis sa copie : l'application partirait ailleurs sans prévenir.
OUTPUT="${1:-}"
case "$OUTPUT" in "" | /*) ;; *) OUTPUT="$PWD/$OUTPUT" ;; esac

VERSION=$(sed -n 's/^m_EditorVersion: //p' ProjectSettings/ProjectVersion.txt)
UNITY="${UNITY:-/Applications/Unity/Hub/Editor/$VERSION/Unity.app/Contents/MacOS/Unity}"
COPIES="${VEILLEURS_COPIE:-${TMPDIR:-/tmp}/veilleurs-unity}"
[ -x "$UNITY" ] || { echo "✗ Unity $VERSION introuvable : $UNITY" >&2; exit 1; }

synchronize() {
  local COPY=$1
  mkdir -p "$COPY/.source"
  if [ ! -d "$COPY/Library" ]; then
    local MODEL=Library
    [ -d "$COPIES-EditMode/Library" ] && MODEL="$COPIES-EditMode/Library"
    [ ! -d "$MODEL" ] || cp -cR "$MODEL" "$COPY/Library"
  fi
  rsync -a --delete Assets "$COPY/"
  # Unity réécrit ces deux dossiers dans la copie. Les écraser sans raison lui ferait tout recompiler.
  for FOLDER in Packages ProjectSettings; do
    if ! diff -rq "$FOLDER" "$COPY/.source/$FOLDER" >/dev/null 2>&1; then
      rsync -a --delete "$FOLDER" "$COPY/"
      # L'assistant IA de Unity cherche un serveur et fait échouer les tests au hasard : les copies s'en passent.
      if [ "$FOLDER" = Packages ]; then
        jq 'del(.dependencies["com.unity.ai.assistant"])' Packages/manifest.json >"$COPY/Packages/manifest.json"
      fi
      rsync -a --delete "$FOLDER" "$COPY/.source/"
    fi
  done
}

run() {
  local COPY=$1
  "$UNITY" -batchmode -projectPath "$COPY" -logFile "$COPY/unity.log" "${@:2}" && return 0
  {
    echo "✗ Échec Unity, journal : $COPY/unity.log"
    grep -E 'error CS|Aborting|Error building' "$COPY/unity.log" | sort -u | head -40
    [ ! -f "$COPY/tests.xml" ] || sed -n '/<test-case .*result="Failed"/,/<\/test-case>/p' "$COPY/tests.xml" | grep -v property | head -60
  } >&2 || true
  return 1
}

run_tests() {
  local MODE=$1 COPY="$COPIES-$1"
  rm -f "$COPY/tests.xml"
  run "$COPY" "${@:2}" -runTests -testPlatform "$MODE" -testResults "$COPY/tests.xml" || return 1
  local COUNTS
  COUNTS=$(sed -n 's/.*<test-run .* total="\([0-9]*\)" passed="\([0-9]*\)".*/\2 sur \1/p' "$COPY/tests.xml")
  [ -n "$COUNTS" ] && [ "${COUNTS%% *}" -gt 0 ] || { echo "✗ $MODE : aucun test lancé" >&2; return 1; }
  echo "✔ $MODE : $COUNTS tests réussis"
}

synchronize "$COPIES-EditMode"
synchronize "$COPIES-PlayMode"

run_tests EditMode -nographics & EDIT=$!
run_tests PlayMode & PLAY=$!
FAILED=0
wait "$EDIT" || FAILED=1
wait "$PLAY" || FAILED=1
[ "$FAILED" -eq 0 ] || exit 1

# Unity crée les .meta manquants dans la copie : on les rapporte dans le projet.
(cd "$COPIES-EditMode" && find Assets -name '*.meta' -print0) | while IFS= read -r -d '' META; do
  [ -e "$META" ] || cp "$COPIES-EditMode/$META" "$META"
done

if [ -n "$OUTPUT" ]; then
  run "$COPIES-EditMode" -nographics -quit -executeMethod Veilleurs.Editor.PocBuilder.Build -sortie "$OUTPUT"
  echo "✔ Application : $OUTPUT"
fi
