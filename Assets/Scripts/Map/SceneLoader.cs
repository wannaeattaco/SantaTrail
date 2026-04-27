using UnityEngine;
using System.IO;
using System.Diagnostics;
using Debug = UnityEngine.Debug;
using System.Collections;
[System.Serializable]
public class Features
{
    
    public float 
    
    elevation_range;
    public float building_density;
    public bool water_present;
    public float vegetation_density;
}

[System.Serializable]
public class GPSWaypoint
{
    public float lat;
    public float lon;
    public float alt;
}

[System.Serializable]
public class Result
{
    public string scene;
    public Features features;
    public GPSWaypoint[] waypoints;
    public GPSWaypoint[][] rivers;
    public float[] elevation_data;
    public int grid_size;
}

public class SceneLoader : MonoBehaviour
{
    [Header("Camera")]
public Camera droneCamera;
    public float scale = 5000f;
    GPSConverter gps;
    
    float waterHeight = -1f;

    [Header("Python Script")]
    public string pythonPath = "/Users/notebook/.pyenv/versions/3.10.18/bin/python3";
    public string scriptPath = "/Users/notebook/Unity/DroneSim/uav-terrain-ai/backend/main.py";
    public string outputPath = "/Users/notebook/Unity/DroneSim/uav-terrain-ai/backend/output.json";
    [Header("Prefabs")]
    public GameObject treePrefab;
    public GameObject buildingPrefab;

    Terrain terrain;
void Awake()
{
    gps = FindObjectOfType<GPSConverter>();

    if (gps == null)
        Debug.LogError("❌ GPSConverter not found in scene");
}

void Start()
{
    
    Random.InitState(System.DateTime.Now.Millisecond);
    SetupDroneReference();

    if (droneCamera != null)
    {
        droneCamera.farClipPlane = 20000f;
        Debug.Log("✅ Using drone camera: " + droneCamera.name);
    }
    else
    {
        Debug.LogError("❌ Drone camera not assigned!");
    }
    Debug.Log("Running Python at: " + scriptPath);
    Debug.Log("Expecting JSON at: " + outputPath);

    RunPython();
    StartCoroutine(WaitForJson());
}

    // =========================
    // WAIT FOR JSON (FIXED)
    // =========================
    IEnumerator WaitForJson()
{
    float timeout = 30f;
    float timer = 0f;

    Debug.Log("⏳ Waiting for JSON...");

    while (timer < timeout)
    {
        if (File.Exists(outputPath))
        {
            try
            {
                string content = File.ReadAllText(outputPath);

                if (!string.IsNullOrEmpty(content))
                {
                    Debug.Log("✅ JSON READY");
                    break;
                }
            }
            catch
            {
                // file might still be writing
            }
        }

        timer += Time.deltaTime;
        yield return null;
    }

    if (!File.Exists(outputPath))
    {
        Debug.LogError("❌ JSON not found after waiting");
        yield break;
    }

    LoadAndGenerate();
}
    void LoadAndGenerate()
    {
        string json = File.ReadAllText(outputPath);
        Result result = JsonUtility.FromJson<Result>(json);

        Debug.Log($"Elevation sample → {result.elevation_data[0]}");

        GenerateTerrain(result);

        CarveRiversIntoTerrain(result);

        

        bool hasWater = result.features.water_present;

        // only small chance if no real water
        if (!hasWater && Random.value > 0.9f)
            hasWater = true;

        if (hasWater)
        {
            GenerateWater();
            Debug.Log("🌊 Water generated");
        }

        GenerateScene(result);
        DrawPath(result);
        DrawRivers(result);
    }

