#!/bin/bash

echo "[Aevatar Smith] Shutting down Smith services..."

# Find and kill all Smith processes
HOST_PIDS=$(ps aux | grep 'Aevatar.Smith.Host' | grep -v grep | awk '{print $2}')
CLIENT_PIDS=$(ps aux | grep 'Aevatar.Smith.Client' | grep -v grep | awk '{print $2}')

if [ -n "$HOST_PIDS" ]; then
  echo "[Aevatar Smith] Stopping Host processes: $HOST_PIDS"
  kill -TERM $HOST_PIDS
  sleep 2
  # Force kill if still running
  kill -9 $HOST_PIDS 2>/dev/null || true
  echo "[Aevatar Smith] Host processes stopped."
else
  echo "[Aevatar Smith] No Host processes found."
fi

if [ -n "$CLIENT_PIDS" ]; then
  echo "[Aevatar Smith] Stopping Client processes: $CLIENT_PIDS"
  kill -TERM $CLIENT_PIDS
  sleep 2
  # Force kill if still running
  kill -9 $CLIENT_PIDS 2>/dev/null || true
  echo "[Aevatar Smith] Client processes stopped."
else
  echo "[Aevatar Smith] No Client processes found."
fi

echo "[Aevatar Smith] Shutdown complete."