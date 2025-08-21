#!/bin/bash

set -e

SMITH_ROOT=$(cd "$(dirname "$0")" && pwd)
cd "$SMITH_ROOT"

# Always shut down any running host/client before starting
echo "[Aevatar Smith] Searching for running Host and Client processes..."

HOST_PIDS=$(ps aux | grep 'Aevatar.Smith.Host' | grep -v grep | awk '{print $2}')
CLIENT_PIDS=$(ps aux | grep 'Aevatar.Smith.Client' | grep -v grep | awk '{print $2}')

if [ -z "$HOST_PIDS" ] && [ -z "$CLIENT_PIDS" ]; then
  echo "[Aevatar Smith] No Host or Client processes found."
fi

if [ -n "$HOST_PIDS" ]; then
  echo "[Aevatar Smith] Host PIDs: $HOST_PIDS"
  kill -9 $HOST_PIDS
  echo "[Aevatar Smith] Killed Host process(es)."
fi

if [ -n "$CLIENT_PIDS" ]; then
  echo "[Aevatar Smith] Client PIDs: $CLIENT_PIDS"
  kill -9 $CLIENT_PIDS
  echo "[Aevatar Smith] Killed Client process(es)."
fi

# Parse arguments
SKIP_BUILD=${1:-false}

# Step 1: Build all projects (unless skipped)
if [ "$SKIP_BUILD" != "true" ] && [ "$SKIP_BUILD" != "--skip-build" ]; then
  echo "[Aevatar Smith] Building all projects..."
  dotnet build aevatar-smith.slnx -c Debug
  echo "[Aevatar Smith] Build completed."
else
  echo "[Aevatar Smith] Skipping build as requested."
fi

# Step 2: Frontend (using JavaScript in wwwroot)
echo "[Aevatar Smith] Using JavaScript-based frontend in Client/wwwroot (Moonbit removed for simplicity)."

# Step 4: Start Host service (in background)
echo "[Aevatar Smith] Starting Host service..."
cd src/Aevatar.Smith.Host
nohup dotnet run --no-build > "$SMITH_ROOT/host.log" 2>&1 &
HOST_PID=$!
echo "[Aevatar Smith] Host started (PID: $HOST_PID), logs at host.log"

# Step 5: Wait for Host to initialize (adjust seconds if needed)
printf "[Aevatar Smith] Waiting for Host to initialize (8s countdown)... "
for i in {8..1}; do
  printf "%s " "$i"
  sleep 1
done
printf "\n"

# Set log paths environment variables for client
export HOST_LOG_PATH="$SMITH_ROOT/host.log"
export CLIENT_LOG_PATH="$SMITH_ROOT/client.log"

# Step 3: Start Client service (in background)
echo "[Aevatar Smith] Starting Client service..."
cd "$SMITH_ROOT/src/Aevatar.Smith.Client"
nohup dotnet run --no-build > "$SMITH_ROOT/client.log" 2>&1 &
CLIENT_PID=$!
echo "[Aevatar Smith] Client started (PID: $CLIENT_PID), logs at client.log"

# Step 4: Wait a moment for Client to start
printf "[Aevatar Smith] Waiting for Client to initialize (3s countdown)... "
for i in {3..1}; do
  printf "%s " "$i"
  sleep 1
done
printf "\n"

# Step 5: Friendly tips
echo "[Aevatar Smith] 🚀 Aevatar Smith is up and running!"
echo "[Aevatar Smith] Host logs: $SMITH_ROOT/host.log"
echo "[Aevatar Smith] Client logs: $SMITH_ROOT/client.log"
echo "[Aevatar Smith] Orleans Dashboard: http://localhost:8080"
echo "[Aevatar Smith] Smith Web Interface: http://localhost:5001"
echo ""
echo "[Aevatar Smith] Available endpoints:"
echo "  - GAgent Discovery: http://localhost:5001/api/gagentdiscovery"
echo "  - Debug API: http://localhost:5001/api/debug"
echo "  - Chat API: http://localhost:5001/api/chat"
echo "  - SignalR Hub: ws://localhost:5001/smithHub"
echo ""
echo "[Aevatar Smith] To stop the services, run: kill $HOST_PID $CLIENT_PID"
echo "[Aevatar Smith] Or run: sh shutdown.sh"
echo ""
echo "[Aevatar Smith] Please open http://localhost:5001 in your browser to start debugging GAgents!"

# Try to open browser (may not work in some environments)
if command -v open >/dev/null 2>&1; then
  # macOS
  open "http://localhost:5001" 2>/dev/null || true
elif command -v xdg-open >/dev/null 2>&1; then
  # Linux
  xdg-open "http://localhost:5001" 2>/dev/null || true
elif command -v start >/dev/null 2>&1; then
  # Windows (WSL)
  start "http://localhost:5001" 2>/dev/null || true
fi