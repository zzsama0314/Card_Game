namespace Game.World
{
using UnityEngine;

public class WorldBillboard : MonoBehaviour
{
    public bool lockY = true;

    void LateUpdate()
    {
        Camera camera = Camera.main;
        if (camera == null) return;

        Vector3 direction = transform.position - camera.transform.position;
        if (lockY) direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f) return;

        transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
    }
}
}
