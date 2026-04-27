import json

def load_plan(path):
    with open(path, "r") as f:
        content = f.read()
        print("FILE CONTENT:\n", content[:200])  # debug
        return json.loads(content)

def extract_waypoints(plan):
    items = plan["mission"]["items"]
    waypoints = []

    for item in items:
        params = item.get("params", [])

        if len(params) >= 7:
            lat = params[4]
            lon = params[5]
            alt = params[6]

            if lat and lon:
                waypoints.append({
                    "lat": lat,
                    "lon": lon,
                    "alt": alt
                })

    return waypoints

def create_bbox(waypoints, margin = 0.02):
    lats = [w["lat"] for w in waypoints]
    lons = [w["lon"] for w in waypoints]

    return {
        "south": min(lats) - margin,
        "north": max(lats) + margin,
        "west": min(lons) - margin,
        "east": max(lons) + margin
    }