#!/usr/bin/env bash
# Builds app targets with Unity on a GitHub Mac runner (added Nov 2026, for Apple TV).
#   mac-unity-build.sh "<target> [<target>...]"       e.g. "tvos tvos-sim"
# Same license steps as unity-app-build.sh (Linux): activate, build, and always hand the
# Personal license seat back afterwards. Each target goes to apps/<target>.
set -u
targets="$1"
unity="$UNITY_APP"
lic_dir="/Library/Application Support/Unity"
mkdir -p unity-logs /tmp/BlankProject/Assets

return_license() {
  "$unity" -batchmode -nographics -quit -returnlicense \
    -username "$UNITY_EMAIL" -password "$UNITY_PASSWORD" -logFile unity-logs/return-mac.log >/dev/null 2>&1 || true
  sudo rm -f "$lic_dir/Unity_lic.ulf"
}
trap return_license EXIT

sudo mkdir -p "$lic_dir"
sudo chmod 777 "$lic_dir"
printf "%s" "$UNITY_LICENSE" > "$lic_dir/Unity_lic.ulf"
act=1
if [ -n "${UNITY_SERIAL:-}" ]; then
  "$unity" -batchmode -nographics -quit -serial "$UNITY_SERIAL" \
    -username "$UNITY_EMAIL" -password "$UNITY_PASSWORD" \
    -projectPath /tmp/BlankProject -logFile unity-logs/activate-mac.log
  act=$?
fi
if [ $act -ne 0 ]; then
  "$unity" -batchmode -nographics -quit \
    -username "$UNITY_EMAIL" -password "$UNITY_PASSWORD" \
    -projectPath /tmp/BlankProject -logFile unity-logs/activate-mac.log || true
fi

failed=""
for target in $targets; do
  echo "::group::Unity build: $target"
  mkdir -p "apps/$target"
  # Open the project already on the right platform, so the scripts are compiled for it
  # before the build starts (switching and building in one go fails with "script class
  # layout is incompatible between the editor and the player").
  case "$target" in tvos|tvos-sim) build_target=tvOS ;; ios) build_target=iOS ;; *) build_target=OSXUniversal ;; esac
  FROGS_APP_TARGET="$target" FROGS_APP_PATH="$PWD/apps/$target" \
    "$unity" -batchmode -nographics -accept-apiupdate \
      -username "$UNITY_EMAIL" -password "$UNITY_PASSWORD" \
      -projectPath "$PWD/$PROJECT_PATH" -buildTarget "$build_target" \
      -executeMethod FrogsNLogs.EditorTools.AppBuilds.Build \
      -logFile "unity-logs/build-$target.log"
  code=$?
  echo "build exit code: $code"
  grep "\[FrogsApp\]" "unity-logs/build-$target.log" || true
  if [ $code -ne 0 ]; then
    msg=$(grep -E "error CS[0-9]+|\[FrogsApp\]|Error building|BuildFailedException|Exception:|Failed to|Build Finished|licens|il2cpp|Xcode" \
          "unity-logs/build-$target.log" 2>/dev/null | sort -u | head -120 | sed 's/%/%25/g' | awk '{printf "%s%%0A", $0}')
    echo "::error title=$target build failed (exit $code)::${msg:0:60000}"
    failed="$failed $target"
  fi
  echo "::endgroup::"
done
[ -z "$failed" ] || { echo "Failed:$failed"; exit 1; }
