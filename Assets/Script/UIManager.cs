using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.SceneManagement;

public class UIManager : MonoBehaviour
{
    [Header("Battle Manager")]
    public BattleManager battleManager;

    [Header("Top Bar - Player")]
    public Text playerNameText;
    public Text playerEnergyText;
    public Text playerDeckText;

    [Header("Top Bar - Enemy")]
    public Text enemyNameText;
    public Text enemyEnergyText;
    public Text enemyDeckText;

    [Header("Hand Area")]
    public Transform handContent;
    public GameObject cardPrefab;

    [Header("Lane Zones")]
    public Transform[] lanePlayerZones;
    public Transform[] laneEnemyZones;
    public Transform[] laneOccupiedZones;

    [Header("Lane Power Texts")]
    public Text[] lanePlayerPowerTexts;
    public Text[] laneEnemyPowerTexts;

    [Header("Creature Prefab")]
    public GameObject creaturePrefab;

    [Header("Lane Buttons")]
    public Button[] laneButtons;

    [Header("Buttons")]
    public Button endTurnButton;
    public Button surrenderButton;
    public Button returnButton;

    [Header("Card Detail Panel")]
    public GameObject detailPanel;
    public Text detailNameText;
    public Text detailCostText;
    public Text detailStatsText;
    public Text detailDescText;

    [HideInInspector] public bool[] laneOccupiedThisRound = new bool[3];

    private List<GameObject> handCardObjects = new List<GameObject>();
    private CardData selectedCard;
    private GameObject selectedCardObject;
    private Dictionary<int, List<GameObject>> creatureIconsPerLane = new Dictionary<int, List<GameObject>>();
    private List<GhostCard> playerGhostCards = new List<GhostCard>();
    private bool isGameOver = false;

    private class GhostCard
    {
        public GameObject gameObject;
        public CardData card;
        public int lane;
    }

    void Start()
    {
        for (int i = 0; i < 3; i++)
            creatureIconsPerLane[i] = new List<GameObject>();

        endTurnButton.onClick.AddListener(OnEndTurnClicked);
        surrenderButton.onClick.AddListener(OnSurrenderClicked);
        if (returnButton != null)
        {
            returnButton.onClick.AddListener(OnReturnClicked);
            returnButton.gameObject.SetActive(false);
        }

        for (int i = 0; i < laneButtons.Length; i++)
        {
            int laneIndex = i;
            laneButtons[i].onClick.RemoveAllListeners();
            laneButtons[i].onClick.AddListener(() => OnLaneClicked(laneIndex));
        }

        if (detailPanel) detailPanel.SetActive(false);
    }

    public void RefreshAll(PlayerData player, PlayerData enemy,
        List<BattleManager.CardDeployment> playerDeployments = null,
        List<BattleManager.CardDeployment> enemyDeployments = null)
    {
        if (playerNameText) playerNameText.text = player.playerName;
        if (playerEnergyText) playerEnergyText.text = $"能量：{player.currentEnergy}/{player.maxEnergy}";
        if (playerDeckText) playerDeckText.text = $"牌库：{player.deck.Count}";
        if (enemyNameText) enemyNameText.text = enemy.playerName;
        if (enemyEnergyText) enemyEnergyText.text = $"能量：{enemy.currentEnergy}/{enemy.maxEnergy}";
        if (enemyDeckText) enemyDeckText.text = $"牌库：{enemy.deck.Count}";

        RefreshHand(player.hand);

        for (int i = 0; i < 3; i++)
        {
            RefreshCreatureIcons(i, player.lanes[i], enemy.lanes[i]);

            int playerPower = 0;
            foreach (var c in player.lanes[i]) playerPower += c.currentPower;
            int enemyPower = 0;
            foreach (var c in enemy.lanes[i]) enemyPower += c.currentPower;

            if (lanePlayerPowerTexts != null && lanePlayerPowerTexts[i] != null)
                lanePlayerPowerTexts[i].text = $"我方力量：{playerPower}";
            if (laneEnemyPowerTexts != null && laneEnemyPowerTexts[i] != null)
                laneEnemyPowerTexts[i].text = $"敌方力量：{enemyPower}";
        }

        RefreshGhostCards(playerDeployments);

        if (selectedCard != null)
            ShowCardDetail(selectedCard);
        else
            detailPanel?.SetActive(false);
    }

