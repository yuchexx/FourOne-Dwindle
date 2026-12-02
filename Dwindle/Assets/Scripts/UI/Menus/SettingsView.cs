using TMPro;
using UnityEngine;
using UnityEngine.UI;

// the Settings pop-up
public class SettingsView : MonoBehaviour
{
    public GameObject panel;
    [Header("Placing tiles: one button per choice (the chosen one in the palette's Accent, the others in Button)")]
    public Button clickButton;
    public Button dragButton;
    public Button bothButton;
    [Header("Switches")]
    public Toggle undoAnimationToggle;
    public Toggle undoByStepToggle; // undo goes back to the last arrow question first
    public Toggle showBreaksToggle; // hovering a placement crosses out the tiles it would break
    [Header("Sound: 0 to 1 sliders")]
    public Slider musicSlider;
    public Slider effectsSlider;
    public Toggle unlockAllToggle;
    public Toggle compactSupplyToggle; // the supply shows only this level's tiles (and the +)
    public Toggle showTutorialsToggle;
    public Toggle hintRewindToggle; // a hint that goes back plays the rewind (off: snaps back)
    [Header("Reset progress: the button opens the confirm pop-up; its buttons call ConfirmReset and CloseResetConfirm")]
    public Button resetProgressButton;
    public GameObject resetConfirmPanel;
    public GameManager game;
    public LevelSelectView levelSelect; // its locks change with Unlock all

    [System.Serializable]
    public class Tab
    {
        public Button button;
        public GameObject page;
        public TMP_Text label;   // optional: Text when chosen, MutedText otherwise (the button itself is then left alone)
        public GameObject marker; // optional: the bar beside the chosen tab
    }
    [Header("Tabs: each button shows its page; opens on the first. without a label the chosen button is filled Accent, the others see-through")]
    public Tab[] tabs = new Tab[0];

    void OnEnable()
    {
        UIPalette.Changed += RefreshTheme;
    }

    void OnDisable()
    {
        UIPalette.Changed -= RefreshTheme;
    }
    void Start()
    {
        for (int i = 0; i < tabs.Length; i++)
        {
            int k = i;
            if (tabs[i].button != null) tabs[i].button.onClick.AddListener(() => ShowTab(k));
        }
        Choice(clickButton, Session.Placement.Click);
        Choice(dragButton, Session.Placement.Drag);
        Choice(bothButton, Session.Placement.Both);
        undoAnimationToggle.onValueChanged.AddListener(on => game.AnimateUndo = on);
        if (undoByStepToggle != null) undoByStepToggle.onValueChanged.AddListener(on => game.UndoByStep = on);
        if (showBreaksToggle != null) showBreaksToggle.onValueChanged.AddListener(on => game.ShowBreaks = on);
        FlatSlider(musicSlider); FlatSlider(effectsSlider); // the look of the switches: flat track, white rectangle knob
        // listened to only after that: changing a slider's range fires its change event, which would save its leftover scene value as the volume
        if (musicSlider != null) { musicSlider.SetValueWithoutNotify(Session.musicVolume * SliderScale); musicSlider.onValueChanged.AddListener(v => Session.musicVolume = v / SliderScale); }
        if (effectsSlider != null) { effectsSlider.SetValueWithoutNotify(Session.effectsVolume * SliderScale); effectsSlider.onValueChanged.AddListener(v => Session.effectsVolume = v / SliderScale); }
        if (!Session.DevTools) HideRow(unlockAllToggle.transform); // Unlock all: the editor only
        unlockAllToggle.onValueChanged.AddListener(on =>
        {
            game.UnlockAll = on;
            if (levelSelect != null) levelSelect.Refresh();
        });
        if (compactSupplyToggle != null) compactSupplyToggle.onValueChanged.AddListener(on => game.CompactSupply = on);
        if (showTutorialsToggle != null) showTutorialsToggle.onValueChanged.AddListener(on => game.ShowTutorials = on);
        if (hintRewindToggle != null) hintRewindToggle.onValueChanged.AddListener(on => Session.showHintRewind = on);
        if (resetProgressButton != null) resetProgressButton.onClick.AddListener(() => { if (resetConfirmPanel != null) resetConfirmPanel.SetActive(true); });
        CloseResetConfirm();
    }

