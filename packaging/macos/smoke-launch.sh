#!/usr/bin/env bash
# Starts the packaged Mac app for a while and fails if it exits on its own, so a start-up
# crash (like v1.0.0's Login Items crash) stops CI and the release instead of reaching users.
# Usage: packaging/macos/smoke-launch.sh <KeepAwakeTool-macos-arm64.zip> [seconds]
set -uo pipefail

zip="$1"
seconds="${2:-20}"
dir="$(mktemp -d)"
ditto -x -k "$zip" "$dir"
bin="$dir/KeepAwake.app/Contents/MacOS/KeepAwakeTool"

"$bin" > "$dir/stdout.log" 2>&1 &
pid=$!
sleep "$seconds"

if kill -0 "$pid" 2>/dev/null; then
  echo "KeepAwake was still running after ${seconds}s."
  kill "$pid" 2>/dev/null
  wait "$pid" 2>/dev/null
  exit 0
fi

wait "$pid"
echo "::error::KeepAwake exited within ${seconds}s (exit code $?)."
cat "$dir/stdout.log"
find "$HOME/.config/KeepAwakeTool/logs" "$HOME/Library/Application Support/KeepAwakeTool/logs" -type f -exec tail -n 50 {} \; 2>/dev/null
for f in "$HOME"/Library/Logs/DiagnosticReports/KeepAwakeTool*; do
  [ -f "$f" ] && head -n 60 "$f"
done
exit 1
