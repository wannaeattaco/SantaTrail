import requests

def query_osm(bbox):
    import requests

    urls = [
        "https://overpass-api.de/api/interpreter",
        "https://overpass.kumi.systems/api/interpreter"
    ]

    query = f"""
    [out:json][timeout:25];
    (
      way["building"]({bbox['south']},{bbox['west']},{bbox['north']},{bbox['east']});
      way["natural"="water"]({bbox['south']},{bbox['west']},{bbox['north']},{bbox['east']});
      way["waterway"]({bbox['south']},{bbox['west']},{bbox['north']},{bbox['east']});
      way["landuse"="forest"]({bbox['south']},{bbox['west']},{bbox['north']},{bbox['east']});
      way["natural"="wood"]({bbox['south']},{bbox['west']},{bbox['north']},{bbox['east']});
    );
    out body geom;
    """

    for url in urls:
        try:
            print(f"🌍 Trying OSM: {url}")
            res = requests.post(url, data={"data": query}, timeout=20)

            if res.status_code == 200:
                print("✅ OSM success")
                return res.json()

        except Exception as e:
            print("⚠️ Failed:", url)

    print("❌ ALL OSM FAILED → using empty data")
    return {"elements": []}