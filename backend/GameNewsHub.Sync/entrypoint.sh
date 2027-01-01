#!/bin/sh
set -eu

marker=/tmp/.initial_sync_done
if [ ! -f "$marker" ]; then
    echo "Running initial discovery and hydration (600 days)"
    dotnet GameNewsHub.Sync.dll --SyncRange:Days=600 --SyncRange:RunOnce=true &
    pid=$!
    trap 'kill -TERM "$pid" 2>/dev/null || true; exit 143' TERM INT
    wait "$pid"
    trap - TERM INT
    touch "$marker"
fi

echo "Starting periodic sync with the configured date range"
exec dotnet GameNewsHub.Sync.dll