    // a volume slider in the switches' look: a flat track (button color) and fill (theme color), no rounded ends,
    // thinner than the white rectangle knob that sits on it
    [Header("Sound sliders' look")]
    [Tooltip("The track's height as a share of the knob's")]
    [Range(0.1f, 1f)] public float sliderTrack = 0.4f;
    [Tooltip("The knob's height (the slider is this tall)")] [Min(8f)] public float sliderKnob = 30f;
    [Tooltip("The knob's width: a white rectangle")] [Min(2f)] public float sliderKnobWidth = 12f;
    [Tooltip("The slider's length (it grows to the left; its right end stays put)")] [Min(40f)] public float sliderLength = 320f;
    void FlatSlider(Slider s)
    {
        if (s == null) return;
        var rt = (RectTransform)s.transform;
        float rightEnd = rt.anchoredPosition.x + rt.sizeDelta.x * (1f - rt.pivot.x); // kept: it grows to the left
        rt.sizeDelta = new Vector2(sliderLength, sliderKnob); // Slider Length long, as tall as the knob
        rt.anchoredPosition = new Vector2(rightEnd - sliderLength * (1f - rt.pivot.x), rt.anchoredPosition.y);
        float inset = sliderKnob * (1f - sliderTrack) / 2f;
        static void FullHeight(RectTransform r) { r.anchorMin = new Vector2(r.anchorMin.x, 0f); r.anchorMax = new Vector2(r.anchorMax.x, 1f); } // Unity's slider starts them at the middle half
        void Flat(RectTransform r) // the track and fill: no sprite (square ends), thinner than the knob
        {
            if (r == null) return;
            var img = r.GetComponent<Image>();
            if (img != null) { img.sprite = null; img.type = Image.Type.Simple; }
        }
        var bg = s.transform.Find("Background") as RectTransform;
        if (bg != null) { FullHeight(bg); bg.offsetMin = new Vector2(bg.offsetMin.x, inset); bg.offsetMax = new Vector2(bg.offsetMax.x, -inset); Flat(bg); }
        if (s.fillRect != null)
        {
            var area = s.fillRect.parent as RectTransform;
            if (area != null) { FullHeight(area); area.offsetMin = new Vector2(area.offsetMin.x, inset); area.offsetMax = new Vector2(area.offsetMax.x, -inset); }
            Flat(s.fillRect);
        }
        if (s.handleRect != null)
        {
            var h = s.handleRect.GetComponent<Image>();
            if (h != null)
            {
                foreach (var pc in h.GetComponents<PaletteColor>()) pc.enabled = false; // white, as the switch knob
                h.color = Color.white;
                h.sprite = null; h.type = Image.Type.Simple; h.preserveAspect = false; // a plain rectangle, no rounded ends
            }
            s.handleRect.sizeDelta = new Vector2(sliderKnobWidth, 0f); // Slider Knob Width wide, the slider's height tall
            // the knob travels from end to end (its centre half a knob in from each), the fill stopping at its centre
            float half = sliderKnobWidth / 2f;
            if (s.handleRect.parent is RectTransform slide) { slide.offsetMin = new Vector2(half, slide.offsetMin.y); slide.offsetMax = new Vector2(-half, slide.offsetMax.y); }
        }
        if (bg != null) { bg.offsetMin = new Vector2(0f, bg.offsetMin.y); bg.offsetMax = new Vector2(0f, bg.offsetMax.y); } // the track: the whole width
        if (s.fillRect != null && s.fillRect.parent is RectTransform fillArea)
        {
            float half = sliderKnobWidth / 2f;
            fillArea.offsetMin = new Vector2(half, fillArea.offsetMin.y); fillArea.offsetMax = new Vector2(-half, fillArea.offsetMax.y);
            s.fillRect.offsetMin = new Vector2(-half, s.fillRect.offsetMin.y); // from the track's left end (no pale tip before it)
            s.fillRect.offsetMax = new Vector2(0f, s.fillRect.offsetMax.y); // to the knob's centre
        }
        // it moves in steps: whole numbers 0 to Slider Steps, the volume being value / Slider Steps
        if (SliderSteps > 0)
        {
            float at = Mathf.InverseLerp(s.minValue, s.maxValue, s.value); // where it was (0 to 1)
            s.minValue = 0f; s.maxValue = SliderSteps; s.wholeNumbers = true;
            s.SetValueWithoutNotify(Mathf.Round(at * SliderSteps));
        }
    }
    [Tooltip("A volume slider moves in steps of this much (0.1 = every 10%; 0 = smoothly)")]
    [Range(0f, 0.5f)] public float sliderStep = 0.1f;
    int SliderSteps => sliderStep > 0f ? Mathf.Max(1, Mathf.RoundToInt(1f / sliderStep)) : 0;
    float SliderScale => SliderSteps > 0 ? SliderSteps : 1f; // the slider's value = the volume times this

    // a row taken off its page (its "...Row" object, else the page's child holding it); the rows under it move up
    // into its place (a layout group on the page does that itself)
    void HideRow(Transform t)
    {
        Transform page = null;
        foreach (var tab in tabs) if (tab.page != null && t.IsChildOf(tab.page.transform)) page = tab.page.transform;
        Transform row = t;
        while (row.parent != null && row.parent != page && !row.name.EndsWith("Row")) row = row.parent;
        if (!(row is RectTransform rrt) || row.parent == null) { t.gameObject.SetActive(false); return; }
        float y = rrt.anchoredPosition.y, next = float.NegativeInfinity;
        foreach (Transform s in row.parent)
            if (s != row && s.gameObject.activeSelf && s is RectTransform srt && srt.anchoredPosition.y < y - 1f) next = Mathf.Max(next, srt.anchoredPosition.y);
        row.gameObject.SetActive(false);
        if (row.parent.GetComponent<LayoutGroup>() != null || float.IsNegativeInfinity(next)) return;
        float shift = y - next; // one row's step
        foreach (Transform s in row.parent)
            if (s != row && s is RectTransform srt && srt.anchoredPosition.y < y - 1f) srt.anchoredPosition += new Vector2(0f, shift);
    }