    // =========================
    // TERRAIN (FIXED)
    // =========================
void GenerateTerrain(Result result)
{
    int size = result.grid_size;

    TerrainData terrainData = new TerrainData();
    terrainData.heightmapResolution = size + 1;
    terrainData.size = new Vector3(scale, 6000f, scale);

    float[,] heights = new float[size + 1, size + 1];

    float min = float.MaxValue;
    float max = float.MinValue;

    foreach (float h in result.elevation_data)
    {
        if (h > max) max = h;
        if (h < min) min = h;
    }

    float range = max - min;
    if (range < 0.01f) range = 1f;

    for (int y = 0; y < size + 1; y++)
    {
        for (int x = 0; x < size + 1; x++)
        {
            int index = Mathf.Clamp((size - 1 - y) * size + x, 0, result.elevation_data.Length - 1);

            float normalized = (result.elevation_data[index] - min) / range;

            float nx = (float)x / size;
            float ny = (float)y / size;

            float baseHeight = Mathf.Pow(normalized, 0.6f);

            float large = Mathf.PerlinNoise(nx * 3f, ny * 3f);
            float ridge = Mathf.Abs(Mathf.PerlinNoise(nx * 8f, ny * 8f) - 0.5f);
            ridge = 1f - ridge;
            ridge *= ridge;

            float detail = Mathf.PerlinNoise(nx * 20f, ny * 20f) * 0.15f;

            float height =
                baseHeight * 0.5f +
                large * 0.3f +
                ridge * 0.6f +
                detail;

            heights[y, x] = Mathf.Clamp01(height);
        }
    }

    terrainData.SetHeights(0, 0, heights);

    // ✅ CREATE terrain
    GameObject terrainObj = Terrain.CreateTerrainGameObject(terrainData);
    terrainObj.transform.position = new Vector3(-scale / 2, 0, -scale / 2);

    terrain = terrainObj.GetComponent<Terrain>();

    // ✅ give terrain to altitude mapper (ONLY system used)
    DroneAltitudeMapper mapper = FindObjectOfType<DroneAltitudeMapper>();
    if (mapper != null)
    {
        mapper.terrain = terrain;
    }

    Debug.Log($"🌄 Terrain generated | min:{min} max:{max} range:{range}");

    // ✅ SAFE INITIAL SPAWN (IMPORTANT)
    if (droneTransform != null)
    {
        Vector3 pos = droneTransform.position;

        float ground = terrain.SampleHeight(pos);

        pos.y = ground + 50f; // 🔥 SAFE HEIGHT (bigger than before)

        droneTransform.position = pos;

        Debug.Log("🚁 Drone safely placed above terrain");
    }
}

void GenerateWater()
{
    if (terrain == null) return;

    TerrainData data = terrain.terrainData;
    int res = data.heightmapResolution;

    float minHeight = float.MaxValue;

    // ✅ scan entire terrain
    for (int y = 0; y < res; y++)
    {
        for (int x = 0; x < res; x++)
        {
            float h = data.GetHeight(x, y);
            if (h < minHeight) minHeight = h;
        }
    }

    // ✅ place water slightly above lowest point
    waterHeight = minHeight + 3f;

    GameObject water = GameObject.CreatePrimitive(PrimitiveType.Plane);
    water.transform.localScale = new Vector3(scale / 10f, 1, scale / 10f);
    water.transform.position = new Vector3(0, waterHeight, 0);

    var renderer = water.GetComponent<Renderer>();
    renderer.material.color = new Color(0.2f, 0.4f, 0.8f, 0.6f);

    Debug.Log($"🌊 Water height = {waterHeight} (min terrain = {minHeight})");
}

