namespace Game.World
{
using UnityEngine;

[CreateAssetMenu(menuName = "2047/NPC Profile", fileName = "NpcProfile")]
public class NpcProfile : ScriptableObject
{
    [Header("Identity")]
    public string npcId;
    public string displayName;
    public bool immobile;

    [Header("Movement")]
    public float moveSpeed = 3f;
    public float patrolRadius = 10f;
    public float chaseRadius = 8f;
    public float interactRadius = 3f;
    public float interactionCooldown = 5f;
    public float minWaitTime = 1f;
    public float maxWaitTime = 3f;

    [Header("Visual")]
    [Tooltip("Adjust when a character model's built-in forward axis differs from the scene root.")]
    public float visualYawOffset;

    void OnValidate()
    {
        moveSpeed = Mathf.Max(0f, moveSpeed);
        patrolRadius = Mathf.Max(0.5f, patrolRadius);
        chaseRadius = Mathf.Max(interactRadius, chaseRadius);
        interactRadius = Mathf.Max(0.5f, interactRadius);
        interactionCooldown = Mathf.Max(0f, interactionCooldown);
        minWaitTime = Mathf.Max(0f, minWaitTime);
        maxWaitTime = Mathf.Max(minWaitTime, maxWaitTime);
    }
}
}
