namespace Game.World
{
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class NpcController : MonoBehaviour
{
    [Header("Configuration")]
    public NpcProfile profile;
    public Transform playerTransform;
    public Transform visualRoot;
    public NpcInteractionBase interaction;

    [Header("Runtime")]
    public NavMeshAgent agent;

    private bool isChasing;
    private bool isInteracting;
    private bool coolingDown;
    private bool isWaiting;
    private float cooldownTimer;
    private float waitTimer;

    void Start()
    {
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (playerTransform == null)
        {
            GameObject player = GameObject.Find("Player");
            if (player != null) playerTransform = player.transform;
        }
        if (visualRoot == null) visualRoot = FindVisualRoot();
        if (interaction == null) interaction = GetComponent<NpcInteractionBase>();

        if (agent == null)
        {
            Debug.LogError("[NPC] NavMeshAgent is required.");
            enabled = false;
            return;
        }
        if (profile == null)
        {
            Debug.LogError($"[NPC] {name} has no NpcProfile assigned.");
            enabled = false;
            return;
        }
        if (interaction == null)
        {
            Debug.LogError($"[NPC] {name} has no NpcInteractionBase component.");
            enabled = false;
            return;
        }

        agent.speed = profile.moveSpeed;
        agent.stoppingDistance = Mathf.Max(0.25f, profile.interactRadius * 0.35f);
        ApplyVisualOffset();

        if (profile.immobile)
        {
            agent.isStopped = true;
        }
        else
        {
            SetNewPatrolDestination();
        }
    }

    void Update()
    {
        if (agent == null || playerTransform == null) return;

        float distance = Vector3.Distance(transform.position, playerTransform.position);

        if (coolingDown)
        {
            cooldownTimer -= Time.deltaTime;
            UpdateVisualFacing(distance);
            if (cooldownTimer <= 0f)
            {
                coolingDown = false;
                if (!profile.immobile) SetNewPatrolDestination();
            }
            return;
        }

        if (isInteracting)
        {
            FacePlayer();
            return;
        }

        if (distance <= profile.interactRadius)
        {
            BeginInteraction();
            return;
        }

        if (profile.immobile)
        {
            UpdateVisualFacing(distance);
            return;
        }

        if (distance <= profile.chaseRadius)
        {
            if (!isChasing)
            {
                isChasing = true;
                isWaiting = false;
            }
            agent.isStopped = false;
            agent.SetDestination(playerTransform.position);
        }
        else
        {
            if (isChasing)
            {
                isChasing = false;
                SetNewPatrolDestination();
            }
            PatrolUpdate();
        }

        UpdateVisualFacing(distance);
    }

    public void EndInteraction()
    {
        if (this == null) return;

        isInteracting = false;
        coolingDown = true;
        cooldownTimer = profile != null ? profile.interactionCooldown : 5f;

        if (agent != null)
        {
            agent.isStopped = profile != null && profile.immobile;
            if (profile != null && !profile.immobile)
                SetNewPatrolDestination();
        }
    }

    private void BeginInteraction()
    {
        isInteracting = true;
        isChasing = false;
        agent.isStopped = true;
        interaction.BeginInteraction(this);
    }

    private void PatrolUpdate()
    {
        if (agent == null || agent.pathPending) return;
        if (agent.remainingDistance > agent.stoppingDistance) return;

        if (!isWaiting)
        {
            isWaiting = true;
            waitTimer = Random.Range(profile.minWaitTime, profile.maxWaitTime);
        }

        waitTimer -= Time.deltaTime;
        if (waitTimer <= 0f)
        {
            SetNewPatrolDestination();
            isWaiting = false;
        }
    }

    private void SetNewPatrolDestination()
    {
        if (agent == null || profile == null) return;

        Vector3 destination = GetRandomPointOnNavMesh(transform.position, profile.patrolRadius);
        if (destination != Vector3.zero)
        {
            agent.isStopped = false;
            agent.SetDestination(destination);
        }
    }

    private void UpdateVisualFacing(float distanceToPlayer)
    {
        if (visualRoot == null) return;

        if (!profile.immobile &&
            agent.velocity.sqrMagnitude > 0.04f &&
            !agent.isStopped)
        {
            ApplyVisualOffset();
        }
        else if (distanceToPlayer <= Mathf.Max(profile.interactRadius * 1.8f, profile.chaseRadius))
        {
            FacePlayer();
        }
        else
        {
            ApplyVisualOffset();
        }
    }

    private void FacePlayer()
    {
        if (visualRoot == null || playerTransform == null) return;

        Vector3 worldDirection = playerTransform.position - transform.position;
        worldDirection.y = 0f;
        if (worldDirection.sqrMagnitude < 0.001f) return;

        Vector3 localDirection = transform.InverseTransformDirection(worldDirection.normalized);
        Quaternion desired = Quaternion.LookRotation(localDirection, Vector3.up) *
            Quaternion.Euler(0f, profile.visualYawOffset, 0f);
        visualRoot.localRotation = Quaternion.Slerp(
            visualRoot.localRotation,
            desired,
            10f * Time.deltaTime);
    }

    private void ApplyVisualOffset()
    {
        if (visualRoot == null || profile == null) return;
        visualRoot.localRotation = Quaternion.Euler(0f, profile.visualYawOffset, 0f);
    }

    private Transform FindVisualRoot()
    {
        Transform direct = transform.Find($"Visual_{name}");
        if (direct != null) return direct;

        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            if (child != transform && child.name.StartsWith("Visual_"))
                return child;
        }
        return null;
    }

    private Vector3 GetRandomPointOnNavMesh(Vector3 center, float radius)
    {
        for (int i = 0; i < 12; i++)
        {
            Vector3 randomDirection = Random.insideUnitSphere * radius;
            randomDirection += center;
            if (NavMesh.SamplePosition(randomDirection, out NavMeshHit hit, radius, NavMesh.AllAreas))
                return hit.position;
        }
        return Vector3.zero;
    }
}
}