    // the confirm pop-up's Reset button: everything resets and it's back to the start screen
    public void ConfirmReset()
    {
        CloseResetConfirm();
        game.ResetProgress();
        Close();
    }

    // the confirm pop-up's Cancel button
    public void CloseResetConfirm()
    {
        if (resetConfirmPanel != null) resetConfirmPanel.SetActive(false);
    }

    void Choice(Button b, Session.Placement p)
    {
        if (b == null) return;
        b.onClick.AddListener(() => { Session.placement = p; ShowPlacement(); });
    }

    // the chosen way is highlighted
    void ShowPlacement()
    {
        void Mark(Button b, Session.Placement p) { if (b != null && b.targetGraphic != null) { b.targetGraphic.color = Session.placement == p ? UIPalette.Current.accent : UIPalette.Current.button;
            foreach (var label in b.GetComponentsInChildren<TMP_Text>(true)) label.color = Session.placement == p ? UIPalette.Current.accentText : UIPalette.Current.text; } }
        Mark(clickButton, Session.Placement.Click);
        Mark(dragButton, Session.Placement.Drag);
        Mark(bothButton, Session.Placement.Both);
    }

    public void Open()
    {
        undoAnimationToggle.SetIsOnWithoutNotify(game.AnimateUndo);
        if (undoByStepToggle != null) undoByStepToggle.SetIsOnWithoutNotify(game.UndoByStep);
        if (showBreaksToggle != null) showBreaksToggle.SetIsOnWithoutNotify(game.ShowBreaks);
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(Session.musicVolume * SliderScale);
        if (effectsSlider != null) effectsSlider.SetValueWithoutNotify(Session.effectsVolume * SliderScale);
        unlockAllToggle.SetIsOnWithoutNotify(game.UnlockAll);
        if (compactSupplyToggle != null) compactSupplyToggle.SetIsOnWithoutNotify(game.CompactSupply);
        if (showTutorialsToggle != null) showTutorialsToggle.SetIsOnWithoutNotify(game.ShowTutorials);
        if (hintRewindToggle != null) hintRewindToggle.SetIsOnWithoutNotify(Session.showHintRewind);
        ShowPlacement();
        CloseResetConfirm();
        panel.SetActive(true);
        ShowTab(0); // after the panel is on, so nothing recolors the tabs after it
    }
    private int currentTabIndex = 0;
    // the chosen tab's page shows, the others hide
    // for the tutorial: the tab whose page holds this control
    public void ShowPageOf(Component c)
    {
        if (c == null) return;
        for (int k = 0; k < tabs.Length; k++)
            if (tabs[k].page != null && c.transform.IsChildOf(tabs[k].page.transform)) { ShowTab(k); return; }
    }

    void ShowTab(int i)
    {
        currentTabIndex = i;
        themeDirty = true; // repaint after the page labels finish enabling
        for (int k = 0; k < tabs.Length; k++)
        {
            if (tabs[k].page != null)
                tabs[k].page.SetActive(k == i);

            var p = UIPalette.Current;

            if (tabs[k].marker != null)
                tabs[k].marker.SetActive(k == i);

            if (tabs[k].label != null)
                tabs[k].label.color = k == i ? p.text : p.mutedText;
            else if (tabs[k].button != null &&
                     tabs[k].button.targetGraphic != null)
                tabs[k].button.targetGraphic.color =
                    k == i ? p.accent : Color.clear;
            if (tabs[k].label == null && tabs[k].button != null)
                foreach (var label in tabs[k].button.GetComponentsInChildren<TMP_Text>(true))
                    label.color = k == i ? p.accentText : p.text;
        }
    }
    public void Close()
    {
        CloseResetConfirm();
        panel.SetActive(false);
        Session.SaveNow(); // the volume sliders
    }

    bool themeDirty;
    void LateUpdate()
    {
        if (!themeDirty) return;
        RefreshThemeNow();
        themeDirty = false;
    }

    void RefreshTheme() => themeDirty = true;

    void RefreshThemeNow()
    {
        if (panel == null || !panel.activeInHierarchy) return;
        if (currentTabIndex >= 0 && currentTabIndex < tabs.Length && tabs[currentTabIndex].page != null)
        {
            // refresh older page labels while leaving theme controls to their own view
            var page = tabs[currentTabIndex].page;
            if (page.GetComponent<ThemePageView>() == null)
                foreach (var label in page.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (label.TryGetComponent(out PaletteColor binding)) binding.Apply();
                    else label.color = UIPalette.Current.text;
                }
        }
        ShowPlacement();
        ShowTab(currentTabIndex);
    }
}
