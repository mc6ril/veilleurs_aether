#!/usr/bin/env bash
# Toutes les vérifications de la CI, sans Unity.
set -euo pipefail
cd "$(dirname "$0")/.."

scripts/verifier-structure.sh
cd dotnet
dotnet restore Veilleurs.slnx --locked-mode
dotnet format Veilleurs.slnx --no-restore --verify-no-changes
dotnet build Veilleurs.slnx --no-restore --configuration Release
dotnet test Veilleurs.slnx --no-build --configuration Release