    void RefreshGhostCards(List<BattleManager.CardDeployment> deployments)
    {
        foreach (var ghost in playerGhostCards) Destroy(ghost.gameObject);
        playerGhostCards.Clear();
        if (deployments == null || lanePlayerZones == null) return;

        for (int i = 0; i < 3; i++)
        {
            if (i >= lanePlayerZones.Length || lanePlayerZones[i] == null) continue;
            var laneDeploys = deployments.Where(d => d.lane == i).ToList();
            foreach (var dep in laneDeploys)
            {
                GameObject ghost = Instantiate(cardPrefab, lanePlayerZones[i]);
                var img = ghost.GetComponent<Image>();
                if (img != null)
                {
                    img.color = new Color(1f, 1f, 1f, 0.5f);
                    img.raycastTarget = false;
                }
                Text[] texts = ghost.GetComponentsInChildren<Text>();
                if (texts.Length >= 3)
                {
                    texts[0].text = dep.card.cardName;
                    texts[1].text = dep.card.cost.ToString();
                    texts[2].text = dep.card.cardType == CardType.Creature ? $"{dep.card.power}/{dep.card.health}" : "法术";
                }
                playerGhostCards.Add(new GhostCard { gameObject = ghost, card = dep.card, lane = i });
            }
        }
    }

    void RefreshHand(List<CardData> hand)
    {
        foreach (var obj in handCardObjects) Destroy(obj);
        handCardObjects.Clear();

        int cardCount = hand.Count;
        float cardWidth = 120f, spacing = 10f;
        float totalWidth = cardCount * cardWidth + (cardCount - 1) * spacing;
        float startX = -totalWidth / 2f + cardWidth / 2f;

        for (int i = 0; i < hand.Count; i++)
        {
            CardData card = hand[i];
            GameObject cardGO = Instantiate(cardPrefab, handContent);

            RectTransform rt = cardGO.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(cardWidth, 160);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(startX + i * (cardWidth + spacing), 0);

            Text[] texts = cardGO.GetComponentsInChildren<Text>();
            if (texts.Length >= 1) texts[0].text = card.cardName;
            if (texts.Length >= 2) texts[1].text = card.cost.ToString();
            if (texts.Length >= 3)
                texts[2].text = card.cardType == CardType.Creature ? $"{card.power}/{card.health}" : "法术";

            Button btn = cardGO.GetComponent<Button>();
            if (btn != null)
            {
                CardData capturedCard = card;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => OnCardClicked(capturedCard, cardGO));
            }
            handCardObjects.Add(cardGO);
        }

