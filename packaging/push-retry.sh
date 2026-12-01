#!/bin/bash
# Push the verjot-island branch through the flaky local proxy; stops on success.
cd "E:/zdwork/Verjot-Island" || exit 1
LOG="$PWD/artifacts/push.log"
echo "retry-push started $(date +%H:%M:%S)" >> "$LOG"
for i in $(seq 1 15); do
  if git push -u origin verjot-island >> "$LOG" 2>&1; then
    echo "PUSH OK at attempt $i $(date +%H:%M:%S)" >> "$LOG"
    exit 0
  fi
  echo "attempt $i failed $(date +%H:%M:%S)" >> "$LOG"
  sleep 90
done
echo "GAVE UP after 15 attempts $(date +%H:%M:%S)" >> "$LOG"
exit 1
