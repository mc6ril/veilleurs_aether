#!/usr/bin/env bash
# Fait jouer le tutoriel par un joueur automatique et affiche les résultats.
# Usage : scripts/simuler.sh [parties-par-ligne]
set -euo pipefail
cd "$(dirname "$0")/../dotnet"
dotnet run --configuration Release --project Simulation -- "${1:-2000}"
