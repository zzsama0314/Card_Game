using UnityEngine;
using UnityEngine.UI;

public class RewardNPC : MonoBehaviour
{
    public Transform playerTransform;
    public float interactRadius = 3f;
    public GameObject interactionPanel;
    public Text rewardText;
    public Button claimButton;
    public Button closeButton;
    public GameObject cardSlotPrefab;      // 用于展示卡牌的预制体
    public Transform cardDisplayArea;      // 展示卡牌的位置

    private bool playerInRange = false;
    private CardData currentReward;
    private GameObject currentDisplayCard; // 当前展示的卡牌实例

    void Start()
    {
        if (interactionPanel != null) interactionPanel.SetActive(false);
        if (claimButton != null) claimButton.onClick.AddListener(ClaimReward);
        if (closeButton != null) closeButton.onClick.AddListener(ClosePanel);
    }

    void Update()
    {
        if (playerTransform == null) return;
        float dist = Vector3.Distance(transform.position, playerTransform.position);
        playerInRange = dist <= interactRadius;

        if (playerInRange && Input.GetKeyDown(KeyCode.E))
        {
            if (CollectionManager.Instance != null && CollectionManager.Instance.hasUnclaimedReward)
            {
                ShowPanel();
            }
            else
            {
                Debug.Log("当前没有可领取的奖励");
            }
        }
    }

    void ShowPanel()
    {
        if (interactionPanel == null) return;
        interactionPanel.SetActive(true);
        if (claimButton != null) claimButton.interactable = true;

        // 每次打开面板时，随机生成一张新卡牌并预览
        GenerateRewardPreview();
    }

    void GenerateRewardPreview()
    {
        // 清除旧的预览
        if (currentDisplayCard != null) Destroy(currentDisplayCard);

        // 从全部卡牌中随机一张作为预览
        var allCards = TestCardFactory.CreateAllCards();
        currentReward = allCards[Random.Range(0, allCards.Count)];

        // 显示预览卡牌
        if (cardSlotPrefab != null && cardDisplayArea != null)
        {
            currentDisplayCard = Instantiate(cardSlotPrefab, cardDisplayArea);
            Text[] texts = currentDisplayCard.GetComponentsInChildren<Text>();
            if (texts.Length >= 3)
            {
                texts[0].text = currentReward.cardName;
                texts[1].text = currentReward.cost.ToString();
                texts[2].text = currentReward.cardType == CardType.Creature
                    ? $"{currentReward.power}/{currentReward.health}"
                    : "法术";
            }
        }

        if (rewardText != null) rewardText.text = $"预览：{currentReward.cardName}";
    }

    void ClaimReward()
    {
        if (CollectionManager.Instance == null) return;

        // 领取当前预览的卡牌（直接添加到收藏）
        if (currentReward != null)
        {
            CollectionManager.Instance.collection.Add(CloneCard(currentReward));
            CollectionManager.Instance.hasUnclaimedReward = false; // 奖励已领取
            if (rewardText != null) rewardText.text = $"获得了：{currentReward.cardName}！";
            if (claimButton != null) claimButton.interactable = false;
        }
    }

    void ClosePanel()
    {
        if (interactionPanel != null) interactionPanel.SetActive(false);
        if (currentDisplayCard != null) Destroy(currentDisplayCard);
        currentReward = null;
    }

    // 卡牌深拷贝（与 CollectionManager 中相同）
    CardData CloneCard(CardData original)
    {
        return new CardData
        {
            cardName = original.cardName,
            cost = original.cost,
            power = original.power,
            health = original.health,
            cardType = original.cardType,
            description = original.description,
            keywords = original.keywords != null ? new System.Collections.Generic.List<string>(original.keywords) : null
        };
    }
}