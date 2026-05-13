# Presentation Script: QGroundControl + ArduPilot + Unity + ArcGIS + OSM

## 1) Opening (Who/What)
Hello everyone. Today I’ll present the integration I built to connect **ArduPilot**, **QGroundControl**, and **Unity** via **MAVLink**, and to generate a **real-world ArcGIS map** with **OpenStreetMap building footprints**.

The project goal was to make a simulation that is not just a generic game map, but a map tied to real coordinates, real telemetry, and real building data.

---

## 2) Problem Statement
Most Unity drone demos have one or more of these limitations:
- no live autopilot telemetry,
- no ground control station integration,
- fake or handcrafted buildings,
- map and vehicle positions that do not align geographically.

So the main challenge was: how do we keep all systems in one coordinate reality while streaming live flight state?

---

## 3) System Architecture (High Level)
I used this architecture:

- **ArduPilot SITL** as flight controller simulator.
- **QGroundControl** as mission/monitoring UI.
- **Unity** as 3D visualization and gameplay layer.
- **ArcGIS Maps SDK** for georeferenced map/terrain.
- **OSM Overpass** for building footprints.

Data flow:
1. SITL emits MAVLink over UDP.
2. QGC receives MAVLink on UDP 14550.
3. Unity receives MAVLink on UDP 14551.
4. Unity backend pipeline fetches OSM data and generates `output.json`.
5. Unity scene loader reads this JSON and spawns buildings at real-world GPS positions.

---

## 4) What I Implemented (Concrete Files)
### A) Launch and connectivity
- `Assets/Scripts/start_ardupilot.sh`
  - starts SITL,
  - cleans stale processes and blocked ports,
  - publishes MAVLink to **14550** and **14551**.

- `scripts/run_qgc_ardupilot_unity.sh`
  - one-command launcher,
  - starts SITL from project script,
  - opens QGroundControl,
  - prepares workflow for Unity Play mode.

### B) Live MAVLink ingest in Unity
- `Assets/Scripts/MAVLink/MAVLinkReceiver.cs`
  - binds UDP 14551,
  - parses MAVLink packets,
  - handles messages like `GLOBAL_POSITION_INT`, `ATTITUDE`, `HEARTBEAT`,
  - updates drone geolocation through ArcGIS location component,
  - supports smoothing, extrapolation, and debug overlay.

### C) ArcGIS coordinate conversion
- `Assets/Scripts/Map/ArcGISConverter.cs`
  - waits for ArcGIS runtime readiness,
  - converts WGS84 lat/lon/alt to Unity world coordinates,
  - provides readiness and conversion safety checks.

### D) OSM building pipeline
- `uav-terrain-ai/backend/osm.py`
  - queries Overpass endpoints,
  - fetches building geometry and additional context layers.

- `uav-terrain-ai/backend/main.py`
  - creates/reads plan,
  - builds bbox from waypoints,
  - extracts building polygons,
  - writes normalized scene data to `uav-terrain-ai/backend/output.json`.

### E) Scene generation from data
- `Assets/Scripts/Map/SceneLoaderArcgis.cs`
  - waits for JSON + ArcGIS readiness,
  - loads and validates output data,
  - places drone in ArcGIS world,
  - spawns real-world buildings from OSM polygon points.

---

## 5) Runtime Demo Script (Step-by-Step)
### Step 1: Start stack
I run:

```bash
./scripts/run_qgc_ardupilot_unity.sh
```

This starts SITL and opens QGC.

### Step 2: Verify MAVLink in QGC
In QGroundControl I verify heartbeat and live vehicle state.

### Step 3: Start Unity scene
I open:
`Assets/Scenes/DroneSimulateArcGIS.unity`
and press Play.

### Step 4: Backend map generation
Unity invokes the Python backend, which:
- reads mission location,
- creates a bbox,
- requests OSM,
- extracts buildings,
- writes `output.json`.

### Step 5: Real-world rendering
Unity loads ArcGIS map and converts GPS points to world positions.
Buildings are instantiated from OSM polygons at correct map locations.

### Step 6: Live drone sync
As SITL updates position and attitude, Unity receives MAVLink and updates the drone in scene, aligned to the same geospatial reference.

---

## 6) Why This Works Technically
The key technical decision is consistent geospatial reference:
- MAVLink telemetry is global coordinates,
- OSM buildings are global coordinates,
- ArcGIS map is georeferenced global map.

So Unity is not guessing relative placement. It converts all real-world coordinates through ArcGIS conversion, which keeps drone and buildings aligned.

---

## 7) Challenges and Solutions
### Challenge 1: Process collisions / stale ports
- Problem: repeated runs can leave old SITL/MAVProxy processes.
- Solution: startup script clears stale processes and ports before launch.

### Challenge 2: Async readiness race conditions
- Problem: Unity may try generation before ArcGIS or JSON is ready.
- Solution: `SceneLoaderArcgis` waits for both resources and uses guarded initialization.

### Challenge 3: OSM reliability
- Problem: Overpass endpoint may fail intermittently.
- Solution: backend uses retries and fallback endpoint list.

---

## 8) Validation Checklist
I validate success with:
- QGC receiving telemetry on 14550.
- Unity no bind errors on 14551.
- ArcGIS readiness logs appear.
- `output.json` contains `buildings` data.
- Buildings visible in the scene.
- Drone movement updates live from MAVLink.

---

## 9) What This Enables Next
This foundation supports:
- mission replay and analysis,
- autonomous path testing in city geometry,
- obstacle/risk evaluation using real footprints,
- reward/score logic tied to real building interaction.

---

## 10) Closing
In summary, I built an end-to-end geospatial simulation loop:
- autopilot simulation,
- ground control integration,
- real-time Unity visualization,
- real-world map and buildings.

The result is a practical digital test environment that stays synchronized across flight control, map data, and 3D rendering.
