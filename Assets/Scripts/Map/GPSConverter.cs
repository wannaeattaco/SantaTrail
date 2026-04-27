using UnityEngine;

public class GPSConverter : MonoBehaviour
{
    const double R = 6378137.0;

    public Vector3 ConvertGPSToUnity(double lat, double lon, double alt)
    {
        double deg2rad = Mathf.Deg2Rad;

        double dLat = (lat - GameManager.homeLat) * deg2rad;
        double dLon = (lon - GameManager.homeLon) * deg2rad;

        double x = dLon * R * System.Math.Cos(GameManager.homeLat * deg2rad);
        double z = dLat * R;
        double y = alt - GameManager.homeAlt;

        return new Vector3((float)x, (float)y, (float)z);
    }

    // ✅ ADD IT HERE
    public Vector2 UnityToGPS(Vector3 pos)
    {
        double deg2rad = Mathf.Deg2Rad;

        double dLat = pos.z / R;
        double dLon = pos.x / (R * System.Math.Cos(GameManager.homeLat * deg2rad));

        double lat = GameManager.homeLat + dLat / deg2rad;
        double lon = GameManager.homeLon + dLon / deg2rad;

        return new Vector2((float)lat, (float)lon);
    }
}