using UnityEngine;
using System.Net;
using System.Net.Sockets;

using Esri.ArcGISMapsSDK.Components;
using Esri.ArcGISMapsSDK.Utils.GeoCoord;
using Esri.GameEngine.Geometry;      // ✅ CORRECT
public class MAVLinkReceiver : MonoBehaviour
{
    private UdpClient client;
    private IPEndPoint endPoint;

    MAVLink.MavlinkParse parser = new MAVLink.MavlinkParse();

    public ArcGISLocationComponent locationComponent;

    public float roll;
    public float pitch;
    public float yaw;

void Start()
{
    client = new UdpClient(14551);
    endPoint = new IPEndPoint(IPAddress.Any, 14551);

    parser = new MAVLink.MavlinkParse(); // 🔥 ensure initialized

    if (locationComponent == null)
    {
        locationComponent = GetComponent<ArcGISLocationComponent>();
    }

    if (locationComponent == null)
    {
        Debug.LogError("❌ ArcGISLocationComponent NOT found on this GameObject!");
    }
}

void Update()
{
    if (client == null) return;

    while (client.Available > 0)
    {
        byte[] data = client.Receive(ref endPoint);

        if (data == null || data.Length == 0) return;

        System.IO.MemoryStream stream = new System.IO.MemoryStream(data);

        try
        {
            MAVLink.MAVLinkMessage msg;

            while ((msg = parser.ReadPacket(stream)) != null)
            {
                HandleMessage(msg);
            }
        }
        catch
        {
            // ignore malformed packets
        }
    }
}

    void HandleMessage(MAVLink.MAVLinkMessage msg)
    {
        // ✅ GPS POSITION (GLOBAL)
        if (msg.msgid == (uint)MAVLink.MAVLINK_MSG_ID.GLOBAL_POSITION_INT)
        {
            var gps = (MAVLink.mavlink_global_position_int_t)msg.data;

            double lat = gps.lat / 1e7;
            double lon = gps.lon / 1e7;
            double alt = gps.alt / 1000.0; // mm → meters

            // 🔥 APPLY TO ARCGIS (THIS IS THE MAGIC)
            locationComponent.Position = new ArcGISPoint(
                lon,
                lat,
                alt,
                ArcGISSpatialReference.WGS84()
            );

            Debug.Log($"GPS: {lat}, {lon}, {alt}");
        }

        // ✅ ROTATION
        if (msg.msgid == (uint)MAVLink.MAVLINK_MSG_ID.ATTITUDE)
        {
            var att = (MAVLink.mavlink_attitude_t)msg.data;

            roll = att.roll;
            pitch = att.pitch;
            yaw = att.yaw;

            transform.rotation = Quaternion.Euler(
                pitch * Mathf.Rad2Deg,
                -yaw * Mathf.Rad2Deg,
                roll * Mathf.Rad2Deg
            );
        }
    }

    void OnDisable()
    {
        if (client != null)
        {
            client.Close();
            client = null;
        }
    }
}