    // =========================
    // OBJECTS
    // =========================
    void GenerateScene(Result result)
    {
        float veg = result.features.vegetation_density;
        float build = result.features.building_density;

        // ✅ fallback if OSM failed
        if (veg <= 0) veg = Random.Range(10f, 60f);
        if (build <= 0) build = Random.Range(5f, 30f);

        // 🌳 Trees scale with vegetation
        int treeCount = Mathf.Clamp((int)(veg * 25), 200, 1500);
        SpawnTrees(treeCount);

        // 🏙 Buildings scale with density
        if (build > 10)
        {
            int buildingCount = Mathf.Clamp((int)(build * 3), 10, 150);
            SpawnBuildings(buildingCount);
        }

        Debug.Log($"🌳 Trees: {treeCount} | 🏙 Buildings: {(build > 10 ? "YES" : "NO")}");
    }

void SpawnTrees(int count)
{
    if (treePrefab == null || terrain == null) return;

    int spawned = 0;
    int attempts = 0;

    while (spawned < count && attempts < count * 10)
    {
        attempts++;

        Vector3 pos = new Vector3(
            Random.Range(-scale / 2, scale / 2),
            0,
            Random.Range(-scale / 2, scale / 2)
        );

        pos.y = terrain.SampleHeight(pos);

        // ❌ HARD BLOCK: no trees in water
        if (waterHeight > 0 && pos.y <= waterHeight + 2f)
            continue;

        // ❌ avoid steep slopes
        float slope = terrain.terrainData.GetSteepness(
            (pos.x + scale / 2) / scale,
            (pos.z + scale / 2) / scale
        );

        if (slope > 35f) continue;

        Quaternion rot = Quaternion.Euler(0, Random.Range(0, 360), 0);
        float s = Random.Range(0.8f, 1.6f);

        GameObject tree = Instantiate(treePrefab, pos, rot);
        tree.transform.localScale *= s;

        spawned++;
    }

    Debug.Log($"🌳 Spawned {spawned} trees (safe)");
}

    void SpawnBuildings(int count)
{
    if (buildingPrefab == null || terrain == null) return;

    int spawned = 0;
    int attempts = 0;

    while (spawned < count && attempts < count * 10)
    {
        attempts++;

        Vector3 pos = new Vector3(
            Random.Range(-scale / 2, scale / 2),
            0,
            Random.Range(-scale / 2, scale / 2)
        );

        pos.y = terrain.SampleHeight(pos);

        // ❌ DO NOT spawn in water
        if (waterHeight > 0 && pos.y <= waterHeight + 2f)
            continue;

        // ❌ avoid steep slopes (buildings on flat land only)
        float slope = terrain.terrainData.GetSteepness(
            (pos.x + scale / 2) / scale,
            (pos.z + scale / 2) / scale
        );

        if (slope > 15f) continue;

        // ✅ random rotation
        Quaternion rot = Quaternion.Euler(0, Random.Range(0, 360), 0);

        // ✅ RANDOM HEIGHT (IMPORTANT PART)
        GameObject b = Instantiate(buildingPrefab, pos, rot);

        float densityFactor = Random.Range(0.5f, 2f);
        float heightScale = Mathf.Lerp(0.5f, 3f, densityFactor);
        b.transform.localScale = new Vector3(
            b.transform.localScale.x,
            b.transform.localScale.y * heightScale,
            b.transform.localScale.z

        
        );

        spawned++;
        if (Physics.CheckSphere(pos, 5f))
            continue;
    }

    Debug.Log($"🏙 Spawned {spawned} buildings (safe + random height)");
}

    // =========================
    // PATH
    // =========================
    void DrawPath(Result result)
    {
        if (result.waypoints == null || result.waypoints.Length == 0) return;

        LineRenderer line = new GameObject("Path").AddComponent<LineRenderer>();

        line.positionCount = result.waypoints.Length;
        line.widthMultiplier = 8f;
        line.material = new Material(Shader.Find("Sprites/Default"));

        float originLat = result.waypoints[0].lat;
        float originLon = result.waypoints[0].lon;

        for (int i = 0; i < result.waypoints.Length; i++)
        {
            var wp = result.waypoints[i];

            Vector3 pos = gps.ConvertGPSToUnity(wp.lat, wp.lon, wp.alt);

            pos.y = terrain.SampleHeight(pos) + 2f;

            line.SetPosition(i, pos);
        }
    }

