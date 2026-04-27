using UnityEngine;

public class DroneController : MonoBehaviour
{
    public MAVLinkReceiver receiver;

    public float smoothSpeed = 5f;

    void Update()
    {
        if (receiver == null) return;

        Quaternion targetRotation =
            Quaternion.Euler(
                receiver.pitch * Mathf.Rad2Deg,
                receiver.yaw * Mathf.Rad2Deg,
                receiver.roll * Mathf.Rad2Deg
            );

        transform.rotation = Quaternion.Lerp(
            transform.rotation,
            targetRotation,
            Time.deltaTime * smoothSpeed
        );

        // Vector3 targetPos = new Vector3(
        //     receiver.posY,
        //     -receiver.posZ,
        //     receiver.posX
        // );

    }
}