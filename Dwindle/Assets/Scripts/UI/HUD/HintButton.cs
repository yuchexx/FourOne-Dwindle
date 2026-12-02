using TMPro;
using UnityEngine;
using UnityEngine.UI;

// the hint button: asks before the press that loses the purple stars; a star by its name (struck once lost); Hint guide
public class HintButton : MonoBehaviour
{
    public GameManager game;
    public Button button;
    [Tooltip("Asks before the step past the limit; its buttons call UseAnyway and CloseConfirm. Its Message: {n} the limit, {times} time/times")]
    public GameObject warnPanel;
    [Tooltip("The Hint guide button's text, in the hover drop-down. Its On Click: HintButton > ShowGuide")]
    public TMP_Text guideLabel;
    [Tooltip("Optional: opens the drop-down on hover, like the More menu. It only opens once a hint is used")]
    public HoverReveal hoverPanel;

    string warnText; // its Message as written in the scene

    void Start()
    {
        warnText = MessageOf(warnPanel)?.text;
        game.HintsChanged += Refresh;
        UIPalette.Changed += Refresh;
        MakeGuideIcon();
        MakeStar();
        MakeWarnStars();
        CloseConfirm();
        Refresh();
    }

    void OnDestroy()
    {
        if (game != null) game.HintsChanged -= Refresh;
        UIPalette.Changed -= Refresh;
    }

    // the drop-down's Hint guide button: the guide again
    public void ShowGuide() => game.ShowHintGuide();

    // for the hint guide: what it points at, and the drop-down held open while it points at the Hint guide button
    public RectTransform GuideRect => guideLabel != null ? guideLabel.GetComponentInParent<Button>(true)?.transform as RectTransform : null;
    bool guided; // the guide already showed the drop-down: no opening it again at the first hint
    public void HoldOpen(bool hold) { if (hoverPanel == null) return; if (hold) { hoverPanel.enabled = true; guided = true; } hoverPanel.Hold(hold); if (!hold) Refresh(); } // held open even before the first hint (the guide frames its button); let go: as the stage says

    // the Hint guide button styled as the icon buttons (question icon, name below, IconHover)
    void MakeGuideIcon()
    {
        var b = GuideRect != null ? GuideRect.GetComponent<Button>() : null; // the drop-down is off until hovered: found anyway
        if (b == null) return;
        var hover = b.GetComponent<ButtonHover>(); if (hover != null) Destroy(hover); // the scripts that repaint its background go first
        foreach (var pc in b.GetComponents<PaletteColor>()) pc.enabled = false;
        b.transition = Selectable.Transition.None;
        if (b.targetGraphic != null) b.targetGraphic.color = Color.clear; // it still takes the clicks
        var model = transform.Find("Content/Image") as RectTransform;
        var rt = (RectTransform)new GameObject("Icon", typeof(RectTransform), typeof(Image)).transform;
        rt.SetParent(b.transform, false);
        rt.SetAsFirstSibling();
        if (model != null) { rt.anchorMin = model.anchorMin; rt.anchorMax = model.anchorMax; rt.pivot = model.pivot; rt.anchoredPosition = model.anchoredPosition; rt.sizeDelta = model.sizeDelta; }
        var icon = rt.GetComponent<Image>();
        icon.preserveAspect = true; icon.raycastTarget = false;
        var tex = Resources.Load<Texture2D>("UIIcons/question");
        if (tex != null) icon.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        var lrt = guideLabel.rectTransform; // the name along the bottom, as on the More menu's buttons
        lrt.anchorMin = new Vector2(0f, 0f); lrt.anchorMax = new Vector2(1f, 0f); lrt.pivot = new Vector2(0.5f, 0f);
        lrt.anchoredPosition = new Vector2(0f, 4f); lrt.sizeDelta = new Vector2(0f, 33f);
        var name = transform.Find("Content")?.GetComponentInChildren<TMP_Text>(true);
        if (name != null) { guideLabel.font = name.font; guideLabel.fontSize = name.fontSize; guideLabel.fontStyle = name.fontStyle; }
        guideLabel.alignment = TextAlignmentOptions.Center;
        guideLabel.enableAutoSizing = false;
        guideLabel.textWrappingMode = TextWrappingModes.NoWrap; guideLabel.overflowMode = TextOverflowModes.Overflow; // one line, even if a bit wider than the button
        guideLabel.color = UIPalette.Current.text;
        if (b.GetComponent<IconHover>() == null) b.gameObject.AddComponent<IconHover>(); // after the icon and name: it finds them
    }


    void Update()
    {
        bool can = game.HintAvailable;
        if (button.interactable != can) button.interactable = can;
    }

    // the button's On Click: the press that gives up the purple stars is asked first
    public void Press()
    {
        if (game.AnswerPressCostsPurple && warnPanel != null) Open(warnPanel, warnText);
        else game.UseHint();
    }

    // the check's Use hint button
    public void UseAnyway()
    {
        var use = askUse;
        askUse = askCancel = null;
        if (warnPanel != null) warnPanel.SetActive(false);
        if (use != null) use(); // asked mid-press: it goes on
        else game.UseHint(true);
    }

    // its Cancel (and closing it)
    public void CloseConfirm()
    {
        var cancel = askCancel;
        askUse = askCancel = null;
        if (warnPanel != null) warnPanel.SetActive(false);
        cancel?.Invoke();
    }

    // asked by a press already going (its step turned out new): use or cancel goes back to it
    System.Action askUse, askCancel;
    public void Ask(System.Action use, System.Action cancel)
    {
        if (warnPanel == null) { use(); return; }
        askUse = use; askCancel = cancel;
        Open(warnPanel, warnText);
    }

