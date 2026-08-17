#!/usr/bin/env pwsh
# Starts the game. Any arguments are passed straight through, e.g. .\run.ps1 --slot 2 --dev
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
dotnet run --project (Join-Path $root 'src/FarmSharp.Console') -- @args
