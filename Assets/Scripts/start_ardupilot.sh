#!/bin/bash

set -e

pkill -f "sim_vehicle.py.*ArduCopter" >/dev/null 2>&1 || true
pkill -f "/build/sitl/bin/arducopter" >/dev/null 2>&1 || true
pkill -f "mavproxy.py.*tcp:127.0.0.1:5760" >/dev/null 2>&1 || true

for port in 5760 14550 14551; do
  pids=$(lsof -ti tcp:$port 2>/dev/null || true)
  if [ -n "$pids" ]; then
    kill -9 $pids >/dev/null 2>&1 || true
  fi

  pids=$(lsof -ti udp:$port 2>/dev/null || true)
  if [ -n "$pids" ]; then
    kill -9 $pids >/dev/null 2>&1 || true
  fi
done

sleep 1

cd ~/ardupilot/ArduCopter || exit

python3 ../Tools/autotest/sim_vehicle.py \
-v ArduCopter \
--no-rebuild \
-w \
--console \
--custom-location=13.8455,100.569017,10,0 \
--add-param-file=/Users/notebook/Documents/GitHub/SantaTrail/Assets/Scripts/sitl_unity_safe.parm \
--mavproxy-args='--cmd="set mavfwd true;param set AVOID_ENABLE 0;param set OA_TYPE 0;param set FENCE_ENABLE 0;param set FS_THR_ENABLE 0;param set FS_DR_ENABLE 0;param set FS_EKF_ACTION 0;param set FS_OPTIONS 0;param set GUID_OPTIONS 0;param set GUID_TIMEOUT 0;param set FLTMODE_CH 0;param set RC7_OPTION 0;param set WPNAV_SPEED 700;param set WPNAV_ACCEL 250;param set WPNAV_ACCEL_Z 150;param set WPNAV_RADIUS 200;param set EK3_IMU_MASK 1;param set EK3_PRIMARY 0"' \
--out=udp:127.0.0.1:14550 \
--out=udp:127.0.0.1:14551
