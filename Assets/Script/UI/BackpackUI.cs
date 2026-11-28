namespace Game.UI
{
using Game.Core;
using Game.Progress;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BackpackUI : MonoBehaviour
{
    [Header("UI 引用")]
    public GameObject backpackPanel;
    public Transform collectionContent;
    public Transform deckContent;
    public GameObject cardSlotPrefab;
    public TMP_Text backpackHeaderText;
    public Button closeButton;

    private CollectionManager collectionManager;
    private bool isPanelOpen;
    private float cachedTimeScale = 1f;

    void Start()
    {
        collectionManager = CollectionManager.Instance;
        if (collectionManager == null)
        {
            Debug.LogWarning("[BackpackUI] CollectionManager was missing. Creating a runtime fallback.");
            GameObject gameManager = new GameObject("GameManager_BackpackFallback");
            collectionManager = gameManager.AddComponent<CollectionManager>();
        }

        if (closeButton) closeButton.onClick.AddListener(ClosePanel);
        if (backpackPanel)
            backpackPanel.SetActive(false);
        else
            Debug.LogError("[BackpackUI] Backpack Panel is not assigned.");
    }

    void OnDestroy()
    {
        if (isPanelOpen)
            SetPaused(false);
    }

    void Update()
    {
        if (StoryDirector.Instance != null && StoryDirector.Instance.IsPlaying)
            return;

        if (Input.GetKeyDown(KeyCode.B))
        {
            TogglePanel();
        }
    }

    public void TogglePanel()
    {
        if (backpackPanel == null)
        {
            Debug.LogError("[BackpackUI] Cannot toggle the backpack because Backpack Panel is not assigned.");
            return;
        }

        if (backpackPanel.activeSelf)
            ClosePanel();
        else
            OpenPanel();
    }

    void OpenPanel()
    {
        if (backpackPanel == null) return;

        backpackPanel.SetActive(true);
        RefreshUI();
        SetPaused(true);
    }

    void ClosePanel()
    {
        if (backpackPanel != null)
            backpackPanel.SetActive(false);

        SetPaused(false);
    }

    void SetPaused(bool paused)
    {
        if (paused)
        {
            cachedTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            isPanelOpen = true;
        }
        else
        {
            Time.timeScale = cachedTimeScale;
            isPanelOpen = false;
        }

        var eventSystem = UnityEngine.EventSystems.EventSystem.current;
        if (eventSystem != null)
            eventSystem.sendNavigationEvents = !paused;
    }

    public void RefreshUI()
    {
        if (collectionManager == null || collectionContent == null ||
            deckContent == null || cardSlotPrefab == null)
        {
            Debug.LogError("[BackpackUI] Cannot refresh the backpack because one or more references are missing.");
            return;
        }

        foreach (Transform child in collectionContent) Destroy(child.gameObject);
        foreach (Transform child in deckContent) Destroy(child.gameObject);

        // ===== 收藏区 =====
        var sortedCollection = collectionManager.collection.OrderBy(c => c.cardName).ToList();

        for (int i = 0; i < sortedCollection.Count; i++)
        {
            CardData card = sortedCollection[i];
            GameObject slot = Instantiate(cardSlotPrefab, collectionContent);

            // 获取所有 Text 组件（按子物体顺序）
            Text[] texts = slot.GetComponentsInChildren<Text>();

            if (texts.Length >= 1) texts[0].text = card.cardName;
            if (texts.Length >= 2) texts[1].text = card.cost.ToString();
            if (texts.Length >= 3)
                texts[2].text = card.cardType == CardType.Creature ? $"{card.power}/{card.health}" : "法术";

            Button btn = slot.GetComponent<Button>();
            if (btn == null) btn = slot.gameObject.AddComponent<Button>();
            btn.onClick.RemoveAllListeners();
            int capturedIndex = i;
            btn.onClick.AddListener(() => {
                CardData toAdd = sortedCollection[capturedIndex];
                if (collectionManager.AddToDeck(toAdd)) RefreshUI();
            });
        }

        // ===== 卡组区 =====
        var sortedDeck = collectionManager.currentDeck.OrderBy(c => c.cardName).ToList();

        for (int i = 0; i < sortedDeck.Count; i++)
        {
            CardData card = sortedDeck[i];
            GameObject slot = Instantiate(cardSlotPrefab, deckContent);

            Text[] texts = slot.GetComponentsInChildren<Text>();

            if (texts.Length >= 1) texts[0].text = card.cardName;
            if (texts.Length >= 2) texts[1].text = card.cost.ToString();
            if (texts.Length >= 3)
                texts[2].text = card.cardType == CardType.Creature ? $"{card.power}/{card.health}" : "法术";

            Button btn = slot.GetComponent<Button>();
            if (btn == null) btn = slot.gameObject.AddComponent<Button>();
            btn.onClick.RemoveAllListeners();
            int capturedIndex = i;
            btn.onClick.AddListener(() => {
                collectionManager.RemoveFromDeck(sortedDeck[capturedIndex]);
                RefreshUI();
            });
        }

        if (backpackHeaderText)
            backpackHeaderText.text = $"My Backpack  {collectionManager.currentDeck.Count}/{collectionManager.maxDeckSize}";
    }
}
}
