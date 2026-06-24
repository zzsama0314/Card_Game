using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class BackpackUI : MonoBehaviour
{
    [Header("UI 引用")]
    public GameObject backpackPanel;
    public Transform collectionContent;
    public Transform deckContent;
    public GameObject cardSlotPrefab;
    public Text deckCountText;
    public Button closeButton;

    private CollectionManager collectionManager;

    void Start()
    {
        collectionManager = CollectionManager.Instance;
        if (closeButton) closeButton.onClick.AddListener(ClosePanel);
        if (backpackPanel) backpackPanel.SetActive(false);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.B))
        {
            TogglePanel();
        }
    }

    public void TogglePanel()
    {
        if (backpackPanel.activeSelf)
            ClosePanel();
        else
            OpenPanel();
    }

    void OpenPanel()
    {
        backpackPanel.SetActive(true);
        RefreshUI();
        Time.timeScale = 0f;
        var eventSystem = UnityEngine.EventSystems.EventSystem.current;
        if (eventSystem != null) eventSystem.sendNavigationEvents = false;
    }

    void ClosePanel()
    {
        backpackPanel.SetActive(false);
        Time.timeScale = 1f;
        var eventSystem = UnityEngine.EventSystems.EventSystem.current;
        if (eventSystem != null) eventSystem.sendNavigationEvents = true;
    }

    public void RefreshUI()
    {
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
                CardData toRemove = sortedDeck[capturedIndex];
                var realCard = collectionManager.currentDeck.FirstOrDefault(c =>
                    c.cardName == toRemove.cardName &&
                    c.cost == toRemove.cost &&
                    c.power == toRemove.power);
                if (realCard != null)
                {
                    collectionManager.RemoveFromDeck(realCard);
                    RefreshUI();
                }
            });
        }

        if (deckCountText)
            deckCountText.text = $"卡组：{collectionManager.currentDeck.Count}/{collectionManager.maxDeckSize}";
    }
}