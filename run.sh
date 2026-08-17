#!/usr/bin/env bash
# Starts the game. Any arguments are passed straight through, e.g. ./run.sh --slot 2 --dev
set -euo pipefail
root="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
exec dotnet run --project "$root/src/FarmSharp.Console" -- "$@"
