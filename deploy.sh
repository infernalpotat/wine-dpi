#!/usr/bin/env bash
# Build WineDpi.dll and copy it into an Affinity install's apl/plugins folder.
set -euo pipefail

ROOT="$(cd "$(dirname "$0")" && pwd)"
AFFINITY_DIR="${1:-${AFFINITY_DIR:-$HOME/.AffinityLinux/drive_c/Program Files/Affinity/Affinity}}"
PLUGIN_DIR="$AFFINITY_DIR/apl/plugins"

if [[ ! -f "$AFFINITY_DIR/AffinityPluginLoader.dll" ]]; then
    echo "Affinity Plugin Loader not found in:" >&2
    echo "  $AFFINITY_DIR" >&2
    echo "Pass the Affinity install directory as the first argument." >&2
    exit 1
fi

dotnet build -c Release -p:AffinityDir="$AFFINITY_DIR" "$ROOT/WineDpi.csproj"
mkdir -p "$PLUGIN_DIR"
cp -v "$ROOT/bin/Release/net48/WineDpi.dll" "$PLUGIN_DIR/WineDpi.dll"
echo "Installed. Launch Affinity through AffinityHook.exe, then open Edit → Settings → Wine DPI."
