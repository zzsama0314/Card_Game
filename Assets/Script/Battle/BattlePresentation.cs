namespace Game.Battle
{
using Game.Core;
using Game.UI;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BattlePresentation : MonoBehaviour
{
    private static readonly Color TextPrimary = new Color(0.88f, 0.95f, 1f, 1f);
    private static readonly Color TextMuted = new Color(0.48f, 0.65f, 0.75f, 1f);
    private static readonly Color PlayerColor = new Color(0.16f, 0.78f, 0.92f, 1f);
    private static readonly Color EnemyColor = new Color(1f, 0.31f, 0.42f, 1f);
    private static readonly Color AccentColor = new Color(1f, 0.69f, 0.2f, 1f);
    private static readonly Color PanelColor = new Color(0.025f, 0.075f, 0.12f, 0.94f);
    private static readonly Color BackdropColor = new Color(0.008f, 0.022f, 0.04f, 0.94f);

    private UIManager ui;
    private BattleManager battle;
    private Canvas canvas;
    private RectTransform canvasRect;
    private Font font;
    private Sprite roundedSprite;

    private Text roundText;
    private Text phaseText;
    private Text aiStatusText;
    private Text playToastText;
    private Image screenFlash;
    private RectTransform scanLine;
    private RectTransform bannerRoot;
    private CanvasGroup bannerGroup;
    private Image bannerBackground;
    private Text bannerText;
    private Coroutine bannerRoutine;
    private Coroutine flashRoutine;
    private Coroutine toastRoutine;
    private string lastMctsStatus = string.Empty;

    private readonly RectTransform[] laneRoots = new RectTransform[3];
    private readonly Image[] laneBackgrounds = new Image[3];
    private readonly Image[] lanePulses = new Image[3];
    private readonly Image[] laneDots = new Image[3];
    private readonly Text[] laneLabels = new Text[3];
    private readonly Image[] laneTargetOverlays = new Image[3];
    private readonly bool[] laneTargetValidity = new bool[3];
    private bool laneTargetingActive;
    private bool initialized;

    public void Initialize(UIManager owner, BattleManager battleManager)
    {
        if (initialized) return;
        initialized = true;

        ui = owner;
        battle = battleManager;
        canvas = GetComponent<Canvas>();
        canvasRect = canvas.transform as RectTransform;
        font = ui.playerNameText != null ? ui.playerNameText.font : null;
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        Image referencePanel = ui.detailPanel != null ? ui.detailPanel.GetComponent<Image>() : null;
        roundedSprite = referencePanel != null ? referencePanel.sprite : null;

        BuildBackdrop();
        CreateStatusHeader();
        StyleInfoPanels();
        StyleLanes();
        StyleHandArea();
        StyleActions();
        StyleDetailPanel();
        CreateBanner();
        CreateEffectsLayer();
        Subscribe();
        ApplyBattlePhase(battle.CurrentPhase);
        RefreshFromBattleState();
    }

    void OnDestroy()
    {
        Unsubscribe();
    }

    public void RefreshFromBattleState()
    {
        if (battle == null) return;

        for (int lane = 0; lane < 3; lane++)
        {
            int owner = battle.GetLaneOwner(lane);
            Color color = owner == 1 ? PlayerColor : owner == 2 ? EnemyColor : TextMuted;

            if (laneDots[lane] != null)
                laneDots[lane].color = new Color(color.r, color.g, color.b, 0.9f);
            if (laneLabels[lane] != null)
                laneLabels[lane].color = Color.Lerp(TextMuted, color, owner == 0 ? 0.15f : 0.85f);
            if (laneBackgrounds[lane] != null)
            {
                Color target = new Color(0.03f, 0.08f, 0.12f, 0.76f);
                if (owner == 1) target = new Color(0.025f, 0.15f, 0.19f, 0.8f);
                else if (owner == 2) target = new Color(0.17f, 0.045f, 0.075f, 0.8f);
                laneBackgrounds[lane].color = target;
            }
        }
    }

    public void SetLaneTargeting(bool active, CardData card = null)
    {
        laneTargetingActive = active;
        for (int lane = 0; lane < 3; lane++)
        {
            bool valid = !active ||
                card == null ||
                battle == null ||
                battle.CanPlayCard(card, lane);
            laneTargetValidity[lane] = valid;

            if (laneTargetOverlays[lane] != null)
            {
                laneTargetOverlays[lane].gameObject.SetActive(active);
                laneTargetOverlays[lane].color = active
                    ? valid
                        ? new Color(PlayerColor.r, PlayerColor.g, PlayerColor.b, 0.14f)
                        : new Color(EnemyColor.r, EnemyColor.g, EnemyColor.b, 0.035f)
                    : Color.clear;
            }

            if (laneLabels[lane] != null)
            {
                laneLabels[lane].text = active
                    ? valid ? $"DEPLOY  //  {lane + 1:00}" : "NO TARGET"
                    : DefaultLaneLabel(lane);
                laneLabels[lane].color = active
                    ? valid ? PlayerColor : EnemyColor
                    : TextMuted;
            }

            if (ui.laneButtons != null &&
                lane < ui.laneButtons.Length &&
                ui.laneButtons[lane] != null)
            {
                ui.laneButtons[lane].interactable = !active || valid;
            }
        }

        if (active)
            SetHint("SELECT A LANE", PlayerColor);
        else
            RestorePhaseHint();
    }

    private void RestorePhaseHint()
    {
        if (battle == null) return;

        switch (battle.CurrentPhase)
        {
            case BattlePhase.PlayerTurn:
                SetHint("YOUR TURN", TextPrimary);
                break;
            case BattlePhase.EnemyTurn:
                SetHint("ENEMY TURN", EnemyColor);
                break;
            case BattlePhase.Resolving:
                SetHint("COMBAT RESOLUTION", AccentColor);
                break;
            case BattlePhase.GameOver:
                SetHint("BATTLE COMPLETE", TextPrimary);
                break;
            default:
                SetHint("TACTICAL GRID", TextMuted);
                break;
        }
    }

    public void ShowRevealPhase()
    {
        SetHint("DEPLOYMENTS REVEALED", EnemyColor);
    }

    public void ShowEnemyCardReveal(CardData card, int lane)
    {
        if (card == null) return;

        ShowToast($"AI  //  {card.cardName}  //  LANE {lane + 1:00}", EnemyColor);
        if (lane >= 0 && lane < lanePulses.Length && lanePulses[lane] != null)
        {
            StartCoroutine(PulseLane(
                lanePulses[lane],
                new Color(EnemyColor.r, EnemyColor.g, EnemyColor.b, 0.23f),
                0.4f));
        }
        PlayFlash(new Color(EnemyColor.r, EnemyColor.g, EnemyColor.b, 0.035f), 0.12f);
    }

    public void ShowEnemyPassed()
    {
        ShowToast("AI  //  NO DEPLOYMENT", TextMuted);
    }

    private void BuildBackdrop()
    {
        GameObject backdropObject = CreateUIObject("TacticalBackdrop", canvas.transform);
        backdropObject.transform.SetAsFirstSibling();
        RectTransform backdropRect = backdropObject.GetComponent<RectTransform>();
        Stretch(backdropRect);

        Image backdrop = backdropObject.AddComponent<Image>();
        backdrop.color = BackdropColor;
        backdrop.raycastTarget = false;

        for (int i = 1; i < 12; i++)
        {
            Image vertical = CreateImage($"GridVertical{i}", backdropRect, new Color(0.2f, 0.8f, 0.95f, 0.035f));
            RectTransform rect = vertical.rectTransform;
            float x = i / 12f;
            rect.anchorMin = new Vector2(x, 0);
            rect.anchorMax = new Vector2(x, 1);
            rect.sizeDelta = new Vector2(1, 0);
            rect.anchoredPosition = Vector2.zero;
        }

        for (int i = 1; i < 7; i++)
        {
            Image horizontal = CreateImage($"GridHorizontal{i}", backdropRect, new Color(0.2f, 0.8f, 0.95f, 0.025f));
            RectTransform rect = horizontal.rectTransform;
            float y = i / 7f;
            rect.anchorMin = new Vector2(0, y);
            rect.anchorMax = new Vector2(1, y);
            rect.sizeDelta = new Vector2(0, 1);
            rect.anchoredPosition = Vector2.zero;
        }

        Image centerLine = CreateImage("CenterAxis", backdropRect, new Color(0.2f, 0.85f, 1f, 0.07f));
        RectTransform centerRect = centerLine.rectTransform;
        centerRect.anchorMin = new Vector2(0.5f, 0.1f);
        centerRect.anchorMax = new Vector2(0.5f, 0.9f);
        centerRect.sizeDelta = new Vector2(1, 0);
        centerRect.anchoredPosition = Vector2.zero;

        Image scan = CreateImage("Scanner", backdropRect, new Color(0.2f, 0.95f, 1f, 0.13f));
        scanLine = scan.rectTransform;
        scanLine.anchorMin = new Vector2(0, 0.18f);
        scanLine.anchorMax = new Vector2(1, 0.18f);
        scanLine.sizeDelta = new Vector2(0, 2);

        Image topLine = CreateImage("TopRail", backdropRect, new Color(0.2f, 0.82f, 0.98f, 0.32f));
        RectTransform topRect = topLine.rectTransform;
        topRect.anchorMin = new Vector2(0.04f, 0.945f);
        topRect.anchorMax = new Vector2(0.96f, 0.945f);
        topRect.sizeDelta = new Vector2(0, 2);

        Image bottomLine = CreateImage("BottomRail", backdropRect, new Color(0.2f, 0.82f, 0.98f, 0.2f));
        RectTransform bottomRect = bottomLine.rectTransform;
        bottomRect.anchorMin = new Vector2(0.06f, 0.075f);
        bottomRect.anchorMax = new Vector2(0.94f, 0.075f);
        bottomRect.sizeDelta = new Vector2(0, 1);
    }

    private void CreateStatusHeader()
    {
        roundText = CreateText(
            "RoundLabel",
            canvas.transform,
            "ROUND 01",
            18,
            TextMuted,
            TextAnchor.MiddleCenter,
            FontStyle.Bold);
        SetRect(roundText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0, -15), new Vector2(300, 28));
        roundText.rectTransform.pivot = new Vector2(0.5f, 1f);

        GameObject legacyHint = GameObject.Find("DeployHintText");
        if (legacyHint != null) legacyHint.SetActive(false);

        phaseText = CreateText(
            "PhaseHint",
            canvas.transform,
            "YOUR TURN",
            26,
            TextPrimary,
            TextAnchor.MiddleCenter,
            FontStyle.Bold);
        SetRect(phaseText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0, -48), new Vector2(980, 40));
        phaseText.rectTransform.pivot = new Vector2(0.5f, 1f);

        aiStatusText = CreateText(
            "AiStatus",
            canvas.transform,
            "MCTS READY  //  LOCAL SIMULATION",
            14,
            TextMuted,
            TextAnchor.MiddleCenter);
        SetRect(aiStatusText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0, -128), new Vector2(940, 25));
    }

    private void StyleInfoPanels()
    {
        if (ui.playerNameText != null)
        {
            RectTransform panel = ui.playerNameText.transform.parent as RectTransform;
            PlaceInfoPanel(panel, true);
            StyleInfoText(ui.playerNameText, 20, TextPrimary, FontStyle.Bold);
            StyleInfoText(ui.playerEnergyText, 16, AccentColor);
            StyleInfoText(ui.playerDeckText, 14, TextMuted);
            PlaceInfoTexts(ui.playerNameText, ui.playerEnergyText, ui.playerDeckText, true);
        }

        if (ui.enemyNameText != null)
        {
            RectTransform panel = ui.enemyNameText.transform.parent as RectTransform;
            PlaceInfoPanel(panel, false);
            StyleInfoText(ui.enemyNameText, 20, TextPrimary, FontStyle.Bold);
            StyleInfoText(ui.enemyEnergyText, 16, AccentColor);
            StyleInfoText(ui.enemyDeckText, 14, TextMuted);
            PlaceInfoTexts(ui.enemyNameText, ui.enemyEnergyText, ui.enemyDeckText, false);
        }
    }

    private void PlaceInfoPanel(RectTransform panel, bool player)
    {
        if (panel == null) return;

        panel.anchorMin = panel.anchorMax = new Vector2(player ? 1 : 0, 1);
        panel.pivot = new Vector2(player ? 1 : 0, 1);
        panel.anchoredPosition = new Vector2(player ? -32 : 32, -18);
        panel.sizeDelta = new Vector2(390, 92);

        Image background = panel.GetComponent<Image>();
        if (background != null)
        {
            background.color = PanelColor;
            background.raycastTarget = false;
        }
        EnsureOutline(background, player ? PlayerColor : EnemyColor);

        Image accent = CreateImage(
            player ? "PlayerAccent" : "EnemyAccent",
            panel,
            new Color((player ? PlayerColor : EnemyColor).r,
                (player ? PlayerColor : EnemyColor).g,
                (player ? PlayerColor : EnemyColor).b,
                0.9f));
        accent.rectTransform.anchorMin = new Vector2(player ? 1 : 0, 0.18f);
        accent.rectTransform.anchorMax = new Vector2(player ? 1 : 0, 0.82f);
        accent.rectTransform.sizeDelta = new Vector2(3, 0);
        accent.rectTransform.anchoredPosition = new Vector2(player ? -6 : 6, 0);
    }

    private void PlaceInfoTexts(Text name, Text energy, Text deck, bool player)
    {
        if (name != null)
        {
            SetRect(name.rectTransform, new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(18, -18), new Vector2(260, 32));
            name.rectTransform.pivot = new Vector2(0, 1);
            name.alignment = TextAnchor.MiddleLeft;
        }
        if (energy != null)
        {
            SetRect(energy.rectTransform, new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(18, -54), new Vector2(200, 24));
            energy.rectTransform.pivot = new Vector2(0, 1);
            energy.alignment = TextAnchor.MiddleLeft;
        }
        if (deck != null)
        {
            deck.rectTransform.anchorMin = deck.rectTransform.anchorMax = new Vector2(1, 1);
            deck.rectTransform.pivot = new Vector2(1, 1);
            deck.rectTransform.anchoredPosition = new Vector2(-16, -54);
            deck.rectTransform.sizeDelta = new Vector2(120, 24);
            deck.alignment = TextAnchor.MiddleRight;
        }
    }

    private void StyleInfoText(Text text, int fontSize, Color color, FontStyle style = FontStyle.Normal)
    {
        if (text == null) return;
        text.font = font;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.raycastTarget = false;
    }

    private void StyleLanes()
    {
        GameObject columnsObject = CreateUIObject("BattlefieldColumns", canvas.transform);
        columnsObject.transform.SetSiblingIndex(1);
        RectTransform columnsRoot = columnsObject.GetComponent<RectTransform>();
        Stretch(columnsRoot);

        for (int lane = 0; lane < 3; lane++)
        {
            Button button = ui.laneButtons != null && lane < ui.laneButtons.Length ? ui.laneButtons[lane] : null;
            RectTransform existingLaneRoot = button != null ? button.transform.parent as RectTransform :
                ui.lanePlayerZones != null && lane < ui.lanePlayerZones.Length && ui.lanePlayerZones[lane] != null
                    ? ui.lanePlayerZones[lane].parent as RectTransform
                    : null;
            if (existingLaneRoot != null)
            {
                Image existing = existingLaneRoot.GetComponent<Image>();
                if (existing != null)
                {
                    existing.color = Color.clear;
                    existing.raycastTarget = false;
                }
            }

            GameObject columnObject = CreateUIObject($"BattleColumn{lane + 1}", columnsRoot);
            RectTransform laneRoot = columnObject.GetComponent<RectTransform>();
            float x = (lane + 1) / 4f;
            laneRoot.anchorMin = new Vector2(x, 0.3f);
            laneRoot.anchorMax = new Vector2(x, 0.75f);
            laneRoot.pivot = new Vector2(0.5f, 0.5f);
            laneRoot.anchoredPosition = Vector2.zero;
            laneRoot.sizeDelta = new Vector2(280, 0);
            laneRoots[lane] = laneRoot;

            Image background = columnObject.AddComponent<Image>();
            background.color = new Color(0.025f, 0.075f, 0.115f, 0.84f);
            background.raycastTarget = false;
            laneBackgrounds[lane] = background;
            EnsureOutline(background, new Color(0.2f, 0.7f, 0.85f, 0.32f));

            Image topAccent = CreateImage(
                $"LaneAccent{lane + 1}",
                laneRoot,
                lane == 1
                    ? new Color(AccentColor.r, AccentColor.g, AccentColor.b, 0.55f)
                    : new Color(0.2f, 0.8f, 0.95f, 0.32f));
            topAccent.rectTransform.anchorMin = new Vector2(0.12f, 1);
            topAccent.rectTransform.anchorMax = new Vector2(0.88f, 1);
            topAccent.rectTransform.anchoredPosition = new Vector2(0, -7);
            topAccent.rectTransform.sizeDelta = new Vector2(0, 2);

            Text label = CreateText(
                $"LaneLabel{lane + 1}",
                laneRoot,
                lane == 0 ? "LEFT  /  01" : lane == 1 ? "CENTER  /  02" : "RIGHT  /  03",
                14,
                TextMuted,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            SetRect(label.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                new Vector2(0, -26), new Vector2(210, 24));
            label.rectTransform.pivot = new Vector2(0.5f, 1);
            laneLabels[lane] = label;

            Image dot = CreateImage($"LaneDot{lane + 1}", laneRoot, TextMuted);
            SetRect(dot.rectTransform, new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-18, -18), new Vector2(8, 8));
            laneDots[lane] = dot;

            Image pulse = CreateImage($"LanePulse{lane + 1}", laneRoot, Color.clear);
            Stretch(pulse.rectTransform);
            pulse.rectTransform.SetAsFirstSibling();
            lanePulses[lane] = pulse;

            Image targetOverlay = CreateImage($"LaneTarget{lane + 1}", laneRoot, Color.clear);
            Stretch(targetOverlay.rectTransform);
            targetOverlay.raycastTarget = false;
            laneTargetOverlays[lane] = targetOverlay;

            StyleZone(ui.lanePlayerZones, lane, new Color(0.08f, 0.42f, 0.54f, 0.025f));
            StyleZone(ui.laneEnemyZones, lane, new Color(0.55f, 0.12f, 0.22f, 0.02f));
            StyleZone(ui.laneOccupiedZones, lane, new Color(0.7f, 0.48f, 0.12f, 0.01f));
            AlignLaneContent(lane, laneRoot);

            if (button != null)
            {
                button.transform.SetParent(laneRoot, false);
                RectTransform buttonRect = button.transform as RectTransform;
                buttonRect.anchorMin = Vector2.zero;
                buttonRect.anchorMax = Vector2.one;
                buttonRect.offsetMin = Vector2.zero;
                buttonRect.offsetMax = Vector2.zero;
                button.transform.SetAsLastSibling();

                Image buttonImage = button.targetGraphic as Image;
                if (buttonImage == null) buttonImage = button.GetComponent<Image>();
                if (buttonImage != null)
                {
                    buttonImage.color = new Color(1f, 1f, 1f, 0.015f);
                    button.targetGraphic = buttonImage;
                }

                button.transition = Selectable.Transition.ColorTint;
                ColorBlock colors = button.colors;
                colors.normalColor = new Color(1f, 1f, 1f, 0.015f);
                colors.highlightedColor = new Color(0.35f, 0.9f, 1f, 0.1f);
                colors.pressedColor = new Color(0.25f, 0.75f, 0.9f, 0.16f);
                colors.selectedColor = colors.highlightedColor;
                colors.disabledColor = new Color(1f, 1f, 1f, 0.005f);
                colors.fadeDuration = 0.08f;
                button.colors = colors;
            }

            Color lanePowerColor = lane == 1 ? new Color(1f, 0.8f, 0.42f) : TextMuted;
            StylePowerText(ui.lanePlayerPowerTexts, lane, lanePowerColor);
            StylePowerText(ui.laneEnemyPowerTexts, lane, lanePowerColor);
        }
    }

    private void StyleZone(Transform[] zones, int lane, Color color)
    {
        if (zones == null || lane >= zones.Length || zones[lane] == null) return;
        Image image = zones[lane].GetComponent<Image>();
        if (image == null) return;
        image.color = color;
        image.raycastTarget = false;
        EnsureOutline(image, new Color(0.22f, 0.7f, 0.8f, 0.16f));
    }

    private void AlignLaneContent(int lane, RectTransform laneRoot)
    {
        ReparentZone(ui.laneEnemyZones, lane, laneRoot, new Vector2(0f, 110f), new Vector2(240f, 168f));
        ReparentZone(ui.lanePlayerZones, lane, laneRoot, new Vector2(0f, -110f), new Vector2(240f, 168f));
        ReparentZone(ui.laneOccupiedZones, lane, laneRoot, Vector2.zero, new Vector2(260f, 390f));
        ReparentPowerText(ui.laneEnemyPowerTexts, lane, laneRoot, true);
        ReparentPowerText(ui.lanePlayerPowerTexts, lane, laneRoot, false);
    }

    private void ReparentZone(
        Transform[] zones,
        int lane,
        RectTransform laneRoot,
        Vector2 position,
        Vector2 size)
    {
        if (zones == null || lane >= zones.Length || zones[lane] == null) return;

        RectTransform rect = zones[lane] as RectTransform;
        if (rect == null) return;

        rect.SetParent(laneRoot, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
    }

    private void ReparentPowerText(Text[] texts, int lane, RectTransform laneRoot, bool top)
    {
        if (texts == null || lane >= texts.Length || texts[lane] == null) return;

        Text text = texts[lane];
        RectTransform rect = text.rectTransform;
        rect.SetParent(laneRoot, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, top ? 1f : 0f);
        rect.pivot = new Vector2(0.5f, top ? 1f : 0f);
        rect.anchoredPosition = new Vector2(0f, top ? -58f : 58f);
        rect.sizeDelta = new Vector2(240f, 24f);
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
    }

    private void StylePowerText(Text[] texts, int lane, Color color)
    {
        if (texts == null || lane >= texts.Length || texts[lane] == null) return;
        texts[lane].font = font;
        texts[lane].color = color;
        texts[lane].fontSize = 14;
        texts[lane].raycastTarget = false;
    }

    private void StyleHandArea()
    {
        if (ui.handContent == null) return;

        RectTransform handArea = ui.handContent as RectTransform;
        if (handArea != null)
        {
            handArea.anchorMin = new Vector2(0, 0);
            handArea.anchorMax = new Vector2(1, 0);
            handArea.pivot = new Vector2(0.5f, 0);
            handArea.anchoredPosition = new Vector2(0, 16);
            handArea.sizeDelta = new Vector2(-80, 214);

            Image background = handArea.GetComponent<Image>();
            if (background != null)
            {
                background.color = new Color(0.018f, 0.05f, 0.085f, 0.92f);
                EnsureOutline(background, new Color(0.2f, 0.75f, 0.9f, 0.26f));
            }
        }

        Text handLabel = CreateText(
            "HandLabel",
            handArea != null ? handArea : canvas.transform,
            "TACTICAL HAND",
            12,
            new Color(0.42f, 0.72f, 0.82f, 0.8f),
            TextAnchor.MiddleLeft,
            FontStyle.Bold);
        SetRect(handLabel.rectTransform, new Vector2(0, 1), new Vector2(0, 1),
            new Vector2(22, -16), new Vector2(180, 22));
        handLabel.rectTransform.pivot = new Vector2(0, 1);
    }

    private void StyleActions()
    {
        if (ui.endTurnButton != null)
        {
            RectTransform rect = ui.endTurnButton.transform as RectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(1, 0);
            rect.pivot = new Vector2(1, 0);
            rect.anchoredPosition = new Vector2(-36, 242);
            rect.sizeDelta = new Vector2(210, 62);
            StyleButton(ui.endTurnButton, "END TURN", AccentColor, 21);
        }

        if (ui.surrenderButton != null)
        {
            RectTransform rect = ui.surrenderButton.transform as RectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(1, 1);
            rect.anchoredPosition = new Vector2(-36, -126);
            rect.sizeDelta = new Vector2(122, 36);
            StyleButton(ui.surrenderButton, "SURRENDER", new Color(0.13f, 0.2f, 0.27f, 0.95f), 13);
        }

        if (ui.returnButton != null)
        {
            RectTransform rect = ui.returnButton.transform as RectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0, -330);
            rect.sizeDelta = new Vector2(220, 58);
            StyleButton(ui.returnButton, "RETURN TO WORLD", PlayerColor, 17);
        }
    }

    private void StyleButton(Button button, string label, Color color, int fontSize)
    {
        Image image = button.targetGraphic as Image;
        if (image == null) image = button.GetComponent<Image>();
        if (image != null)
        {
            image.color = color;
            EnsureOutline(image, new Color(1f, 1f, 1f, 0.18f));
        }

        TMP_Text[] tmpLabels = button.GetComponentsInChildren<TMP_Text>(true);
        foreach (TMP_Text tmp in tmpLabels)
        {
            tmp.text = string.Empty;
            tmp.enabled = false;
            tmp.raycastTarget = false;
        }

        Text legacy = button.GetComponentInChildren<Text>(true);
        if (legacy == null)
        {
            legacy = CreateText(
                "LegacyButtonLabel",
                button.transform,
                label,
                fontSize,
                Color.white,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
        }

        legacy.text = label;
        legacy.font = font;
        legacy.fontSize = fontSize;
        legacy.fontStyle = FontStyle.Bold;
        legacy.color = Color.white;
        legacy.alignment = TextAnchor.MiddleCenter;
        legacy.raycastTarget = false;
        legacy.horizontalOverflow = HorizontalWrapMode.Wrap;
        legacy.verticalOverflow = VerticalWrapMode.Truncate;
        Stretch(legacy.rectTransform);
        legacy.transform.SetAsLastSibling();

        button.transition = Selectable.Transition.ColorTint;
        ColorBlock colors = button.colors;
        colors.normalColor = color;
        colors.highlightedColor = Color.Lerp(color, Color.white, 0.22f);
        colors.pressedColor = Color.Lerp(color, Color.black, 0.22f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(color.r, color.g, color.b, 0.35f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.1f;
        button.colors = colors;
    }

    private void StyleDetailPanel()
    {
        if (ui.detailPanel == null) return;

        RectTransform panel = ui.detailPanel.transform as RectTransform;
        panel.anchorMin = panel.anchorMax = new Vector2(0, 0.5f);
        panel.pivot = new Vector2(0, 0.5f);
        panel.anchoredPosition = new Vector2(30, 12);
        panel.sizeDelta = new Vector2(330, 420);

        Image image = ui.detailPanel.GetComponent<Image>();
        if (image != null)
        {
            image.color = new Color(0.02f, 0.065f, 0.105f, 0.96f);
            image.raycastTarget = false;
            EnsureOutline(image, new Color(0.2f, 0.8f, 0.95f, 0.42f));
        }

        Image headerLine = CreateImage("DetailAccent", panel, new Color(0.2f, 0.85f, 1f, 0.7f));
        headerLine.rectTransform.anchorMin = new Vector2(0.08f, 1);
        headerLine.rectTransform.anchorMax = new Vector2(0.92f, 1);
        headerLine.rectTransform.sizeDelta = new Vector2(0, 2);
        headerLine.rectTransform.anchoredPosition = new Vector2(0, -18);

        StyleDetailText(ui.detailNameText, 23, TextPrimary, FontStyle.Bold,
            new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(280, 36), TextAnchor.MiddleCenter);
        StyleDetailText(ui.detailCostText, 17, AccentColor, FontStyle.Bold,
            new Vector2(1, 1), new Vector2(-28, -38), new Vector2(80, 28), TextAnchor.MiddleRight);
        StyleDetailText(ui.detailStatsText, 17, PlayerColor, FontStyle.Bold,
            new Vector2(0.5f, 1), new Vector2(0, -82), new Vector2(280, 28), TextAnchor.MiddleCenter);
        StyleDetailText(ui.detailDescText, 17, TextPrimary, FontStyle.Normal,
            new Vector2(0.5f, 0.5f), new Vector2(0, -14), new Vector2(286, 230), TextAnchor.MiddleCenter);
    }

    private void StyleDetailText(
        Text text,
        int size,
        Color color,
        FontStyle style,
        Vector2 anchor,
        Vector2 position,
        Vector2 dimensions,
        TextAnchor alignment)
    {
        if (text == null) return;
        text.font = font;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        SetRect(text.rectTransform, anchor, anchor, position, dimensions);
    }

    private void CreateBanner()
    {
        GameObject root = CreateUIObject("TurnBanner", canvas.transform);
        bannerRoot = root.GetComponent<RectTransform>();
        bannerRoot.anchorMin = bannerRoot.anchorMax = new Vector2(0.5f, 0.5f);
        bannerRoot.pivot = new Vector2(0.5f, 0.5f);
        bannerRoot.anchoredPosition = new Vector2(0, 132);
        bannerRoot.sizeDelta = new Vector2(760, 112);
        bannerGroup = root.AddComponent<CanvasGroup>();
        bannerGroup.alpha = 0f;
        bannerGroup.blocksRaycasts = false;

        bannerBackground = root.AddComponent<Image>();
        bannerBackground.color = new Color(0.01f, 0.03f, 0.05f, 0.92f);
        bannerBackground.raycastTarget = false;

        bannerText = CreateText("BannerText", root.transform, string.Empty, 46, TextPrimary,
            TextAnchor.MiddleCenter, FontStyle.Bold);
        Stretch(bannerText.rectTransform);
        Outline outline = bannerText.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.75f);
        outline.effectDistance = new Vector2(2, -2);
    }

    private void CreateEffectsLayer()
    {
        playToastText = CreateText(
            "PlayToast",
            canvas.transform,
            string.Empty,
            16,
            TextPrimary,
            TextAnchor.MiddleCenter,
            FontStyle.Bold);
        SetRect(playToastText.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0),
            new Vector2(0, 238), new Vector2(760, 32));
        playToastText.gameObject.SetActive(false);

        screenFlash = CreateImage("ScreenFlash", canvas.transform, Color.clear);
        Stretch(screenFlash.rectTransform);
        screenFlash.raycastTarget = false;
        screenFlash.transform.SetAsLastSibling();
    }

    private void Subscribe()
    {
        if (battle == null) return;
        battle.PhaseChanged += ApplyBattlePhase;
        battle.CardPlayed += OnCardPlayed;
        battle.MctsCompleted += OnMctsCompleted;
        battle.LaneCombatResolved += OnLaneCombatResolved;
        battle.GameOverMessage += OnGameOver;
    }

    private void Unsubscribe()
    {
        if (battle == null) return;
        battle.PhaseChanged -= ApplyBattlePhase;
        battle.CardPlayed -= OnCardPlayed;
        battle.MctsCompleted -= OnMctsCompleted;
        battle.LaneCombatResolved -= OnLaneCombatResolved;
        battle.GameOverMessage -= OnGameOver;
    }

    private void ApplyBattlePhase(BattlePhase phase)
    {
        if (roundText != null)
            roundText.text = $"ROUND {Mathf.Max(1, battle.roundNumber):00}";
        if (ui.endTurnButton != null)
            ui.endTurnButton.interactable = phase == BattlePhase.PlayerTurn;

        switch (phase)
        {
            case BattlePhase.PlayerTurn:
                SetHint("YOUR TURN", TextPrimary);
                SetAiStatus(
                    string.IsNullOrEmpty(lastMctsStatus)
                        ? "MCTS READY  //  LOCAL SIMULATION"
                        : lastMctsStatus,
                    string.IsNullOrEmpty(lastMctsStatus) ? TextMuted : AccentColor);
                break;
            case BattlePhase.EnemyTurn:
                SetHint("ENEMY TURN", EnemyColor);
                SetAiStatus("MCTS SEARCHING  //  BUILDING TACTICAL PLAN", AccentColor);
                PlayFlash(new Color(EnemyColor.r, EnemyColor.g, EnemyColor.b, 0.09f), 0.22f);
                break;
            case BattlePhase.Resolving:
                SetHint("COMBAT RESOLUTION", AccentColor);
                SetAiStatus(
                    string.IsNullOrEmpty(lastMctsStatus)
                        ? "RESOLVING LANES  //  DAMAGE SEQUENCE"
                        : $"{lastMctsStatus}  //  RESOLVING",
                    AccentColor);
                PlayFlash(new Color(AccentColor.r, AccentColor.g, AccentColor.b, 0.12f), 0.2f);
                break;
            case BattlePhase.GameOver:
                SetHint("BATTLE COMPLETE", TextPrimary);
                if (ui.endTurnButton != null) ui.endTurnButton.interactable = false;
                break;
            default:
                SetHint("TACTICAL GRID", TextMuted);
                break;
        }
    }

    private void OnMctsCompleted(MCTSAI.SearchResult result)
    {
        lastMctsStatus =
            $"MCTS // {result.iterations} ITERATIONS  //  WIN {result.winRate:P0}  //  {result.elapsedMs} MS  //  {result.plan.Count} ACTIONS";
        SetAiStatus(lastMctsStatus, AccentColor);
        ShowToast($"AI PLAN LOCKED  //  {result.plan.Count} ACTIONS", AccentColor);
    }

    private void OnCardPlayed(CardData card, bool isPlayer)
    {
        Color color = isPlayer ? PlayerColor : EnemyColor;
        string prefix = isPlayer ? "PLAY" : "AI";
        ShowToast($"{prefix}  //  {card.cardName}", color);
        if (!isPlayer)
            PlayFlash(new Color(color.r, color.g, color.b, 0.05f), 0.14f);
    }

    private void OnLaneCombatResolved(int lane, int playerPower, int enemyPower)
    {
        if (lane < 0 || lane >= 3) return;

        Image pulse = lanePulses[lane];
        if (pulse != null)
            StartCoroutine(PulseLane(pulse, new Color(AccentColor.r, AccentColor.g, AccentColor.b, 0.24f), 0.35f));

        RectTransform laneRoot = laneRoots[lane];
        if (laneRoot != null)
        {
            Text floating = CreateText(
                "LaneImpact",
                laneRoot,
                $"P {playerPower}  //  E {enemyPower}",
                22,
                AccentColor,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            SetRect(floating.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, 18), new Vector2(260, 42));
            StartCoroutine(FloatAndFade(floating, new Vector2(0, 18), new Vector2(0, 86), 0.65f));
        }

        PlayFlash(new Color(AccentColor.r, AccentColor.g, AccentColor.b, 0.1f), 0.16f);
    }

    private void OnGameOver(BattleOutcome outcome, string message)
    {
        bool victory = outcome == BattleOutcome.PlayerVictory;
        bool draw = outcome == BattleOutcome.Draw;
        Color color = victory ? AccentColor : draw ? TextMuted : EnemyColor;
        string label = victory ? "VICTORY" : draw ? "STALEMATE" : "DEFEAT";
        SetHint(label, color);
        SetAiStatus(
            victory ? "GRID SECURED  //  REWARD AVAILABLE" :
            draw ? "GRID UNSTABLE  //  NO REWARD" :
            "GRID LOST  //  RETURN TO WORLD",
            color);
        ShowBanner(label, color, 3.2f);
        PlayFlash(new Color(color.r, color.g, color.b, victory ? 0.18f : 0.24f), 0.5f);
    }

    private void SetHint(string text, Color color)
    {
        if (phaseText == null) return;
        phaseText.text = text;
        phaseText.color = color;
    }

    private void SetAiStatus(string text, Color color)
    {
        if (aiStatusText == null) return;
        aiStatusText.text = text;
        aiStatusText.color = color;
    }

    private void ShowBanner(string text, Color color, float holdSeconds)
    {
        if (bannerRoot == null) return;
        if (bannerRoutine != null) StopCoroutine(bannerRoutine);
        bannerRoutine = StartCoroutine(BannerRoutine(text, color, holdSeconds));
    }

    private IEnumerator BannerRoutine(string text, Color color, float holdSeconds)
    {
        bannerText.text = text;
        bannerText.color = color;
        bannerBackground.color = new Color(0.01f, 0.03f, 0.05f, 0.94f);
        bannerGroup.alpha = 0f;
        bannerRoot.localScale = Vector3.one * 0.94f;
        bannerRoot.SetAsLastSibling();

        float timer = 0f;
        while (timer < 0.16f)
        {
            timer += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(timer / 0.16f);
            bannerGroup.alpha = t;
            bannerRoot.localScale = Vector3.Lerp(Vector3.one * 0.94f, Vector3.one, t);
            yield return null;
        }

        bannerGroup.alpha = 1f;
        yield return new WaitForSecondsRealtime(holdSeconds);

        timer = 0f;
        while (timer < 0.28f)
        {
            timer += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(timer / 0.28f);
            bannerGroup.alpha = 1f - t;
            yield return null;
        }
        bannerGroup.alpha = 0f;
        bannerRoutine = null;
    }

    private void ShowToast(string text, Color color)
    {
        if (playToastText == null) return;
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        playToastText.text = text;
        playToastText.color = color;
        playToastText.gameObject.SetActive(true);
        toastRoutine = StartCoroutine(ToastRoutine());
    }

    private IEnumerator ToastRoutine()
    {
        playToastText.canvasRenderer.SetAlpha(0f);
        playToastText.CrossFadeAlpha(1f, 0.12f, true);
        yield return new WaitForSecondsRealtime(0.9f);
        playToastText.CrossFadeAlpha(0f, 0.25f, true);
        yield return new WaitForSecondsRealtime(0.28f);
        playToastText.gameObject.SetActive(false);
        toastRoutine = null;
    }

    private IEnumerator PulseLane(Image image, Color color, float duration)
    {
        image.color = color;
        image.transform.localScale = Vector3.one * 1.015f;
        float timer = 0f;
        while (timer < duration)
        {
            timer += Time.unscaledDeltaTime;
            float t = 1f - Mathf.Clamp01(timer / duration);
            Color current = color;
            current.a = color.a * t;
            image.color = current;
            image.transform.localScale = Vector3.Lerp(Vector3.one, Vector3.one * 1.015f, t);
            yield return null;
        }
        image.color = Color.clear;
        image.transform.localScale = Vector3.one;
    }

    private IEnumerator FloatAndFade(Text text, Vector2 from, Vector2 to, float duration)
    {
        RectTransform rect = text.rectTransform;
        Color baseColor = text.color;
        float timer = 0f;
        while (timer < duration)
        {
            timer += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(timer / duration);
            rect.anchoredPosition = Vector2.Lerp(from, to, 1f - Mathf.Pow(1f - t, 2f));
            Color color = baseColor;
            color.a = 1f - t;
            text.color = color;
            yield return null;
        }
        Destroy(text.gameObject);
    }

    private void PlayFlash(Color color, float duration)
    {
        if (screenFlash == null) return;
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(FlashRoutine(color, duration));
    }

    private IEnumerator FlashRoutine(Color color, float duration)
    {
        screenFlash.color = color;
        float timer = 0f;
        while (timer < duration)
        {
            timer += Time.unscaledDeltaTime;
            float t = 1f - Mathf.Clamp01(timer / duration);
            Color current = color;
            current.a = color.a * t;
            screenFlash.color = current;
            yield return null;
        }
        screenFlash.color = Color.clear;
        flashRoutine = null;
    }

    void Update()
    {
        if (scanLine != null)
        {
            float y = Mathf.Lerp(0.17f, 0.84f, Mathf.PingPong(Time.unscaledTime * 0.075f, 1f));
            scanLine.anchorMin = new Vector2(0, y);
            scanLine.anchorMax = new Vector2(1, y);
            scanLine.anchoredPosition = Vector2.zero;
        }

        if (!laneTargetingActive) return;

        float pulse = 0.08f + (Mathf.Sin(Time.unscaledTime * 4f) + 1f) * 0.035f;
        for (int lane = 0; lane < laneTargetOverlays.Length; lane++)
        {
            Image overlay = laneTargetOverlays[lane];
            if (overlay == null || !overlay.gameObject.activeSelf) continue;

            Color color = laneTargetValidity[lane] ? PlayerColor : EnemyColor;
            color.a = laneTargetValidity[lane] ? pulse : 0.025f;
            overlay.color = color;
        }
    }

    private static string DefaultLaneLabel(int lane)
    {
        return lane == 0 ? "LEFT  /  01" : lane == 1 ? "CENTER  /  02" : "RIGHT  /  03";
    }

    private GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private Image CreateImage(string name, Transform parent, Color color)
    {
        GameObject go = CreateUIObject(name, parent);
        Image image = go.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        if (roundedSprite != null)
        {
            image.sprite = roundedSprite;
            image.type = Image.Type.Sliced;
        }
        return image;
    }

    private Text CreateText(
        string name,
        Transform parent,
        string content,
        int fontSize,
        Color color,
        TextAnchor alignment,
        FontStyle style = FontStyle.Normal)
    {
        GameObject go = CreateUIObject(name, parent);
        Text text = go.AddComponent<Text>();
        text.font = font;
        text.text = content;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;

        Shadow shadow = go.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
        shadow.effectDistance = new Vector2(1, -1);
        return text;
    }

    private void SetRect(
        RectTransform rect,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 position,
        Vector2 size)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private void EnsureOutline(Graphic graphic, Color color)
    {
        if (graphic == null) return;
        Outline outline = graphic.GetComponent<Outline>();
        if (outline == null) outline = graphic.gameObject.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = new Vector2(1, -1);
        outline.useGraphicAlpha = true;
    }
}
}
