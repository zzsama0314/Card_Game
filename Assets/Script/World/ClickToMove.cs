namespace Game.World
{
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;

public class ClickToMove : MonoBehaviour
{
    public float speed = 5f;
    public float navMeshSampleRadius = 1.5f;

    private NavMeshAgent agent;
    private Camera mainCamera;
    private int groundMask;
    private NavMeshPath path;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        if (agent == null)
        {
            Debug.LogError("Player 缺少 NavMeshAgent 组件！");
            enabled = false;
            return;
        }

        agent.speed = speed;
        agent.updateRotation = false;
        path = new NavMeshPath();
        groundMask = LayerMask.GetMask("Ground");
        if (groundMask == 0)
        {
            Debug.LogError("[ClickToMove] Ground layer is missing.");
            enabled = false;
            return;
        }

        mainCamera = Camera.main;
        if (mainCamera == null)
        {
            Debug.LogError("ClickToMove 无法找到主相机！");
            enabled = false;
            return;
        }

        if (!agent.isOnNavMesh &&
            NavMesh.SamplePosition(transform.position, out NavMeshHit navHit,
                navMeshSampleRadius, NavMesh.AllAreas))
        {
            agent.Warp(navHit.position);
        }
    }

    void Update()
    {
        if (agent == null || mainCamera == null) return;

        if (Input.GetMouseButtonDown(0) &&
            (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
        {
            TryMoveToScreenPosition(Input.mousePosition);
        }

        if (agent.velocity.sqrMagnitude > 0.1f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(agent.velocity.normalized);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 10f * Time.deltaTime);
        }
    }

    public bool TryMoveToScreenPosition(Vector2 screenPosition)
    {
        if (agent == null || mainCamera == null) return false;

        Ray ray = mainCamera.ScreenPointToRay(screenPosition);
        if (!Physics.Raycast(ray, out RaycastHit hit, mainCamera.farClipPlane,
                groundMask, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        return TryMoveToWorldPoint(hit.point);
    }

    public bool TryMoveToWorldPoint(Vector3 worldPoint)
    {
        if (agent == null) return false;

        if (!NavMesh.SamplePosition(worldPoint, out NavMeshHit navHit,
                navMeshSampleRadius, NavMesh.AllAreas))
            return false;

        if (!NavMesh.SamplePosition(agent.transform.position, out NavMeshHit sourceHit,
                navMeshSampleRadius, NavMesh.AllAreas))
            return false;

        if (!agent.isOnNavMesh && !agent.Warp(sourceHit.position))
            return false;

        if (!NavMesh.CalculatePath(sourceHit.position, navHit.position,
                NavMesh.AllAreas, path) ||
            path.corners.Length == 0)
            return false;

        Vector3 destination = navHit.position;
        if (path.status != NavMeshPathStatus.PathComplete)
        {
            destination = path.corners[path.corners.Length - 1];
            if (Vector3.Distance(sourceHit.position, destination) < 0.25f)
                return false;
        }

        agent.isStopped = false;
        return agent.SetDestination(destination);
    }
}
}
