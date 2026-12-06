#!/bin/sh
# Entrypoint script for Sync service
# Handles initial full sync (1 year) vs normal incremental sync

set -e

# Check if this is the first run (check for a marker file)
MARKER_FILE="/app/.initial_sync_done"

if [ ! -f "$MARKER_FILE" ]; then
    echo "First run detected - running initial full sync (365 days)"
    export SyncRange__Days=365
    touch "$MARKER_FILE"
else
    echo "Normal run detected - using configured sync days"
    # Use the configured SyncRange__Days from environment/config
fi

# Execute the actual application
exec dotnet GameNewsHub.Sync.dll