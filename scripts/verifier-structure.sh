#!/usr/bin/env bash
# Contrôle ce que .NET ne voit pas : fichiers .meta de Unity et dépendances entre couches.
set -euo pipefail
cd "$(dirname "$0")/.."

ERRORS=0
fail() {
  echo "✗ $1" >&2
  ERRORS=1
}

while IFS= read -r -d '' FILE; do
  [ -e "$FILE.meta" ] || fail "Fichier .meta absent : $FILE (ouvrir le projet dans Unity)"
done < <(find Assets/Veilleurs Assets/StreamingAssets -mindepth 1 ! -name '*.meta' ! -name '.DS_Store' -print0 2>/dev/null)

while IFS= read -r -d '' META; do
  [ -e "${META%.meta}" ] || fail "Fichier .meta orphelin : $META"
done < <(find Assets/Veilleurs Assets/StreamingAssets -name '*.meta' -print0 2>/dev/null)

expect_references() {
  local ACTUAL
  ACTUAL=$(jq -r '.references | sort | join(",")' "Assets/Veilleurs/$1/Veilleurs.$1.asmdef")
  [ "$ACTUAL" = "$2" ] || fail "Veilleurs.$1 dépend de « $ACTUAL », attendu « $2 » (ADR 0001)"
}
expect_references Core ""
expect_references Adapters "Veilleurs.Core"
expect_references UI "Veilleurs.Adapters"
expect_references Bootstrap "Veilleurs.Adapters,Veilleurs.Core,Veilleurs.UI"
expect_references Editor "Veilleurs.Bootstrap"

for LAYER in Core Adapters; do
  jq -e '.noEngineReferences' "Assets/Veilleurs/$LAYER/Veilleurs.$LAYER.asmdef" >/dev/null ||
    fail "Veilleurs.$LAYER doit rester indépendant de Unity"
done

expect_pawns() {
  local ID
  while IFS= read -r ID; do
    grep -qE "\.$1-$ID[ ,]" Assets/Veilleurs/UI/Veilleurs.uss || fail "Pion absent de Veilleurs.uss : $1-$ID"
  done < <(jq -r '.[].id' "${@:2}" | sort -u)
}
expect_pawns heros Assets/StreamingAssets/Veilleurs/heros.json
expect_pawns creature Assets/StreamingAssets/Veilleurs/*/creatures.json

for CHRONICLE in Assets/StreamingAssets/Veilleurs/*/; do
  ID=$(basename "$CHRONICLE")
  grep -q "\.terrain-$ID[ ,]" Assets/Veilleurs/UI/Veilleurs.uss || fail "Fond de carte absent de Veilleurs.uss : terrain-$ID"
done

[ "$ERRORS" -eq 0 ] || exit 1
echo "✔ Structure conforme"
