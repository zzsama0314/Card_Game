using UnityEngine;
using UnityEngine.AI;

public class NPCPatrol : MonoBehaviour
{
    [Header("巡逻设置")]
    public float patrolRadius = 10f;      // 巡逻范围半径
    public float minWaitTime = 1f;        // 到达后最小等待时间
    public float maxWaitTime = 3f;        // 到达后最大等待时间

    private NavMeshAgent agent;
    private float waitTimer;
    private bool isWaiting;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        if (agent == null)
        {
            Debug.LogError("NPC 缺少 NavMeshAgent 组件！");
            return;
        }
        SetNewDestination();
    }

    void Update()
    {
        // 如果到达目标点，等待一段时间后换新目标
        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
        {
            if (!isWaiting)
            {
                isWaiting = true;
                waitTimer = Random.Range(minWaitTime, maxWaitTime);
            }

            waitTimer -= Time.deltaTime;

            if (waitTimer <= 0f)
            {
                SetNewDestination();
                isWaiting = false;
            }
        }
    }

    void SetNewDestination()
    {
        Vector3 randomPoint = GetRandomPointOnNavMesh(transform.position, patrolRadius);
        if (randomPoint != Vector3.zero)
        {
            agent.SetDestination(randomPoint);
        }
    }

    Vector3 GetRandomPointOnNavMesh(Vector3 center, float radius)
    {
        for (int i = 0; i < 10; i++) // 尝试10次
        {
            Vector3 randomDirection = Random.insideUnitSphere * radius;
            randomDirection += center;

            NavMeshHit hit;
            if (NavMesh.SamplePosition(randomDirection, out hit, radius, NavMesh.AllAreas))
            {
                return hit.position;
            }
        }
        return Vector3.zero; // 没找到合法位置
    }
}