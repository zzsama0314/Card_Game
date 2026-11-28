namespace Game.World
{
using Game.Core;
using Game.Progress;
using System.Collections;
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

        if (playerInRange &&
            Input.GetKeyDown(KeyCode.E) &&
            (StoryDirector.Instance == null || !StoryDirector.Instance.IsPlaying))
        {
            if (CollectionManager.Instance != null && CollectionManager.Instance.hasUnclaimedReward)
            {
                TryPlayRewardIntro();
            }
            else if (CollectionManager.Instance != null &&
                CollectionManager.Instance.HasStoryFlag(StoryFlags.RewardClaimed) &&
                !CollectionManager.Instance.HasStoryFlag(StoryFlags.RewardEpilogueSeen))
            {
                PlayRewardEpilogue();
            }
            else
            {
                Debug.Log("当前没有可领取的奖励");
            }
        }
    }

    void TryPlayRewardIntro()
    {
        StoryDirector director = StoryDirector.Instance;
        CollectionManager collection = CollectionManager.Instance;
        if (director != null &&
            collection != null &&
            !collection.HasStoryFlag(StoryFlags.RewardIntroSeen))
        {
            director.Play(
                StoryContent.Get(StoryContent.RewardIntroId),
                null,
                () =>
                {
                    collection.SetStoryFlag(StoryFlags.RewardIntroSeen);
                    ShowPanel();
                });
            return;
        }

        ShowPanel();
    }

    void PlayRewardEpilogue()
    {
        StoryDirector director = StoryDirector.Instance;
        CollectionManager collection = CollectionManager.Instance;
        if (director == null || collection == null) return;

        director.Play(
            StoryContent.Get(StoryContent.RewardClaimedId),
            null,
            () =>
            {
                collection.SetStoryFlag(StoryFlags.RewardEpilogueSeen);
                collection.SetStoryFlag(StoryFlags.ChapterComplete);
            });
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

        // 奖励选择由 CollectionManager 统一负责，NPC 只负责展示。
        currentReward = CollectionManager.Instance != null
            ? CollectionManager.Instance.RollRewardPreview()
            : null;
        if (currentReward == null)
        {
            if (rewardText != null) rewardText.text = "当前没有可领取的奖励";
            return;
        }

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

        // 领取由 CollectionManager 统一处理，确保预览与领取是同一张卡。
        CardData claimed = CollectionManager.Instance.ClaimPendingReward();
        if (claimed == null) return;

        currentReward = claimed;
        CollectionManager.Instance.SetStoryFlag(StoryFlags.RewardClaimed);
        if (rewardText != null) rewardText.text = $"获得了：{claimed.cardName}！";
        if (claimButton != null) claimButton.interactable = false;
        StartCoroutine(RewardEpilogueRoutine());
    }

    IEnumerator RewardEpilogueRoutine()
    {
        yield return new WaitForSecondsRealtime(0.3f);
        ClosePanel();
        PlayRewardEpilogue();
    }

    void ClosePanel()
    {
        if (interactionPanel != null) interactionPanel.SetActive(false);
        if (currentDisplayCard != null) Destroy(currentDisplayCard);
        currentReward = null;
    }
}
}
