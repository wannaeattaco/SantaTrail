# QGroundControl + ArduPilot + Unity (MAVLink) + ArcGIS + OSM Buildings

This project already contains the core pieces. Use this guide to run them together.

## What is already wired in this repo

- ArduPilot SITL launcher: `Assets/Scripts/start_ardupilot.sh`
- Auto launch on Play (Unity Editor macOS): `Assets/Scripts/GameMechanic/AutoArduPilotOnPlay.cs`
- Unity MAVLink receiver (UDP): `Assets/Scripts/MAVLink/MAVLinkReceiver.cs`
- ArcGIS conversion: `Assets/Scripts/Map/ArcGISConverter.cs`
- ArcGIS scene loader + OSM buildings from backend JSON: `Assets/Scripts/Map/SceneLoaderArcgis.cs`
- OSM query + building extraction: `uav-terrain-ai/backend/osm.py`, `uav-terrain-ai/backend/main.py`

## MAVLink connection layout

- SITL output `udp:127.0.0.1:14550` -> QGroundControl
- SITL output `udp:127.0.0.1:14551` -> Unity `MAVLinkReceiver`

Confirmed in:
- `Assets/Scripts/start_ardupilot.sh` (`--out=udp:127.0.0.1:14550` and `--out=udp:127.0.0.1:14551`)
- `Assets/Scripts/MAVLink/MAVLinkReceiver.cs` (binds UDP `14551`)

## One-command launcher (from this repo)

Run:

```bash
./scripts/run_qgc_ardupilot_unity.sh
```

This will:
1. start SITL using your existing `Assets/Scripts/start_ardupilot.sh`
2. open QGroundControl
3. print next step (open Unity scene and press Play)

## Unity scene to run

Open and Play:
- `Assets/Scenes/DroneSimulateArcGIS.unity`

What happens on Play:
1. `SceneLoaderArcgis` runs backend `uav-terrain-ai/backend/main.py`
2. backend queries Overpass (OSM) and extracts building footprints
3. backend writes `uav-terrain-ai/backend/output.json`
4. Unity loads JSON, converts lat/lon to ArcGIS world positions, and spawns buildings
5. `MAVLinkReceiver` updates drone geo position from SITL telemetry

## ArcGIS + OSM real-world buildings flow

### ArcGIS basemap/terrain
- ArcGIS map component in scene renders real-world map/terrain.
- `ArcGISConverter` maps WGS84 GPS (lat/lon/alt) to Unity world coordinates.

### OSM building footprints
- Backend Overpass query fetches ways with `"building"` tag.
- Building polygon points are written into `result.buildings[].points[]` in `output.json`.
- `SceneLoaderArcgis.GenerateRealBuildings(...)` instantiates `buildingPrefab` at converted polygon centers.

## If you want larger OSM coverage

Edit margin in:
- `uav-terrain-ai/backend/parser.py` -> `create_bbox(waypoints, margin=0.001)`

Example:
- `0.001` is small area
- `0.003` to `0.01` gives larger area and usually more buildings

## Quick validation checklist

1. Run `./scripts/run_qgc_ardupilot_unity.sh`
2. QGC shows vehicle heartbeat/position
3. In Unity Console, no `MAVLink bind failed on UDP 14551`
4. Unity Console shows JSON/ArcGIS ready logs
5. Buildings appear in ArcGIS scene
6. Drone updates live from SITL telemetry

## Notes

- This setup is currently macOS-oriented (uses `open` and `osascript`).
- `start_ardupilot.sh` kills stale port users on `5760/14550/14551` before SITL boot.
