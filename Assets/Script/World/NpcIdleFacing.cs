namespace Game.World
{
using UnityEngine;

public class NpcIdleFacing : MonoBehaviour
{
    public Transform playerTransform;
    public Transform visualRoot;
    public float faceRadius = 7f;
    public float visualYawOffset;
    public float turnSpeed = 8f;

    void Start()
    {
        if (playerTransform == null)
        {
            GameObject player = GameObject.Find("Player");
            if (player != null) playerTransform = player.transform;
        }
        if (visualRoot == null)
        {
            foreach (Transform child in GetComponentsInChildren<Transform>(true))
            {
                if (child != transform && child.name.StartsWith("Visual_"))
                {
                    visualRoot = child;
                    break;
                }
            }
        }
    }

    void LateUpdate()
    {
        if (playerTransform == null || visualRoot == null) return;

        Vector3 direction = playerTransform.position - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude > faceRadius * faceRadius ||
            direction.sqrMagnitude < 0.001f)
        {
            visualRoot.localRotation = Quaternion.Euler(0f, visualYawOffset, 0f);
            return;
        }

        Vector3 localDirection = transform.InverseTransformDirection(direction.normalized);
        Quaternion desired = Quaternion.LookRotation(localDirection, Vector3.up) *
            Quaternion.Euler(0f, visualYawOffset, 0f);
        visualRoot.localRotation = Quaternion.Slerp(
            visualRoot.localRotation,
            desired,
            turnSpeed * Time.deltaTime);
    }
}
}
