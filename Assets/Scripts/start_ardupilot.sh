#!/bin/bash

cd /Users/notebook/ardupilot/ArduCopter

../Tools/autotest/sim_vehicle.py -v ArduCopter --console --map \
--out=127.0.0.1:14550 \
--out=127.0.0.1:14551