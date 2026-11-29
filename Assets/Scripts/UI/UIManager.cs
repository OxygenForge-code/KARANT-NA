using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    Canvas canvas;
    Font font;

    Text objectiveText;
    Text subtitleText;
    Text promptText;
    Text hintText;
    Text noteText;
    Text deathText;
    Text winText;
    Text titleSub;

    Image batteryFill;
    Image staminaFill;
    Image bloodOverlay;
    Image fadeOverlay;
    Image crosshair;

    GameObject hudRoot;
    GameObject titlePanel;
    GameObject pausePanel;
    GameObject deathPanel;
    GameObject winPanel;
    GameObject notePanel;
    GameObject mobileRoot;

    CanvasGroup hudGroup;

    float subtitleTimer;
    float noteCooldown;
    float bloodAlpha;
    float flickerAlpha;
    float hudPulse;

    static readonly Color Pale = new Color(0.82f, 0.85f, 0.86f);
    static readonly Color Dim = new Color(0.55f, 0.58f, 0.6f);
    static readonly Color Blood = new Color(0.55f, 0.03f, 0.03f);

    public static UIManager Create()
    {
        GameObject go = new GameObject("UI");
        UIManager ui = go.AddComponent<UIManager>();
        ui.Build();
        return ui;
    }

    RectTransform Node(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Stretch(RectTransform rt, float left, float right, float bottom, float top)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    Image Panel(Transform parent, Color color, string name = "Panel")
    {
        RectTransform rt = Node(name, parent);
        Stretch(rt, 0f, 0f, 0f, 0f);
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    Text Label(Transform parent, string content, int size, TextAnchor anchor, Color color)
    {
        RectTransform rt = Node("Text", parent);
        Text t = rt.gameObject.AddComponent<Text>();
        t.font = font;
        t.text = content;
        t.fontSize = size;
        t.alignment = anchor;
        t.color = color;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        Shadow sh = rt.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
        sh.effectDistance = new Vector2(1.5f, -1.5f);
        return t;
    }

    Button MakeButton(Transform parent, string label, Vector2 size, Vector2 pos, UnityEngine.Events.UnityAction action)
    {
        RectTransform rt = Node("Button", parent);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = new Color(0.06f, 0.07f, 0.08f, 0.92f);
        Button b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        ColorBlock cb = b.colors;
        cb.normalColor = new Color(0.9f, 0.92f, 0.95f);
        cb.highlightedColor = new Color(1f, 0.75f, 0.7f);
        cb.pressedColor = new Color(1f, 0.5f, 0.45f);
        b.colors = cb;
        b.onClick.AddListener(action);

        RectTransform lt = Node("Label", rt);
        Stretch(lt, 0f, 0f, 0f, 0f);
        Text t = lt.gameObject.AddComponent<Text>();
        t.font = font;
        t.text = label;
        t.fontSize = 26;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = Pale;
        t.raycastTarget = false;
        return b;
    }

    void Build()
    {
        font = Resources.Load<Font>("Fonts/DejaVuSans");
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        GameObject canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Transform root = canvas.transform;

        // ---- HUD ----
        hudRoot = Node("HUD", root).gameObject;
        RectTransform hudRt = (RectTransform)hudRoot.transform;
        hudRt.anchorMin = Vector2.zero;
        hudRt.anchorMax = Vector2.one;
        hudRt.offsetMin = Vector2.zero;
        hudRt.offsetMax = Vector2.zero;
        hudGroup = hudRoot.AddComponent<CanvasGroup>();

        RectTransform crossRt = Node("Crosshair", hudRoot.transform);
        crossRt.anchorMin = crossRt.anchorMax = new Vector2(0.5f, 0.5f);
        crossRt.sizeDelta = new Vector2(6f, 6f);
        crosshair = crossRt.gameObject.AddComponent<Image>();
        crosshair.color = new Color(1f, 1f, 1f, 0.45f);
        crosshair.raycastTarget = false;

        objectiveText = Label(hudRoot.transform, "", 24, TextAnchor.UpperLeft, Pale);
        RectTransform ort = (RectTransform)objectiveText.transform;
        ort.anchorMin = new Vector2(0f, 1f);
        ort.anchorMax = new Vector2(0f, 1f);
        ort.pivot = new Vector2(0f, 1f);
        ort.anchoredPosition = new Vector2(48f, -44f);
        ort.sizeDelta = new Vector2(900f, 90f);

        hintText = Label(hudRoot.transform, "", 20, TextAnchor.UpperRight, Dim);
        RectTransform hrt = (RectTransform)hintText.transform;
        hrt.anchorMin = new Vector2(1f, 1f);
        hrt.anchorMax = new Vector2(1f, 1f);
        hrt.pivot = new Vector2(1f, 1f);
        hrt.anchoredPosition = new Vector2(-48f, -44f);
        hrt.sizeDelta = new Vector2(520f, 80f);

        // bars
        batteryFill = MakeBar(hudRoot.transform, new Vector2(48f, 56f), new Color(0.45f, 0.8f, 1f));
        staminaFill = MakeBar(hudRoot.transform, new Vector2(48f, 100f), new Color(0.65f, 0.9f, 0.6f));

        promptText = Label(hudRoot.transform, "", 26, TextAnchor.MiddleCenter, Pale);
        RectTransform prt = (RectTransform)promptText.transform;
        prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0f);
        prt.pivot = new Vector2(0.5f, 0f);
        prt.anchoredPosition = new Vector2(0f, 190f);
        prt.sizeDelta = new Vector2(1200f, 50f);

        subtitleText = Label(hudRoot.transform, "", 28, TextAnchor.MiddleCenter, new Color(0.88f, 0.86f, 0.8f));
        RectTransform srt = (RectTransform)subtitleText.transform;
        srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0f);
        srt.pivot = new Vector2(0.5f, 0f);
        srt.anchoredPosition = new Vector2(0f, 110f);
        srt.sizeDelta = new Vector2(1300f, 70f);

        bloodOverlay = Panel(root, new Color(0.35f, 0f, 0f, 0f), "BloodOverlay");
        fadeOverlay = Panel(root, new Color(0f, 0f, 0f, 0f), "FadeOverlay");

        BuildTitle(root);
        BuildPause(root);
        BuildDeath(root);
        BuildWin(root);
        BuildNote(root);

        hudRoot.SetActive(false);
        fadeOverlay.transform.SetAsLastSibling();
    }

    Image MakeBar(Transform parent, Vector2 pos, Color fillColor)
    {
        RectTransform bg = Node("BarBg", parent);
        bg.anchorMin = bg.anchorMax = new Vector2(0f, 0f);
        bg.pivot = new Vector2(0f, 0f);
        bg.anchoredPosition = pos;
        bg.sizeDelta = new Vector2(260f, 12f);
        Image bgImg = bg.gameObject.AddComponent<Image>();
        bgImg.color = new Color(0f, 0f, 0f, 0.55f);
        bgImg.raycastTarget = false;

        RectTransform fill = Node("Fill", bg);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.offsetMin = new Vector2(2f, 2f);
        fill.offsetMax = new Vector2(-2f, -2f);
        Image img = fill.gameObject.AddComponent<Image>();
        img.color = fillColor;
        img.type = Image.Type.Filled;
        img.fillMethod = Image.FillMethod.Horizontal;
        img.fillAmount = 1f;
        img.raycastTarget = false;
        return img;
    }

    void BuildTitle(Transform root)
    {
        titlePanel = Node("Title", root).gameObject;
        Panel(titlePanel.transform, new Color(0f, 0f, 0f, 0.92f));

        Text t = Label(titlePanel.transform, "KARANTİNA", 110, TextAnchor.MiddleCenter, new Color(0.85f, 0.12f, 0.1f));
        RectTransform rt = (RectTransform)t.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.62f);
        rt.sizeDelta = new Vector2(1400f, 200f);
        rt.anchoredPosition = Vector2.zero;

        titleSub = Label(titlePanel.transform, "terk edilmiş bir akıl hastanesinde hayatta kal", 28, TextAnchor.MiddleCenter, Dim);
        RectTransform st = (RectTransform)titleSub.transform;
        st.anchorMin = st.anchorMax = new Vector2(0.5f, 0.5f);
        st.sizeDelta = new Vector2(1200f, 60f);
        st.anchoredPosition = new Vector2(0f, 30f);

        Text info = Label(titlePanel.transform,
            "WASD — hareket      FARE — bakış      SHIFT — koş      CTRL — çömel\nE — etkileşim      F — el feneri      ESC — duraklat\n\n3 sigorta bul, elektriği ver, çıkış kapısından kaç.\nO şey seni duyuyor.",
            22, TextAnchor.MiddleCenter, new Color(0.62f, 0.65f, 0.67f));
        RectTransform ir = (RectTransform)info.transform;
        ir.anchorMin = ir.anchorMax = new Vector2(0.5f, 0.5f);
        ir.sizeDelta = new Vector2(1200f, 260f);
        ir.anchoredPosition = new Vector2(0f, -190f);

        MakeButton(titlePanel.transform, "BAŞLA", new Vector2(320f, 64f), new Vector2(0f, -400f), GameManager.I.StartGame);
    }

    void BuildPause(Transform root)
    {
        pausePanel = Node("Pause", root).gameObject;
        Panel(pausePanel.transform, new Color(0f, 0f, 0f, 0.86f));
        Text t = Label(pausePanel.transform, "DURAKLATILDI", 64, TextAnchor.MiddleCenter, Pale);
        RectTransform rt = (RectTransform)t.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.65f);
        rt.sizeDelta = new Vector2(900f, 120f);
        rt.anchoredPosition = Vector2.zero;

        MakeButton(pausePanel.transform, "DEVAM", new Vector2(320f, 60f), new Vector2(0f, -40f), GameManager.I.Resume);
        MakeButton(pausePanel.transform, "YENİDEN BAŞLAT", new Vector2(320f, 60f), new Vector2(0f, -120f), GameManager.I.Restart);
        MakeButton(pausePanel.transform, "ÇIKIŞ", new Vector2(320f, 60f), new Vector2(0f, -200f), GameManager.I.Quit);
        pausePanel.SetActive(false);
    }

    void BuildDeath(Transform root)
    {
        deathPanel = Node("Death", root).gameObject;
        Panel(deathPanel.transform, new Color(0.12f, 0f, 0f, 0.9f));
        deathText = Label(deathPanel.transform, "ÖLDÜN", 110, TextAnchor.MiddleCenter, new Color(0.7f, 0.06f, 0.05f));
        RectTransform rt = (RectTransform)deathText.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.6f);
        rt.sizeDelta = new Vector2(1400f, 200f);
        rt.anchoredPosition = Vector2.zero;

        MakeButton(deathPanel.transform, "TEKRAR DENE", new Vector2(320f, 62f), new Vector2(0f, -140f), GameManager.I.Restart);
        MakeButton(deathPanel.transform, "ÇIKIŞ", new Vector2(320f, 62f), new Vector2(0f, -220f), GameManager.I.Quit);
        deathPanel.SetActive(false);
    }

    void BuildWin(Transform root)
    {
        winPanel = Node("Win", root).gameObject;
        Panel(winPanel.transform, new Color(0f, 0.02f, 0.01f, 0.92f));
        winText = Label(winPanel.transform, "KAÇTIN", 110, TextAnchor.MiddleCenter, new Color(0.5f, 0.85f, 0.6f));
        RectTransform rt = (RectTransform)winText.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.6f);
        rt.sizeDelta = new Vector2(1400f, 200f);
        rt.anchoredPosition = Vector2.zero;

        Text sub = Label(winPanel.transform, "", 26, TextAnchor.MiddleCenter, Dim);
        RectTransform st = (RectTransform)sub.transform;
        st.anchorMin = st.anchorMax = new Vector2(0.5f, 0.45f);
        st.sizeDelta = new Vector2(1200f, 100f);
        st.anchoredPosition = Vector2.zero;
        sub.name = "Sub";

        MakeButton(winPanel.transform, "TEKRAR OYNA", new Vector2(320f, 62f), new Vector2(0f, -160f), GameManager.I.Restart);
        MakeButton(winPanel.transform, "ÇIKIŞ", new Vector2(320f, 62f), new Vector2(0f, -240f), GameManager.I.Quit);
        winPanel.SetActive(false);
    }

    void BuildNote(Transform root)
    {
        notePanel = Node("Note", root).gameObject;
        Panel(notePanel.transform, new Color(0f, 0f, 0f, 0.82f));

        RectTransform paper = Node("Paper", notePanel.transform);
        paper.anchorMin = paper.anchorMax = new Vector2(0.5f, 0.5f);
        paper.sizeDelta = new Vector2(900f, 560f);
        paper.anchoredPosition = Vector2.zero;
        Image p = paper.gameObject.AddComponent<Image>();
        p.color = new Color(0.84f, 0.81f, 0.72f, 0.97f);
        p.raycastTarget = false;

        noteText = Label(paper, "", 24, TextAnchor.UpperLeft, new Color(0.16f, 0.14f, 0.12f));
        RectTransform nt = (RectTransform)noteText.transform;
        Stretch(nt, 60f, 60f, 90f, 60f);
        Shadow sh = noteText.GetComponent<Shadow>();
        if (sh != null) sh.enabled = false;

        Text hint = Label(paper, "[E] kapat", 20, TextAnchor.LowerRight, new Color(0.35f, 0.33f, 0.3f));
        RectTransform ht = (RectTransform)hint.transform;
        ht.anchorMin = new Vector2(1f, 0f);
        ht.anchorMax = new Vector2(1f, 0f);
        ht.pivot = new Vector2(1f, 0f);
        ht.anchoredPosition = new Vector2(-40f, 26f);
        ht.sizeDelta = new Vector2(300f, 40f);

        notePanel.SetActive(false);
    }

    public void SetObjective(string text)
    {
        if (objectiveText != null) objectiveText.text = text;
    }

    public void SetHint(string text)
    {
        if (hintText != null) hintText.text = text;
    }

    public void SetPrompt(string text)
    {
        if (promptText != null) promptText.text = text ?? "";
    }

    public void SetBattery(float value01)
    {
        if (batteryFill == null) return;
        batteryFill.fillAmount = Mathf.Clamp01(value01);
        batteryFill.color = value01 < 0.2f ? new Color(1f, 0.45f, 0.35f) : new Color(0.45f, 0.8f, 1f);
    }

    public void SetStamina(float value01)
    {
        if (staminaFill == null) return;
        staminaFill.fillAmount = Mathf.Clamp01(value01);
        staminaFill.color = value01 < 0.25f ? new Color(1f, 0.6f, 0.4f) : new Color(0.65f, 0.9f, 0.6f);
    }

    public void ShowSubtitle(string text, float duration)
    {
        if (subtitleText == null) return;
        subtitleText.text = text;
        subtitleTimer = duration;
    }

    public void FlashDamage(float amount)
    {
        bloodAlpha = Mathf.Min(0.85f, bloodAlpha + amount);
    }

    public void FlickerHud()
    {
        flickerAlpha = 1f;
    }

    public void ShowHud(bool show)
    {
        if (hudRoot != null) hudRoot.SetActive(show);
    }

    public void ShowTitle(bool show)
    {
        if (titlePanel != null) titlePanel.SetActive(show);
    }

    public void ShowPause(bool show)
    {
        if (pausePanel != null) pausePanel.SetActive(show);
    }

    public void ShowDeath(string reason)
    {
        if (deathPanel == null) return;
        deathPanel.SetActive(true);
        if (deathText != null)
            deathText.text = reason == "stalker" ? "SENİ BULDU" : "ÖLDÜN";
    }

    public void ShowWin(float seconds)
    {
        if (winPanel == null) return;
        winPanel.SetActive(true);
        Transform sub = winPanel.transform.Find("Panel/Sub");
        Text t = sub != null ? sub.GetComponent<Text>() : null;
        if (t == null)
        {
            Text[] texts = winPanel.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
                if (texts[i].text == "" || texts[i].name == "Sub") { t = texts[i]; break; }
        }
        if (t != null)
            t.text = "Kaçtın. " + Mathf.FloorToInt(seconds / 60f) + " dk " + Mathf.FloorToInt(seconds % 60f) + " sn sürdü.";
    }

    public bool NoteOpen { get { return notePanel != null && notePanel.activeSelf; } }

    public void ShowNote(string text)
    {
        if (notePanel == null) return;
        notePanel.SetActive(true);
        if (noteText != null) noteText.text = text;
        noteCooldown = 0.35f;
    }

    public void HideNote()
    {
        if (notePanel != null) notePanel.SetActive(false);
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;

        if (subtitleTimer > 0f)
        {
            subtitleTimer -= dt;
            if (subtitleText != null)
            {
                Color c = subtitleText.color;
                c.a = Mathf.Clamp01(subtitleTimer);
                subtitleText.color = c;
            }
        }
        else if (subtitleText != null && subtitleText.text.Length > 0)
        {
            subtitleText.text = "";
        }

        if (notePanel != null && notePanel.activeSelf)
        {
            noteCooldown -= dt;
            if (noteCooldown <= 0f && (Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0) || MobileInput.InteractPressed))
            {
                MobileInput.InteractPressed = false;
                HideNote();
            }
        }

        bloodAlpha = Mathf.Max(0f, bloodAlpha - dt * 0.6f);
        if (bloodOverlay != null)
            bloodOverlay.color = new Color(0.35f, 0f, 0f, bloodAlpha * 0.75f);

        flickerAlpha = Mathf.Max(0f, flickerAlpha - dt * 2.5f);
        if (hudGroup != null)
            hudGroup.alpha = 1f - flickerAlpha * 0.75f;

        if (hudRoot != null && hudRoot.activeSelf && GameManager.I != null && GameManager.I.Player != null)
        {
            PlayerStats s = GameManager.I.Player.Stats;
            if (s != null)
            {
                SetBattery(s.Battery / s.MaxBattery);
                SetStamina(s.Stamina / s.MaxStamina);
            }

            string p = GameManager.I.Player.Focus != null ? GameManager.I.Player.Focus.Prompt : null;
            SetPrompt(p);

            hudPulse += dt;
            if (crosshair != null)
            {
                float a = 0.35f + Mathf.Sin(hudPulse * 3f) * 0.08f;
                crosshair.color = new Color(1f, 1f, 1f, p != null ? 0.9f : a);
            }
        }
    }

    public void FadeIn(float duration)
    {
        if (fadeOverlay == null) return;
        fadeOverlay.color = new Color(0f, 0f, 0f, 1f);
        fadeOverlay.gameObject.AddComponent<FadeToZero>().Setup(fadeOverlay, duration);
    }
}

public class FadeToZero : MonoBehaviour
{
    Image img;
    float duration;
    float t;

    public void Setup(Image image, float d)
    {
        img = image;
        duration = Mathf.Max(0.01f, d);
    }

    void Update()
    {
        t += Time.unscaledDeltaTime;
        float a = Mathf.Clamp01(1f - t / duration);
        img.color = new Color(0f, 0f, 0f, a);
        if (a <= 0f) Destroy(this);
    }
}