        ClearSelection();
    }

    void RefreshCreatureIcons(int laneIndex, List<CreatureOnBoard> playerCreatures, List<CreatureOnBoard> enemyCreatures)
    {
        if (creatureIconsPerLane.ContainsKey(laneIndex))
        {
            foreach (var icon in creatureIconsPerLane[laneIndex]) Destroy(icon);
            creatureIconsPerLane[laneIndex].Clear();
        }

        bool playerOccupies = playerCreatures.Count > 0 && enemyCreatures.Count == 0 && laneOccupiedThisRound[laneIndex];
        bool enemyOccupies = enemyCreatures.Count > 0 && playerCreatures.Count == 0 && laneOccupiedThisRound[laneIndex];

        Transform playerParent = (playerOccupies && laneOccupiedZones != null && laneOccupiedZones[laneIndex] != null)
            ? laneOccupiedZones[laneIndex]
            : (lanePlayerZones != null && lanePlayerZones[laneIndex] != null ? lanePlayerZones[laneIndex] : null);
        if (playerParent != null)
        {
            foreach (var creature in playerCreatures)
            {
                GameObject icon = Instantiate(creaturePrefab, playerParent);
                SetupCreatureIcon(icon, creature, true);
                creatureIconsPerLane[laneIndex].Add(icon);
            }
        }

        Transform enemyParent = (enemyOccupies && laneOccupiedZones != null && laneOccupiedZones[laneIndex] != null)
            ? laneOccupiedZones[laneIndex]
            : (laneEnemyZones != null && laneEnemyZones[laneIndex] != null ? laneEnemyZones[laneIndex] : null);
        if (enemyParent != null)
        {
            foreach (var creature in enemyCreatures)
            {
                GameObject icon = Instantiate(creaturePrefab, enemyParent);
                SetupCreatureIcon(icon, creature, false);
                creatureIconsPerLane[laneIndex].Add(icon);
            }
        }
    }

    void SetupCreatureIcon(GameObject icon, CreatureOnBoard creature, bool isPlayer)
    {
        Text[] texts = icon.GetComponentsInChildren<Text>();
        if (texts.Length >= 2)
        {
            texts[0].text = creature.currentPower.ToString();
            texts[1].text = creature.currentHealth.ToString();
        }
        Image bg = icon.GetComponent<Image>();
        if (bg != null)
            bg.color = isPlayer ? new Color(0.2f, 0.6f, 1f, 0.8f) : new Color(1f, 0.3f, 0.3f, 0.8f);

        // 添加点击查看详情功能
        Button btn = icon.GetComponent<Button>();
        if (btn == null) btn = icon.AddComponent<Button>();
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(() => OnCreatureClicked(creature));
    }

    void OnCreatureClicked(CreatureOnBoard creature)
    {
        ClearSelection();
        ShowCreatureDetail(creature);
    }

    void ShowCreatureDetail(CreatureOnBoard creature)
    {
        if (detailPanel == null) return;
        detailPanel.SetActive(true);

        if (detailNameText) detailNameText.text = creature.baseCard.cardName;
        if (detailCostText) detailCostText.text = $"费用：{creature.baseCard.cost}";
        if (detailStatsText)
            detailStatsText.text = $"攻击：{creature.currentPower}  生命：{creature.currentHealth}";
        if (detailDescText)
        {
            string desc = creature.baseCard.description;
            if (creature.baseCard.keywords != null && creature.baseCard.keywords.Count > 0)
                desc += "\n词条：" + string.Join("、", creature.baseCard.keywords);
            detailDescText.text = desc;
        }
    }

    void ShowCardDetail(CardData card)
    {
        if (detailPanel == null) return;
        detailPanel.SetActive(true);
        if (detailNameText) detailNameText.text = card.cardName;
        if (detailCostText) detailCostText.text = $"费用：{card.cost}";
        if (detailStatsText)
        {
            if (card.cardType == CardType.Creature)
                detailStatsText.text = $"攻击：{card.power}  生命：{card.health}";
            else
                detailStatsText.text = "法术";
        }
        if (detailDescText)
        {
            string desc = card.description;
            if (card.keywords != null && card.keywords.Count > 0)
                desc += "\n词条：" + string.Join("、", card.keywords);
            detailDescText.text = desc;
        }
    }

    void ClearSelection()
    {
        if (selectedCardObject != null)
        {
            selectedCardObject.transform.localScale = Vector3.one;
            Image img = selectedCardObject.GetComponent<Image>();
            if (img != null) img.color = Color.white;
        }
        selectedCard = null;
        selectedCardObject = null;
    }

    void OnCardClicked(CardData card, GameObject cardObj)
    {
        if (battleManager == null || isGameOver) return;
        if (card.cost > battleManager.player.currentEnergy) return;

        selectedCard = card;
        selectedCardObject = cardObj;
        cardObj.transform.localScale = Vector3.one * 1.2f;
        Image img = cardObj.GetComponent<Image>();
        if (img != null) img.color = Color.yellow;

        ShowCardDetail(card);
    }

    void OnLaneClicked(int laneIndex)
    {
        if (battleManager == null || selectedCard == null || isGameOver) return;
        battleManager.PlayerDeployCard(selectedCard, laneIndex);
        ClearSelection();
        if (detailPanel) detailPanel.SetActive(false);
    }

    void OnEndTurnClicked()
    {
        if (isGameOver) return;
        ClearSelection();
        if (detailPanel) detailPanel.SetActive(false);
        if (battleManager != null) battleManager.PlayerEndTurn();
    }

    void OnSurrenderClicked()
    {
        SceneManager.LoadScene("SampleScene");
    }

    void OnReturnClicked()
    {
        SceneManager.LoadScene("SampleScene");
    }

    public void OnGameOver()
    {
        isGameOver = true;
        if (returnButton != null) returnButton.gameObject.SetActive(true);
        if (surrenderButton != null) surrenderButton.interactable = false;
        if (endTurnButton != null) endTurnButton.interactable = false;
        foreach (var btn in laneButtons) btn.interactable = false;
    }
}