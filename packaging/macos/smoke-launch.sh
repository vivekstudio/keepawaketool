#!/usr/bin/env bash
# Starts the packaged Mac app, checks it is still running after a while, then has it quit
# through the same code path as its Quit button and checks it exits. A start-up crash
# (v1.0.0) or a freeze at Quit (v1.0.1) then stops CI and the release.
# Usage: packaging/macos/smoke-launch.sh <KeepAwakeTool-macos-arm64.zip> [seconds]
set -uo pipefail

zip="$1"
seconds="${2:-20}"
dir="$(mktemp -d)"
ditto -x -k "$zip" "$dir"
bin="$dir/KeepAwake.app/Contents/MacOS/KeepAwakeTool"

show_logs() {
  cat "$dir/stdout.log"
  find "$HOME/.config/KeepAwakeTool/logs" "$HOME/Library/Application Support/KeepAwakeTool/logs" -type f -exec tail -n 50 {} \; 2>/dev/null
  for f in "$HOME"/Library/Logs/DiagnosticReports/KeepAwakeTool*; do
    [ -f "$f" ] && head -n 60 "$f"
  done
}

KEEPAWAKE_SMOKE_QUIT_AFTER="$seconds" "$bin" > "$dir/stdout.log" 2>&1 &
pid=$!

# Still running shortly before it is due to quit means it started cleanly.
sleep $((seconds - 5))
if ! kill -0 "$pid" 2>/dev/null; then
  wait "$pid"; code=$?
  echo "::error::KeepAwake exited during start-up (exit code $code)."
  show_logs
  exit 1
fi
echo "KeepAwake was still running after $((seconds - 5))s."

# Then it must quit by itself within 30 seconds of being asked.
for _ in $(seq 1 35); do
  if ! kill -0 "$pid" 2>/dev/null; then
    wait "$pid"; code=$?
    if [ "$code" -ne 0 ]; then
      echo "::error::KeepAwake quit with exit code $code."
      show_logs
      exit 1
    fi
    echo "KeepAwake quit cleanly."
    exit 0
  fi
  sleep 1
done

echo "::error::KeepAwake did not finish quitting within 30s."
/usr/bin/sample "$pid" 3 -file "$dir/hang.txt" >/dev/null 2>&1 && head -n 120 "$dir/hang.txt"
kill -9 "$pid" 2>/dev/null
show_logs
exit 1
