#!/bin/sh
set -e

ROLE="${App__Role:-api}"

if [ "$ROLE" = "worker" ]; then
    echo "Starting Vidyalaya Background Worker..."
    exec dotnet /app/worker/Host.Worker.dll
else
    echo "Starting Vidyalaya API Server..."
    exec dotnet /app/api/Host.Api.dll
fi