    // =========================
    // RIVERS
    // =========================
    void DrawRivers(Result result)
    {
        if (result.rivers == null || terrain == null) return;

        float originLat = result.waypoints[0].lat;
        float originLon = result.waypoints[0].lon;

        foreach (var river in result.rivers)
        {
            LineRenderer line = new GameObject("River").AddComponent<LineRenderer>();

            line.positionCount = river.Length;
            line.widthMultiplier = 8f;
            line.material = new Material(Shader.Find("Sprites/Default"));
            line.startColor = Color.blue;
            line.endColor = Color.blue;

            for (int i = 0; i < river.Length; i++)
            {
                var p = river[i];

                Vector3 pos = gps.ConvertGPSToUnity(p.lat, p.lon, p.alt);

                pos.y = terrain.SampleHeight(pos) + 0.05f;

                line.SetPosition(i, pos);
            }
        }
    }

    // =========================
    // UTILS
    // =========================


    void PositionCamera()
    {
        Camera.main.transform.position = new Vector3(0, scale / 5, -scale / 2);
        Camera.main.transform.rotation = Quaternion.Euler(45, 0, 0);
    }

    void RunPython()
{
    ProcessStartInfo psi = new ProcessStartInfo
    {
        FileName = pythonPath,
        Arguments = $"\"{scriptPath}\"",
        UseShellExecute = false,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        CreateNoWindow = true
    };

    Process p = new Process();
    p.StartInfo = psi;

    // ✅ STREAM STDOUT LIVE
    p.OutputDataReceived += (sender, args) =>
    {
        if (!string.IsNullOrEmpty(args.Data))
        {
            Debug.Log("[PYTHON] " + args.Data);
        }
    };

    // ✅ STREAM STDERR LIVE
    p.ErrorDataReceived += (sender, args) =>
    {
        if (!string.IsNullOrEmpty(args.Data))
        {
            Debug.LogError("🐍 ERROR: " + args.Data);
        }
    };

    p.Start();

    // 🔥 start async read (IMPORTANT)
    p.BeginOutputReadLine();
    p.BeginErrorReadLine();

    // ❌ DO NOT BLOCK HERE
    // p.WaitForExit();  <-- REMOVE THIS
}
    void CarveRiversIntoTerrain(Result result)
{
    if (terrain == null || result.rivers == null) return;

    TerrainData data = terrain.terrainData;
    int res = data.heightmapResolution;

    float[,] heights = data.GetHeights(0, 0, res, res);

    float originLat = result.waypoints[0].lat;
    float originLon = result.waypoints[0].lon;

    float riverWidth = 6f;   // 🔥 adjust (bigger = wider river)
    float depth = 0.02f;     // 🔥 adjust (bigger = deeper)

    foreach (var river in result.rivers)
    {
        foreach (var point in river)
        {
Vector3 pos = gps.ConvertGPSToUnity(point.lat, point.lon, 0);
            int x = (int)((pos.x + scale / 2) / scale * res);
            int y = (int)((pos.z + scale / 2) / scale * res);

            for (int i = -10; i <= 10; i++)
            {
                for (int j = -10; j <= 10; j++)
                {
                    int nx = x + i;
                    int ny = y + j;

                    if (nx < 0 || ny < 0 || nx >= res || ny >= res) continue;

                    float dist = Mathf.Sqrt(i * i + j * j);

                    if (dist < riverWidth)
                    {
                        float falloff = 1f - (dist / riverWidth);

                        heights[ny, nx] -= depth * falloff;
                    }
                }
            }
        }
    }

    data.SetHeights(0, 0, heights);

    Debug.Log("🌊 Rivers carved into terrain");
}

Transform droneTransform;

void SetupDroneReference()
{
    GameObject droneObj = GameObject.FindWithTag("Drone");

    if (droneObj != null)
    {
        droneTransform = droneObj.transform;
        Debug.Log("✅ Drone found");
    }
    else
    {
        Debug.LogError("❌ Drone not found (set tag = Drone)");
    }
}
Vector3 NEDToUnity(float north, float east, float down)
{
    return new Vector3(
        east,        // X
        -down,       // Y (invert)
        north        // Z
    );
}
}