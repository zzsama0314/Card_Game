namespace Game.UI
{
using Game.Core;
using Game.Battle;
using System.Collections;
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
    private List<GhostCard> enemyGhostCards = new List<GhostCard>();
    private bool isGameOver = false;
    private BattlePresentation presentation;

    private class GhostCard
    {
        public GameObject gameObject;
        public CardData card;
        public int lane;
        public CanvasGroup canvasGroup;
        public bool isEnemy;
    }

    void Start()
    {
        for (int i = 0; i < 3; i++)
            creatureIconsPerLane[i] = new List<GameObject>();

        if (endTurnButton != null)
            endTurnButton.onClick.AddListener(OnEndTurnClicked);
        else
            Debug.LogError("[BattleUI] End Turn button is not assigned.");

        if (surrenderButton != null)
            surrenderButton.onClick.AddListener(OnSurrenderClicked);
        else
            Debug.LogError("[BattleUI] Surrender button is not assigned.");

        if (returnButton != null)
        {
            returnButton.onClick.AddListener(OnReturnClicked);
            returnButton.gameObject.SetActive(false);
        }

        if (laneButtons == null || laneButtons.Length < 3)
        {
            Debug.LogError("[BattleUI] Three lane buttons are required.");
        }
        else
        {
            for (int i = 0; i < laneButtons.Length; i++)
            {
                if (laneButtons[i] == null)
                {
                    Debug.LogError($"[BattleUI] Lane button {i} is not assigned.");
                    continue;
                }

                int laneIndex = i;
                laneButtons[i].onClick.RemoveAllListeners();
                laneButtons[i].onClick.AddListener(() => OnLaneClicked(laneIndex));
            }
        }

        if (detailPanel) detailPanel.SetActive(false);

        presentation = GetComponent<BattlePresentation>();
        if (presentation == null)
            presentation = gameObject.AddComponent<BattlePresentation>();
        presentation.Initialize(this, battleManager);
    }

    void Update()
    {
        if (battleManager == null || isGameOver) return;

        if (Input.GetKeyDown(KeyCode.Space) &&
            battleManager.CurrentPhase == BattlePhase.PlayerTurn)
        {
            OnEndTurnClicked();
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            ClearSelection();
            if (detailPanel) detailPanel.SetActive(false);
        }
    }

    public void RefreshAll(PlayerData player, PlayerData enemy,
        List<CardDeployment> playerDeployments = null,
        List<CardDeployment> enemyDeployments = null)
    {
        if (player == null || enemy == null)
        {
            Debug.LogError("[BattleUI] Cannot refresh battle UI without both player states.");
            return;
        }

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

            if (lanePlayerPowerTexts != null && i < lanePlayerPowerTexts.Length && lanePlayerPowerTexts[i] != null)
                lanePlayerPowerTexts[i].text = $"我方力量：{playerPower}";
            if (laneEnemyPowerTexts != null && i < laneEnemyPowerTexts.Length && laneEnemyPowerTexts[i] != null)
                laneEnemyPowerTexts[i].text = $"敌方力量：{enemyPower}";
        }

        RefreshGhostCards(playerDeployments, enemyDeployments);

        if (selectedCard != null)
            ShowCardDetail(selectedCard);
        else
            detailPanel?.SetActive(false);

        presentation?.RefreshFromBattleState();
    }

    void RefreshGhostCards(
        List<CardDeployment> playerDeployments,
        List<CardDeployment> enemyDeployments)
    {
        foreach (GhostCard ghost in playerGhostCards) Destroy(ghost.gameObject);
        foreach (GhostCard ghost in enemyGhostCards) Destroy(ghost.gameObject);
        playerGhostCards.Clear();
        enemyGhostCards.Clear();

        if (cardPrefab == null) return;
        CreateGhostCards(playerDeployments, false);
        CreateGhostCards(enemyDeployments, true);
    }

    void CreateGhostCards(List<CardDeployment> deployments, bool isEnemy)
    {
        if (deployments == null) return;
        Transform[] zones = isEnemy ? laneEnemyZones : lanePlayerZones;
        if (zones == null) return;

        for (int lane = 0; lane < 3; lane++)
        {
            if (lane >= zones.Length || zones[lane] == null) continue;
            List<CardDeployment> laneDeployments = deployments
                .Where(deployment => deployment.lane == lane)
                .ToList();

            for (int index = 0; index < laneDeployments.Count; index++)
            {
                CardDeployment deployment = laneDeployments[index];
                GameObject ghost = Instantiate(cardPrefab, zones[lane]);
                RectTransform ghostRect = ghost.GetComponent<RectTransform>();
                ghostRect.anchorMin = ghostRect.anchorMax = new Vector2(0.5f, 0.5f);
                ghostRect.pivot = new Vector2(0.5f, 0.5f);
                ghostRect.sizeDelta = new Vector2(94, 122);
                float spacing = 54f;
                ghostRect.anchoredPosition = new Vector2(
                    (index - (laneDeployments.Count - 1) * 0.5f) * spacing,
                    isEnemy ? -8f : 8f);

                CanvasGroup canvasGroup = ghost.GetComponent<CanvasGroup>();
                if (canvasGroup == null) canvasGroup = ghost.AddComponent<CanvasGroup>();
                canvasGroup.alpha = isEnemy ? 0f : 1f;
                canvasGroup.blocksRaycasts = false;

                Image image = ghost.GetComponent<Image>();
                if (image != null)
                {
                    Color color = GetCardColor(deployment.card.cardType);
                    if (isEnemy)
                        color = Color.Lerp(color, new Color(0.42f, 0.035f, 0.08f), 0.55f);
                    color.a = isEnemy ? 0.68f : 0.44f;
                    image.color = color;
                    image.raycastTarget = false;
                    EnsureOutline(
                        image,
                        isEnemy
                            ? new Color(1f, 0.32f, 0.42f, 0.42f)
                            : new Color(0.35f, 0.85f, 1f, 0.28f));
                }

                Text[] texts = ghost.GetComponentsInChildren<Text>();
                if (texts.Length >= 3)
                {
                    texts[0].text = deployment.card.cardName;
                    texts[1].text = deployment.card.cost.ToString();
                    texts[2].text = deployment.card.cardType == CardType.Creature
                        ? $"{deployment.card.power}/{deployment.card.health}"
                        : "SPELL";
                    StylePreviewText(texts[0], 12, TextAnchor.MiddleCenter, -18);
                    StylePreviewText(texts[1], 16, TextAnchor.MiddleLeft, -16, true);
                    StylePreviewText(texts[2], 13, TextAnchor.MiddleCenter, 18, false, true);

                    if (isEnemy)
                    {
                        foreach (Text text in texts)
                            text.color = new Color(1f, 0.8f, 0.84f, 0.95f);
                    }
                }

                GhostCard ghostCard = new GhostCard
                {
                    gameObject = ghost,
                    card = deployment.card,
                    lane = lane,
                    canvasGroup = canvasGroup,
                    isEnemy = isEnemy
                };
                if (isEnemy) enemyGhostCards.Add(ghostCard);
                else playerGhostCards.Add(ghostCard);
            }
        }
    }

    public IEnumerator PlayDeploymentRevealSequence(
        List<CardDeployment> playerDeployments,
        List<CardDeployment> enemyDeployments)
    {
        presentation?.ShowRevealPhase();
        yield return new WaitForSecondsRealtime(0.5f);

        if (enemyGhostCards.Count == 0)
        {
            presentation?.ShowEnemyPassed();
            yield return new WaitForSecondsRealtime(0.35f);
            yield break;
        }

        foreach (GhostCard ghost in enemyGhostCards)
        {
            if (ghost == null || ghost.gameObject == null) continue;

            presentation?.ShowEnemyCardReveal(ghost.card, ghost.lane);
            if (ghost.canvasGroup != null)
                yield return FadeCanvasGroup(ghost.canvasGroup, 0f, 1f, 0.25f);
            yield return new WaitForSecondsRealtime(0.42f);
        }

        yield return new WaitForSecondsRealtime(0.3f);
    }

    IEnumerator FadeCanvasGroup(CanvasGroup group, float from, float to, float duration)
    {
        float timer = 0f;
        group.alpha = from;
        while (timer < duration)
        {
            timer += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(timer / duration));
            yield return null;
        }
        group.alpha = to;
    }

    void RefreshHand(List<CardData> hand)
    {
        if (handContent == null || cardPrefab == null)
        {
            if (handContent == null) Debug.LogError("[BattleUI] Hand content is not assigned.");
            if (cardPrefab == null) Debug.LogError("[BattleUI] Card prefab is not assigned.");
            return;
        }

        foreach (var obj in handCardObjects) Destroy(obj);
        handCardObjects.Clear();

        int cardCount = hand.Count;
        float cardWidth = 148f;
        float cardHeight = 196f;
        float spacing = cardCount > 1
            ? Mathf.Clamp((1500f - cardWidth) / (cardCount - 1), 4f, 12f)
            : 0f;
        float totalWidth = cardCount * cardWidth + (cardCount - 1) * spacing;
        float startX = -totalWidth / 2f + cardWidth / 2f;

        for (int i = 0; i < hand.Count; i++)
        {
            CardData card = hand[i];
            GameObject cardGO = Instantiate(cardPrefab, handContent);

            RectTransform rt = cardGO.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(cardWidth, cardHeight);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);

            Vector2 position = new Vector2(startX + i * (cardWidth + spacing), 0);
            CardHoverEffect hover = cardGO.GetComponent<CardHoverEffect>();
            if (hover == null) hover = cardGO.AddComponent<CardHoverEffect>();
            hover.Configure(position);

            Color baseColor = GetCardColor(card.cardType);
            Image img = cardGO.GetComponent<Image>();
            if (img != null)
            {
                img.color = baseColor;
                EnsureOutline(img, new Color(0.34f, 0.86f, 1f, 0.38f));
            }

            Text[] texts = cardGO.GetComponentsInChildren<Text>();
            if (texts.Length >= 1)
            {
                texts[0].text = card.cardName;
                StyleCardName(texts[0]);
            }
            if (texts.Length >= 2)
            {
                texts[1].text = card.cost.ToString();
                StyleCardCost(texts[1]);
            }
            if (texts.Length >= 3)
            {
                texts[2].text = card.cardType == CardType.Creature ? $"{card.power}/{card.health}" : "SPELL";
                StyleCardStats(texts[2], card.cardType);
            }

            AddCostBadge(cardGO, img != null ? img.sprite : null);
            AddCardAccent(cardGO, card.cardType);

            Button btn = cardGO.GetComponent<Button>();
            if (btn != null)
            {
                CardData capturedCard = card;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => OnCardClicked(capturedCard, cardGO));
                btn.transition = Selectable.Transition.ColorTint;
                ColorBlock colors = btn.colors;
                colors.normalColor = baseColor;
                colors.highlightedColor = Color.Lerp(baseColor, Color.white, 0.14f);
                colors.pressedColor = Color.Lerp(baseColor, Color.black, 0.16f);
                colors.selectedColor = colors.highlightedColor;
                colors.fadeDuration = 0.08f;
                btn.colors = colors;
            }
            handCardObjects.Add(cardGO);
        }

        ClearSelection();
    }

    void RefreshCreatureIcons(int laneIndex, List<CreatureOnBoard> playerCreatures, List<CreatureOnBoard> enemyCreatures)
    {
        if (creaturePrefab == null)
        {
            Debug.LogError("[BattleUI] Creature prefab is not assigned.");
            return;
        }

        if (creatureIconsPerLane.ContainsKey(laneIndex))
        {
            foreach (var icon in creatureIconsPerLane[laneIndex]) Destroy(icon);
            creatureIconsPerLane[laneIndex].Clear();
        }

        bool playerOccupies = playerCreatures.Count > 0 && enemyCreatures.Count == 0 && laneOccupiedThisRound[laneIndex];
        bool enemyOccupies = enemyCreatures.Count > 0 && playerCreatures.Count == 0 && laneOccupiedThisRound[laneIndex];

        Transform playerParent = (playerOccupies && laneOccupiedZones != null &&
            laneIndex < laneOccupiedZones.Length && laneOccupiedZones[laneIndex] != null)
            ? laneOccupiedZones[laneIndex]
            : (lanePlayerZones != null && laneIndex < lanePlayerZones.Length && lanePlayerZones[laneIndex] != null
                ? lanePlayerZones[laneIndex]
                : null);
        if (playerParent != null)
        {
            for (int index = 0; index < playerCreatures.Count; index++)
            {
                CreatureOnBoard creature = playerCreatures[index];
                GameObject icon = Instantiate(creaturePrefab, playerParent);
                SetupCreatureIcon(icon, creature, true);
                PositionCreatureIcon(icon, index, playerCreatures.Count, true);
                creatureIconsPerLane[laneIndex].Add(icon);
            }
        }

        Transform enemyParent = (enemyOccupies && laneOccupiedZones != null &&
            laneIndex < laneOccupiedZones.Length && laneOccupiedZones[laneIndex] != null)
            ? laneOccupiedZones[laneIndex]
            : (laneEnemyZones != null && laneIndex < laneEnemyZones.Length && laneEnemyZones[laneIndex] != null
                ? laneEnemyZones[laneIndex]
                : null);
        if (enemyParent != null)
        {
            for (int index = 0; index < enemyCreatures.Count; index++)
            {
                CreatureOnBoard creature = enemyCreatures[index];
                GameObject icon = Instantiate(creaturePrefab, enemyParent);
                SetupCreatureIcon(icon, creature, false);
                PositionCreatureIcon(icon, index, enemyCreatures.Count, false);
                creatureIconsPerLane[laneIndex].Add(icon);
            }
        }
    }

    void SetupCreatureIcon(GameObject icon, CreatureOnBoard creature, bool isPlayer)
    {
        RectTransform iconRect = icon.GetComponent<RectTransform>();
        iconRect.sizeDelta = new Vector2(78, 100);

        Text[] texts = icon.GetComponentsInChildren<Text>();
        if (texts.Length >= 2)
        {
            texts[0].text = creature.currentPower.ToString();
            texts[1].text = creature.currentHealth.ToString();
            StyleCreatureStat(texts[0], new Vector2(0, 0), new Vector2(18, 15), TextAnchor.MiddleLeft);
            StyleCreatureStat(texts[1], new Vector2(1, 0), new Vector2(-18, 15), TextAnchor.MiddleRight);
        }
        Image bg = icon.GetComponent<Image>();
        if (bg != null)
        {
            bg.color = isPlayer
                ? new Color(0.035f, 0.3f, 0.39f, 0.96f)
                : new Color(0.38f, 0.055f, 0.13f, 0.96f);
            bg.raycastTarget = true;
            EnsureOutline(bg, isPlayer ? new Color(0.2f, 0.9f, 1f, 0.6f) : new Color(1f, 0.4f, 0.5f, 0.6f));
        }

        Text nameText = icon.transform.Find("CreatureName")?.GetComponent<Text>();
        if (nameText == null)
        {
            GameObject nameObject = new GameObject("CreatureName", typeof(RectTransform), typeof(Text));
            nameObject.transform.SetParent(icon.transform, false);
            nameText = nameObject.GetComponent<Text>();
        }
        nameText.font = texts.Length > 0 ? texts[0].font : playerNameText != null ? playerNameText.font : null;
        nameText.text = creature.baseCard.cardName;
        nameText.fontSize = 11;
        nameText.fontStyle = FontStyle.Bold;
        nameText.color = new Color(0.88f, 0.97f, 1f, 0.95f);
        nameText.alignment = TextAnchor.MiddleCenter;
        nameText.raycastTarget = false;
        nameText.horizontalOverflow = HorizontalWrapMode.Wrap;
        nameText.verticalOverflow = VerticalWrapMode.Truncate;
        RectTransform nameRect = nameText.rectTransform;
        nameRect.anchorMin = nameRect.anchorMax = new Vector2(0.5f, 1f);
        nameRect.pivot = new Vector2(0.5f, 1f);
        nameRect.anchoredPosition = new Vector2(0, -8);
        nameRect.sizeDelta = new Vector2(72, 32);

        Button btn = icon.GetComponent<Button>();
        if (btn == null) btn = icon.AddComponent<Button>();
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(() => OnCreatureClicked(creature));
        if (bg != null)
        {
            btn.targetGraphic = bg;
            btn.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = btn.colors;
            colors.normalColor = bg.color;
            colors.highlightedColor = Color.Lerp(bg.color, Color.white, 0.14f);
            colors.pressedColor = Color.Lerp(bg.color, Color.black, 0.14f);
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
        }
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
            CardHoverEffect hover = selectedCardObject.GetComponent<CardHoverEffect>();
            if (hover != null) hover.SetSelected(false);

            Image img = selectedCardObject.GetComponent<Image>();
            if (img != null)
                img.color = selectedCard != null ? GetCardColor(selectedCard.cardType) : Color.white;
        }
        selectedCard = null;
        selectedCardObject = null;
        presentation?.SetLaneTargeting(false);
    }

    void OnCardClicked(CardData card, GameObject cardObj)
    {
        if (battleManager == null || isGameOver || battleManager.CurrentPhase != BattlePhase.PlayerTurn) return;
        if (card.cost > battleManager.player.currentEnergy) return;

        selectedCard = card;
        selectedCardObject = cardObj;
        CardHoverEffect hover = cardObj.GetComponent<CardHoverEffect>();
        if (hover != null) hover.SetSelected(true);

        Image img = cardObj.GetComponent<Image>();
        if (img != null) img.color = Color.Lerp(GetCardColor(card.cardType), Color.white, 0.16f);

        ShowCardDetail(card);
        presentation?.SetLaneTargeting(true, card);
    }

    void OnLaneClicked(int laneIndex)
    {
        if (battleManager == null || selectedCard == null || isGameOver) return;
        if (battleManager.PlayerDeployCard(selectedCard, laneIndex))
        {
            ClearSelection();
            if (detailPanel) detailPanel.SetActive(false);
        }
    }

    void OnEndTurnClicked()
    {
        if (isGameOver || battleManager == null || battleManager.CurrentPhase != BattlePhase.PlayerTurn) return;
        ClearSelection();
        if (detailPanel) detailPanel.SetActive(false);
        if (endTurnButton != null) endTurnButton.interactable = false;
        battleManager.PlayerEndTurn();
    }

    void OnSurrenderClicked()
    {
        // Surrender is a defeat: record it before leaving so the world scene
        // shows the same aftermath as a lost battle.
        if (battleManager != null)
            battleManager.Surrender();
        Time.timeScale = 1f;
        SceneManager.LoadScene("SampleScene");
    }

    void OnReturnClicked()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("SampleScene");
    }

    Color GetCardColor(CardType cardType)
    {
        return cardType == CardType.Creature
            ? new Color(0.035f, 0.2f, 0.23f, 1f)
            : new Color(0.075f, 0.1f, 0.26f, 1f);
    }

    void StyleCardName(Text text)
    {
        text.font = playerNameText != null ? playerNameText.font : text.font;
        text.fontSize = 16;
        text.fontStyle = FontStyle.Bold;
        text.color = new Color(0.9f, 0.97f, 1f);
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        RectTransform rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0, -35);
        rect.sizeDelta = new Vector2(130, 48);
        EnsureTextShadow(text);
    }

    void StyleCardCost(Text text)
    {
        text.font = playerNameText != null ? playerNameText.font : text.font;
        text.fontSize = 22;
        text.fontStyle = FontStyle.Bold;
        text.color = Color.white;
        text.alignment = TextAnchor.MiddleCenter;
        RectTransform rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(17, -15);
        rect.sizeDelta = new Vector2(32, 32);
        EnsureTextShadow(text);
    }

    void StyleCardStats(Text text, CardType type)
    {
        text.font = playerNameText != null ? playerNameText.font : text.font;
        text.fontSize = 17;
        text.fontStyle = FontStyle.Bold;
        text.color = type == CardType.Creature
            ? new Color(0.9f, 0.97f, 1f)
            : new Color(0.42f, 0.88f, 1f);
        text.alignment = TextAnchor.MiddleCenter;
        RectTransform rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0);
        rect.pivot = new Vector2(0.5f, 0);
        rect.anchoredPosition = new Vector2(0, 18);
        rect.sizeDelta = new Vector2(130, 30);
        EnsureTextShadow(text);
    }

    void StylePreviewText(
        Text text,
        int size,
        TextAnchor alignment,
        float y,
        bool isCost = false,
        bool isBottom = false)
    {
        text.font = playerNameText != null ? playerNameText.font : text.font;
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.color = new Color(0.85f, 0.95f, 1f, 0.85f);
        text.alignment = alignment;

        RectTransform rect = text.rectTransform;
        if (isCost)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(10, y);
            rect.sizeDelta = new Vector2(34, 24);
        }
        else if (isBottom)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0);
            rect.pivot = new Vector2(0.5f, 0);
            rect.anchoredPosition = new Vector2(0, y);
            rect.sizeDelta = new Vector2(84, 24);
        }
        else
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1);
            rect.pivot = new Vector2(0.5f, 1);
            rect.anchoredPosition = new Vector2(0, y);
            rect.sizeDelta = new Vector2(86, 36);
        }
    }

    void AddCostBadge(GameObject card, Sprite sprite)
    {
        GameObject badge = new GameObject("CostBadge", typeof(RectTransform), typeof(Image));
        badge.transform.SetParent(card.transform, false);
        badge.transform.SetAsFirstSibling();
        Image image = badge.GetComponent<Image>();
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.color = new Color(1f, 0.69f, 0.2f, 1f);
        image.raycastTarget = false;
        RectTransform rect = badge.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(12, -12);
        rect.sizeDelta = new Vector2(42, 42);
    }

    void AddCardAccent(GameObject card, CardType type)
    {
        GameObject accentObject = new GameObject("CardAccent", typeof(RectTransform), typeof(Image));
        accentObject.transform.SetParent(card.transform, false);
        accentObject.transform.SetAsFirstSibling();
        Image accent = accentObject.GetComponent<Image>();
        accent.color = type == CardType.Creature
            ? new Color(0.2f, 0.9f, 1f, 0.75f)
            : new Color(0.48f, 0.55f, 1f, 0.8f);
        accent.raycastTarget = false;
        RectTransform rect = accentObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.1f, 1);
        rect.anchorMax = new Vector2(0.9f, 1);
        rect.pivot = new Vector2(0.5f, 1);
        rect.anchoredPosition = new Vector2(0, -5);
        rect.sizeDelta = new Vector2(0, 3);
    }

    void PositionCreatureIcon(GameObject icon, int index, int count, bool isPlayer)
    {
        RectTransform rect = icon.GetComponent<RectTransform>();
        float spacing = count > 1 ? Mathf.Min(58f, 150f / (count - 1)) : 0f;
        float x = (index - (count - 1) * 0.5f) * spacing;
        float y = count > 2 && index % 2 == 1 ? -10f : 4f;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.localScale = Vector3.one * (count > 2 ? 0.9f : 1f);
    }

    void StyleCreatureStat(Text text, Vector2 anchor, Vector2 position, TextAnchor alignment)
    {
        text.font = playerNameText != null ? playerNameText.font : text.font;
        text.fontSize = 19;
        text.fontStyle = FontStyle.Bold;
        text.color = Color.white;
        text.alignment = alignment;
        RectTransform rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(30, 24);
        EnsureTextShadow(text);
    }

    void EnsureOutline(Graphic graphic, Color color)
    {
        Outline outline = graphic.GetComponent<Outline>();
        if (outline == null) outline = graphic.gameObject.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = new Vector2(1, -1);
        outline.useGraphicAlpha = true;
    }

    void EnsureTextShadow(Text text)
    {
        Shadow shadow = text.GetComponent<Shadow>();
        if (shadow == null) shadow = text.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
        shadow.effectDistance = new Vector2(1, -1);
    }

    public void OnGameOver()
    {
        isGameOver = true;
        if (returnButton != null) returnButton.gameObject.SetActive(true);
        if (surrenderButton != null) surrenderButton.interactable = false;
        if (endTurnButton != null) endTurnButton.interactable = false;
        if (laneButtons != null)
        {
            foreach (var btn in laneButtons)
            {
                if (btn != null)
                    btn.interactable = false;
            }
        }
    }
}
}
