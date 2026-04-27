using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform drone;
    public Vector3 offset = new Vector3(0, 2, -5);
    public float smoothSpeed = 5f;

    void LateUpdate()
    {
        Vector3 desiredPosition = drone.position + drone.TransformDirection(offset);
        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
        transform.LookAt(drone);
    }
}