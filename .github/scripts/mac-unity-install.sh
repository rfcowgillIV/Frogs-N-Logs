#!/usr/bin/env bash
# Installs Unity and one build module on a GitHub Mac runner (added Nov 2026, for Apple TV).
#   mac-unity-install.sh <module id>      e.g. appletv
# The version is whatever the project is on (ProjectSettings/ProjectVersion.txt), and the
# download links come from Unity's own release service, so nothing here names a version,
# changeset or file name that could go stale. Writes UNITY_APP (the editor) to $GITHUB_ENV.
set -euo pipefail
module="$1"
ver=$(sed -n 's/^m_EditorVersion: *//p' "$PROJECT_PATH/ProjectSettings/ProjectVersion.txt" | tr -d '\r ')
[ -n "$ver" ] || { echo "::error::Couldn't read the project's Unity version"; exit 1; }
arch=X86_64; [ "$(uname -m)" = "arm64" ] && arch=ARM64
api="https://services.api.unity.com/unity/editor/release/v1/releases?version=$ver&platform=MAC_OS&architecture=$arch&limit=1"
json=$(curl -fsSL "$api")
editor=$(echo "$json" | jq -r '.results[0].downloads[0].url // empty')
modurl=$(echo "$json" | jq -r --arg m "$module" '.results[0].downloads[0].modules[]? | select(.id == $m) | .url' | head -1)
[ -n "$editor" ] || { echo "::error::Unity's release service has no Mac ($arch) download for Unity $ver"; echo "$json" | head -c 2000; exit 1; }
[ -n "$modurl" ] || { echo "::error::Unity $ver has no '$module' module for Mac. Modules offered: $(echo "$json" | jq -r '[.results[0].downloads[0].modules[]?.id] | join(", ")')"; exit 1; }
echo "Unity $ver ($arch)"
echo "  editor: $editor"
echo "  $module: $modurl"

dl() { curl -fsSL --retry 3 --retry-delay 10 -o "$2" "$1"; }
dl "$editor" /tmp/unity-editor.pkg
sudo installer -pkg /tmp/unity-editor.pkg -target / >/dev/null
rm -f /tmp/unity-editor.pkg
dl "$modurl" /tmp/unity-module.pkg
sudo installer -pkg /tmp/unity-module.pkg -target / >/dev/null
rm -f /tmp/unity-module.pkg

app=$(ls -d /Applications/Unity/Unity.app 2>/dev/null || find /Applications -maxdepth 4 -name Unity.app -type d | head -1)
[ -n "$app" ] || { echo "::error::Unity installed, but Unity.app wasn't found"; exit 1; }
echo "Unity is at $app"
ls "$(dirname "$app")/PlaybackEngines" || true
echo "UNITY_APP=$app/Contents/MacOS/Unity" >> "$GITHUB_ENV"
