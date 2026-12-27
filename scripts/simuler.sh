#!/usr/bin/env bash
# Fait jouer une Chronique par un joueur automatique et affiche les résultats.
# Usage : scripts/simuler.sh [tutoriel|chronique-1] [parties-par-ligne]
set -euo pipefail
cd "$(dirname "$0")/../dotnet"
dotnet run --configuration Release --project Simulation -- "${1:-tutoriel}" "${2:-2000}"
