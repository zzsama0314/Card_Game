namespace Game.Progress
{
using Game.World;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class StoryDirector : MonoBehaviour
{
    private static readonly Color PanelColor = new Color(0.018f, 0.055f, 0.09f, 0.97f);
    private static readonly Color TextPrimary = new Color(0.9f, 0.96f, 1f, 1f);
    private static readonly Color TextMuted = new Color(0.5f, 0.68f, 0.78f, 1f);
    private static readonly Color MiraColor = new Color(0.25f, 0.85f, 1f, 1f);
    private static readonly Color LanColor = new Color(1f, 0.38f, 0.38f, 1f);
    private static readonly Color ArchivistColor = new Color(1f, 0.72f, 0.24f, 1f);
    private static readonly Color SystemColor = new Color(0.45f, 0.9f, 0.65f, 1f);

    public static StoryDirector Instance { get; private set; }
    public bool IsPlaying { get; private set; }

    private Canvas canvas;
    private CanvasGroup canvasGroup;
    private Image blocker;
    private RectTransform panelRoot;
    private Text speakerText;
    private Text dialogueText;
    private Text progressText;
    private Text hintText;
    private Text portraitGlyph;
    private Image portrait;
    private GameObject choiceRoot;
    private Button[] choiceButtons;
    private Text[] choiceLabels;
    private Font font;
    private Sprite roundedSprite;
    private StorySequence activeSequence;
    private Action<int> choiceCallback;
    private Action completeCallback;
    private Coroutine playRoutine;
    private bool advanceRequested;
    private bool choicesVisible;
    private int selectedChoice = -1;
    private float cachedTimeScale = 1f;
    private ClickToMove playerMovement;
    private bool movementWasEnabled;

    private const float CharactersPerSecond = 34f;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        BuildUI();
    }

    void Start()
    {
        StartCoroutine(OpeningRoutine());
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
        if (Time.timeScale == 0f)
            Time.timeScale = cachedTimeScale > 0f ? cachedTimeScale : 1f;
    }

    void Update()
    {
        if (!IsPlaying || choicesVisible) return;

        if (Input.GetKeyDown(KeyCode.Space) ||
            Input.GetKeyDown(KeyCode.Return) ||
            Input.GetMouseButtonDown(0))
        {
            advanceRequested = true;
        }
    }

    public bool Play(
        StorySequence sequence,
        Action<int> onChoice = null,
        Action onComplete = null)
    {
        if (sequence == null || IsPlaying) return false;

        activeSequence = sequence;
        choiceCallback = onChoice;
        completeCallback = onComplete;
        playRoutine = StartCoroutine(PlayRoutine());
        return true;
    }

    private IEnumerator OpeningRoutine()
    {
        yield return new WaitForSecondsRealtime(0.7f);
        if (IsPlaying) yield break;

        CollectionManager collection = CollectionManager.Instance;
        if (collection != null &&
            collection.HasStoryFlag(StoryFlags.BattleWon) &&
            !collection.HasStoryFlag(StoryFlags.AftermathSeen))
        {
            Play(StoryContent.Get(StoryContent.AftermathId), null, () =>
            {
                collection.SetStoryFlag(StoryFlags.AftermathSeen);
            });
            yield break;
        }

        if (collection != null &&
            collection.HasStoryFlag(StoryFlags.BattleLost) &&
            !collection.HasStoryFlag(StoryFlags.DefeatEchoSeen))
        {
            Play(StoryContent.Get(StoryContent.DefeatEchoId), null, () =>
            {
                collection.SetStoryFlag(StoryFlags.DefeatEchoSeen);
            });
            yield break;
        }

        if (collection != null && !collection.HasStoryFlag(StoryFlags.PrologueSeen))
        {
            Play(StoryContent.Get(StoryContent.PrologueId), null, () =>
            {
                collection.SetStoryFlag(StoryFlags.PrologueSeen);
            });
        }
    }

    private IEnumerator PlayRoutine()
    {
        IsPlaying = true;
        BeginModal();
        yield return FadeCanvas(1f, 0.2f);

        int chosenChoice = -1;
        for (int i = 0; i < activeSequence.lines.Count; i++)
            yield return ShowLineRoutine(activeSequence.lines[i], i);

        if (activeSequence.choices.Count > 0)
        {
            ShowChoices(activeSequence.choices);
            while (selectedChoice < 0)
                yield return null;

            chosenChoice = selectedChoice;
            HideChoices();
        }

        yield return FadeCanvas(0f, 0.16f);
        EndModal();
        IsPlaying = false;
        playRoutine = null;

        if (chosenChoice >= 0)
            choiceCallback?.Invoke(chosenChoice);
        completeCallback?.Invoke();

        activeSequence = null;
        choiceCallback = null;
        completeCallback = null;
    }

    private IEnumerator ShowLineRoutine(StoryLine line, int index)
    {
        speakerText.text = line.speaker;
        speakerText.color = SpeakerColor(line.speaker);
        portrait.color = new Color(
            speakerText.color.r,
            speakerText.color.g,
            speakerText.color.b,
            0.22f);
        portraitGlyph.text = string.IsNullOrEmpty(line.speaker)
            ? "?"
            : line.speaker.Substring(0, 1);
        portraitGlyph.color = speakerText.color;
        progressText.text = $"{index + 1:00} / {activeSequence.lines.Count:00}";
        dialogueText.text = string.Empty;
        hintText.text = "SPACE / CLICK";
        hintText.gameObject.SetActive(true);
        advanceRequested = false;

        float revealTimer = 0f;
        int visibleCharacters = 0;
        while (visibleCharacters < line.text.Length)
        {
            if (ConsumeAdvanceRequest())
            {
                visibleCharacters = line.text.Length;
                break;
            }

            revealTimer += Time.unscaledDeltaTime * CharactersPerSecond;
            int nextVisible = Mathf.Min(line.text.Length, Mathf.FloorToInt(revealTimer));
            if (nextVisible != visibleCharacters)
            {
                visibleCharacters = nextVisible;
                dialogueText.text = line.text.Substring(0, visibleCharacters);
            }
            yield return null;
        }

        dialogueText.text = line.text;
        advanceRequested = false;
        yield return new WaitForSecondsRealtime(0.08f);

        while (!ConsumeAdvanceRequest())
            yield return null;
    }

    private void ShowChoices(List<StoryChoice> choices)
    {
        choicesVisible = true;
        hintText.text = "选择回应";
        choiceRoot.SetActive(true);
        choiceRoot.transform.SetAsLastSibling();

        for (int i = 0; i < choiceButtons.Length; i++)
        {
            bool visible = i < choices.Count;
            choiceButtons[i].gameObject.SetActive(visible);
            if (!visible) continue;

            choiceLabels[i].text = choices[i].text;
            int capturedIndex = i;
            choiceButtons[i].onClick.RemoveAllListeners();
            choiceButtons[i].onClick.AddListener(() => Choose(capturedIndex));
        }

        selectedChoice = -1;
    }

    private void HideChoices()
    {
        choicesVisible = false;
        for (int i = 0; i < choiceButtons.Length; i++)
            choiceButtons[i].gameObject.SetActive(false);
        choiceRoot.SetActive(false);
    }

    private void Choose(int index)
    {
        if (!choicesVisible) return;
        selectedChoice = index;
    }

    private bool ConsumeAdvanceRequest()
    {
        if (!advanceRequested) return false;
        advanceRequested = false;
        return true;
    }

    private void BeginModal()
    {
        cachedTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        playerMovement = FindObjectOfType<ClickToMove>();
        if (playerMovement != null)
        {
            movementWasEnabled = playerMovement.enabled;
            playerMovement.enabled = false;
        }

        canvas.enabled = true;
        canvasGroup.blocksRaycasts = true;
        canvasGroup.interactable = true;
        blocker.gameObject.SetActive(true);
        panelRoot.gameObject.SetActive(true);
        choiceRoot.SetActive(false);
        choicesVisible = false;
        selectedChoice = -1;
        advanceRequested = false;
    }

    private void EndModal()
    {
        HideChoices();
        blocker.gameObject.SetActive(false);
        panelRoot.gameObject.SetActive(false);
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;
        canvasGroup.alpha = 0f;
        canvas.enabled = false;

        if (playerMovement != null)
            playerMovement.enabled = movementWasEnabled;
        Time.timeScale = cachedTimeScale;
    }

    private IEnumerator FadeCanvas(float target, float duration)
    {
        float start = canvasGroup.alpha;
        float timer = 0f;
        while (timer < duration)
        {
            timer += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(start, target, Mathf.Clamp01(timer / duration));
            yield return null;
        }
        canvasGroup.alpha = target;
    }

    private Color SpeakerColor(string speaker)
    {
        switch (speaker)
        {
            case "弥拉": return MiraColor;
            case "岚": return LanColor;
            case "拾忆者": return ArchivistColor;
            case "系统": return SystemColor;
            default: return TextPrimary;
        }
    }

    private void BuildUI()
    {
        canvas = GetComponent<Canvas>();
        if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;

        CanvasScaler scaler = GetComponent<CanvasScaler>();
        if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        if (GetComponent<GraphicRaycaster>() == null)
            gameObject.AddComponent<GraphicRaycaster>();
        if (EventSystem.current == null)
        {
            GameObject eventSystem = new GameObject(
                "StoryEventSystem",
                typeof(EventSystem),
                typeof(StandaloneInputModule));
            DontDestroyOnLoad(eventSystem);
        }

        canvasGroup = gameObject.GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;

        Text[] existingTexts = FindObjectsOfType<Text>(true);
        font = existingTexts
            .Select(text => text.font)
            .FirstOrDefault(candidate => candidate != null);
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        Image[] existingImages = FindObjectsOfType<Image>(true);
        roundedSprite = existingImages
            .Select(image => image.sprite)
            .FirstOrDefault(sprite => sprite != null);

        blocker = CreateImage("StoryBlocker", transform, new Color(0.005f, 0.012f, 0.02f, 0.68f));
        Stretch(blocker.rectTransform);
        blocker.raycastTarget = true;

        GameObject panelObject = CreateUIObject("DialoguePanel", transform);
        panelRoot = panelObject.GetComponent<RectTransform>();
        panelRoot.anchorMin = panelRoot.anchorMax = new Vector2(0.5f, 0f);
        panelRoot.pivot = new Vector2(0.5f, 0f);
        panelRoot.anchoredPosition = new Vector2(0, 38);
        panelRoot.sizeDelta = new Vector2(1500, 286);

        Image panel = panelObject.AddComponent<Image>();
        panel.color = PanelColor;
        panel.raycastTarget = true;
        if (roundedSprite != null)
        {
            panel.sprite = roundedSprite;
            panel.type = Image.Type.Sliced;
        }
        EnsureOutline(panel, new Color(0.22f, 0.82f, 1f, 0.42f));

        Image accent = CreateImage("TopAccent", panelRoot, new Color(0.3f, 0.9f, 1f, 0.8f));
        accent.rectTransform.anchorMin = new Vector2(0.025f, 1);
        accent.rectTransform.anchorMax = new Vector2(0.975f, 1);
        accent.rectTransform.anchoredPosition = new Vector2(0, -7);
        accent.rectTransform.sizeDelta = new Vector2(0, 2);

        Text chapter = CreateText(
            "MemoryFeed",
            panelRoot,
            "MEMORY FEED  //  CH.01  RESIDUAL PROTOCOL",
            12,
            TextMuted,
            TextAnchor.MiddleLeft,
            FontStyle.Bold);
        SetRect(chapter.rectTransform, new Vector2(0, 1), new Vector2(0, 1),
            new Vector2(28, -18), new Vector2(520, 24));
        chapter.rectTransform.pivot = new Vector2(0, 1);

        portrait = CreateImage("Portrait", panelRoot, MiraColor);
        SetRect(portrait.rectTransform, new Vector2(0, 1), new Vector2(0, 1),
            new Vector2(32, -58), new Vector2(98, 98));
        portrait.rectTransform.pivot = new Vector2(0, 1);
        EnsureOutline(portrait, new Color(0.4f, 0.9f, 1f, 0.3f));

        portraitGlyph = CreateText(
            "PortraitGlyph",
            portrait.transform,
            "弥",
            38,
            MiraColor,
            TextAnchor.MiddleCenter,
            FontStyle.Bold);
        Stretch(portraitGlyph.rectTransform);

        speakerText = CreateText(
            "Speaker",
            panelRoot,
            "弥拉",
            22,
            MiraColor,
            TextAnchor.MiddleLeft,
            FontStyle.Bold);
        SetRect(speakerText.rectTransform, new Vector2(0, 1), new Vector2(0, 1),
            new Vector2(152, -42), new Vector2(420, 34));
        speakerText.rectTransform.pivot = new Vector2(0, 1);

        progressText = CreateText(
            "Progress",
            panelRoot,
            "01 / 06",
            12,
            TextMuted,
            TextAnchor.MiddleRight);
        progressText.rectTransform.anchorMin = progressText.rectTransform.anchorMax = new Vector2(1, 1);
        progressText.rectTransform.pivot = new Vector2(1, 1);
        progressText.rectTransform.anchoredPosition = new Vector2(-28, -18);
        progressText.rectTransform.sizeDelta = new Vector2(180, 24);

        dialogueText = CreateText(
            "Dialogue",
            panelRoot,
            string.Empty,
            22,
            TextPrimary,
            TextAnchor.UpperLeft);
        SetRect(dialogueText.rectTransform, new Vector2(0, 1), new Vector2(0, 1),
            new Vector2(152, -84), new Vector2(1300, 150));
        dialogueText.rectTransform.pivot = new Vector2(0, 1);
        dialogueText.horizontalOverflow = HorizontalWrapMode.Wrap;
        dialogueText.verticalOverflow = VerticalWrapMode.Overflow;

        hintText = CreateText(
            "Hint",
            panelRoot,
            "SPACE / CLICK",
            12,
            TextMuted,
            TextAnchor.MiddleRight);
        hintText.rectTransform.anchorMin = hintText.rectTransform.anchorMax = new Vector2(1, 0);
        hintText.rectTransform.pivot = new Vector2(1, 0);
        hintText.rectTransform.anchoredPosition = new Vector2(-28, 18);
        hintText.rectTransform.sizeDelta = new Vector2(220, 22);

        choiceRoot = CreateUIObject("Choices", panelRoot);
        RectTransform choicesRect = choiceRoot.GetComponent<RectTransform>();
        choicesRect.anchorMin = choicesRect.anchorMax = new Vector2(0.5f, 0);
        choicesRect.pivot = new Vector2(0.5f, 0);
        choicesRect.anchoredPosition = new Vector2(0, 18);
        choicesRect.sizeDelta = new Vector2(1160, 58);

        HorizontalLayoutGroup layout = choiceRoot.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 18;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;
        layout.childControlWidth = true;
        layout.childControlHeight = true;

        choiceButtons = new Button[3];
        choiceLabels = new Text[3];
        for (int i = 0; i < choiceButtons.Length; i++)
            CreateChoiceButton(i);

        choiceRoot.SetActive(false);
        panelRoot.gameObject.SetActive(false);
        blocker.gameObject.SetActive(false);
        canvas.enabled = false;
    }

    private void CreateChoiceButton(int index)
    {
        GameObject buttonObject = CreateUIObject($"Choice{index + 1}", choiceRoot.transform);
        Image image = buttonObject.AddComponent<Image>();
        image.color = new Color(0.04f, 0.16f, 0.22f, 0.96f);
        if (roundedSprite != null)
        {
            image.sprite = roundedSprite;
            image.type = Image.Type.Sliced;
        }

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = image.color;
        colors.highlightedColor = new Color(0.08f, 0.34f, 0.44f, 1f);
        colors.pressedColor = new Color(0.03f, 0.12f, 0.18f, 1f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        Text label = CreateText(
            "Label",
            buttonObject.transform,
            $"CHOICE {index + 1}",
            17,
            TextPrimary,
            TextAnchor.MiddleCenter,
            FontStyle.Bold);
        Stretch(label.rectTransform);

        choiceButtons[index] = button;
        choiceLabels[index] = label;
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
        return image;
    }

    private Text CreateText(
        string name,
        Transform parent,
        string content,
        int size,
        Color color,
        TextAnchor alignment,
        FontStyle style = FontStyle.Normal)
    {
        GameObject go = CreateUIObject(name, parent);
        Text text = go.AddComponent<Text>();
        text.font = font;
        text.text = content;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;

        Shadow shadow = go.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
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
        Outline outline = graphic.GetComponent<Outline>();
        if (outline == null) outline = graphic.gameObject.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = new Vector2(1, -1);
        outline.useGraphicAlpha = true;
    }
}

public static class StoryBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureStoryDirector()
    {
        if (SceneManager.GetActiveScene().name != "SampleScene") return;
        if (UnityEngine.Object.FindObjectOfType<StoryDirector>() != null) return;

        new GameObject("StoryDirector", typeof(RectTransform), typeof(StoryDirector));
    }
}
}
