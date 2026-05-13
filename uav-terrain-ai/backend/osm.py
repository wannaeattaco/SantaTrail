import requests
import time

def query_osm(bbox):
    import requests
    import time

    urls = [
        "https://overpass.kumi.systems/api/interpreter",
        "https://overpass-api.de/api/interpreter"
    ]

    query = f"""
    [out:json][timeout:25];
    (
      way["building"]({bbox['south']},{bbox['west']},{bbox['north']},{bbox['east']});
      way["landuse"="residential"]({bbox['south']},{bbox['west']},{bbox['north']},{bbox['east']});
      way["highway"]({bbox['south']},{bbox['west']},{bbox['north']},{bbox['east']});
      way["natural"="water"]({bbox['south']},{bbox['west']},{bbox['north']},{bbox['east']});
    );
    out body geom;
    """

    headers = {
        "User-Agent": "UnityTerrainBot/1.0",
        "Accept": "application/json"
    }

    for url in urls:
        for attempt in range(2):
            try:
                print(f"🌍 Trying OSM: {url} (attempt {attempt+1})")

                res = requests.post(
                    url,
                    data=query,
                    headers=headers,
                    timeout=15
                )

                if res.status_code == 200:
                    print(f"✅ OSM success ({len(res.json()['elements'])} elements)")
                    return res.json()
                else:
                    print(f"⚠️ Bad status: {res.status_code}")

            except Exception as e:
                print(f"⚠️ Failed: {url} | {e}")

            time.sleep(1)

    print("❌ ALL OSM FAILED → using empty data")
    return {"elements": []}