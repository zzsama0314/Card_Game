using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public class SimpleNPCInteraction : MonoBehaviour
{
    [Header("玩家设置")]
    public Transform playerTransform;
    public float chaseRadius = 8f;        // 开始追逐的距离
    public float interactRadius = 3f;     // 弹出对话的距离
    public float coolDownTime = 5f;       // 取消对战后冷却时间

    [Header("巡逻设置")]
    public float patrolRadius = 10f;
    public float minWaitTime = 1f;
    public float maxWaitTime = 3f;

    [Header("对战设置")]
    public string battleSceneName = "BattleScene";

    [Header("UI 引用")]
    public GameObject interactionPanel;
    public UnityEngine.UI.Button yesButton;
    public UnityEngine.UI.Button noButton;

    private NavMeshAgent agent;
    private bool isChasing = false;
    private bool isInteracting = false;
    private bool coolingDown = false;
    private float coolDownTimer = 0f;
    private float waitTimer = 0f;
    private bool isWaiting = false;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        if (agent == null)
        {
            Debug.LogError("NPC 缺少 NavMeshAgent 组件！");
            return;
        }

        // 初始隐藏面板
        if (interactionPanel != null) interactionPanel.SetActive(false);

        // 绑定按钮事件
        if (yesButton != null) yesButton.onClick.AddListener(OnYesClicked);
        if (noButton != null) noButton.onClick.AddListener(OnNoClicked);

        SetNewPatrolDestination();
    }

    void Update()
    {
        if (playerTransform == null || agent == null) return;

        float distance = Vector3.Distance(transform.position, playerTransform.position);

        // 冷却中不进行交互
        if (coolingDown)
        {
            coolDownTimer -= Time.deltaTime;
            if (coolDownTimer <= 0f)
            {
                coolingDown = false;
                SetNewPatrolDestination();
            }
            return;
        }

        // 正在交互中，停止移动
        if (isInteracting) return;

        // 检测追逐触发
        if (distance <= chaseRadius && !coolingDown)
        {
            if (!isChasing)
            {
                isChasing = true;
                isWaiting = false;
            }
            agent.SetDestination(playerTransform.position);

            // 进入交互距离则弹出面板
            if (distance <= interactRadius)
            {
                agent.isStopped = true;
                isInteracting = true;
                isChasing = false;
                if (interactionPanel != null) interactionPanel.SetActive(true);
            }
        }
        else
        {
            // 玩家离开追逐范围，恢复巡逻
            if (isChasing)
            {
                isChasing = false;
                SetNewPatrolDestination();
            }
            PatrolUpdate();
        }
    }

    // ===== 巡逻逻辑 =====
    void PatrolUpdate()
    {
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
                SetNewPatrolDestination();
                isWaiting = false;
            }
        }
    }

    void SetNewPatrolDestination()
    {
        if (agent == null) return;
        Vector3 randomPoint = GetRandomPointOnNavMesh(transform.position, patrolRadius);
        if (randomPoint != Vector3.zero)
        {
            agent.isStopped = false;
            agent.SetDestination(randomPoint);
        }
    }

    Vector3 GetRandomPointOnNavMesh(Vector3 center, float radius)
    {
        for (int i = 0; i < 10; i++)
        {
            Vector3 randomDirection = Random.insideUnitSphere * radius;
            randomDirection += center;
            NavMeshHit hit;
            if (NavMesh.SamplePosition(randomDirection, out hit, radius, NavMesh.AllAreas))
                return hit.position;
        }
        return Vector3.zero;
    }

    // ===== UI 回调 =====
    void OnYesClicked()
    {
        SceneManager.LoadScene(battleSceneName);
    }

    void OnNoClicked()
    {
        // 关闭面板
        if (interactionPanel != null) interactionPanel.SetActive(false);

        // 退出交互，开始冷却
        isInteracting = false;
        coolingDown = true;
        coolDownTimer = coolDownTime;
        agent.isStopped = false;
        // 冷却期间 NPC 原地不动，冷却结束后自动巡逻
    }
}