    // the check shown, its Message with this level's limit in it (kept through its palette recoloring)
    void Open(GameObject panel, string template)
    {
        panel.SetActive(true);
        var t = MessageOf(panel);
        if (t == null || template == null) return;
        int n = game.HintLimit;
        var s = n > 0 ? template.Replace("{n}", n.ToString()).Replace("{times}", n == 1 ? "time" : "times")
            : "<color=#7C83F7>Any hint on this level</color> gives up the theme color.\nYour stars on this attempt won't take it."; // a level whose limit is 0
        if (t.TryGetComponent(out PaletteTextColor ptc)) ptc.SetSource(s);
        else t.text = s;
    }

    static TMP_Text MessageOf(GameObject panel)
    {
        if (panel == null) return null;
        foreach (var t in panel.GetComponentsInChildren<TMP_Text>(true)) if (t.name == "Message") return t;
        return null;
    }

    // ---- the stars: one beside the button's name, three in the check (copies of the level cards' star) ----

    Graphic star;            // beside "Hints": the theme's star color, sparkling; struck through once the purple is lost
    Image strike;            // the stroke across it, in the button's color
    readonly System.Collections.Generic.List<Graphic> warnStars = new(), plainStars = new(); // the check: sparkling, then plain
    Image warnArrow;
     [System.NonSerialized] public float starSize = 18f, warnStarSize = 36f, warnStarsY = 78f;

    void MakeStar()
    {
        var row = transform.Find("Content/NameRow") as RectTransform; // "Hints", laid out in a row
        float size = starSize;
        var label = row != null ? row.GetComponentInChildren<TMP_Text>(true) : null;
        if (label != null) size = label.fontSize * 0.72f; // as tall as the capital letters of "Hints"
        star = CopyStar(row, size);
        if (star == null) return;
        var le = star.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = le.minWidth = le.preferredHeight = size;
        strike = UIBuilder.NewImage("Strike", star.transform, UIPalette.Current.hudText);
        strike.raycastTarget = false;
        var srt = strike.rectTransform;
        srt.anchorMin = srt.anchorMax = srt.pivot = new Vector2(0.5f, 0.5f);
        srt.sizeDelta = new Vector2(size * 1.35f, Mathf.Max(2f, size * 0.14f));
        srt.localEulerAngles = new Vector3(0f, 0f, 45f); // a / across it
    }

    // the check's star row: sparkling stars, an arrow, plain ones
    void MakeWarnStars()
    {
        if (warnPanel == null) return;
        float step = warnStarSize * 1.2f, gap = warnStarSize * 1.5f; // star to star; the arrow's room between the rows
        for (int i = 0; i < 6; i++)
        {
            var s = CopyStar(warnPanel.transform, warnStarSize);
            if (s == null) return;
            int k = i % 3; float side = i < 3 ? -1f : 1f;
            s.rectTransform.anchoredPosition = new Vector2(side * (gap / 2f + step / 2f + (i < 3 ? 2 - k : k) * step), warnStarsY);
            (i < 3 ? warnStars : plainStars).Add(s);
        }
        var tex = Resources.Load<Texture2D>("UIIcons/nextpage");
        warnArrow = UIBuilder.NewImage("Arrow", warnPanel.transform, UIPalette.Current.text);
        warnArrow.raycastTarget = false;
        warnArrow.preserveAspect = true;
        if (tex != null) warnArrow.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        var art = warnArrow.rectTransform;
        art.anchorMin = art.anchorMax = art.pivot = new Vector2(0.5f, 0.5f);
        art.sizeDelta = Vector2.one * warnStarSize * 0.7f;
        art.anchoredPosition = new Vector2(0f, warnStarsY);
    }

    Graphic CopyStar(Transform parent, float size)
    {
        var model = game.StarModel;
        if (model == null || parent == null) return null;
        var g = Instantiate(model, parent);
        g.name = "Star";
        g.raycastTarget = false;
        foreach (var s in g.GetComponents<StarSparkle>()) Destroy(s); // added fresh below
        var rt = g.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.localScale = Vector3.one; rt.localEulerAngles = Vector3.zero;
        rt.sizeDelta = Vector2.one * size;
        g.gameObject.SetActive(true);
        if (g is StarGraphic sg) sg.outlineColor = Color.clear;
        return g;
    }

    int shownStage;
    void Refresh()
    {
        int stage = game.HintStage;
        bool reached = stage >= 1 && shownStage == 0 && !guided; // the first hint just came: the drop-down opens once, like a hover (not right after the guide)
        shownStage = stage;
        if (hoverPanel != null)
        {
            hoverPanel.enabled = stage >= 1; // nothing in it before the first hint
            if (reached) hoverPanel.Open();
        }
        var purple = UIPalette.Current.purpleStar;
        bool lost = game.PurpleLost;
        if (star != null)
        {
            star.color = UIPalette.Current.accent; // the theme's accent, still
            StarSparkle.Set(star, false);
            strike.color = UIPalette.Current.hudText; // the button's own color (its icon and name at rest)
            strike.gameObject.SetActive(lost);
        }
        foreach (var s in warnStars) if (s != null) { s.color = purple; StarSparkle.Set(s, true); }
        foreach (var s in plainStars) if (s != null) { s.color = UIPalette.Current.star; StarSparkle.Set(s, false); }
        if (warnArrow != null) warnArrow.color = UIPalette.Current.text;
    }
}
