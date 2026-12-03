using TMPro;
using UnityEngine;
using UnityEngine.UI;

// the title screen, the Levels page, the rules and Settings pop-ups, and the Leave and End screens
public class MenuView : MonoBehaviour
{
    [Header("Screens")]
    public GameObject startScreen; // the title screen: Start, Levels, Rules, Settings
    public GameObject levelsScreen;
    public GameObject gameScreen;
    public GameObject rulesPopup;

    [Header("Title screen")]
    [Tooltip("The Start button's text: Start, or Continue: Level N once a level is done")]
    public TMP_Text startLabel;
    public LevelSelectView levelSelect;
    public SettingsView settings;

    [Header("In a level")]
    public LeaveDialog leaveDialog;
    public EndWindow endWindow;

    [Header("Rules pages")]
    public GameObject[] rulesPages;
    [SerializeField] RulesTab[] rulesTabs = System.Array.Empty<RulesTab>();
    public Button previousRulesButton;
    public Button nextRulesButton;
    public TMP_Text rulesPageIndicator;

    [System.Serializable]
    sealed class RulesTab
    {
        public Button button;
        public int firstPage;
        public int pageCount = 1;
        public GameObject subTabs;
        public float selectedWidth;
        [System.NonSerialized] public float normalWidth;
        [System.NonSerialized] public Vector2 normalSubTabsPosition;
    }

    int currentRulesPage;

    HomeWall homeWall;
    bool closing;
    public bool HeadingHome => closing; // the wall is building back over a level or the ending (AudioManager starts the menu music)

    // the mosaic walls (the Level complete screen makes its own pile): the Levels page's strips along the
    // bottom and in the top right, the Leave screen's four corners, the Rules window down its right side
    void BuildWalls()
    {
        homeWall = startScreen.GetComponent<HomeWall>();
        if (homeWall == null) homeWall = startScreen.AddComponent<HomeWall>();
        if (levelsScreen != null)
        {
            var s = WallPatch.Make(levelsScreen.transform, "WallStrip"); s.edge = WallPatch.Edge.Bottom; s.seed = 5;
            var u = WallPatch.Make(levelsScreen.transform, "WallStripTop"); u.span = 0.5f; u.fromRight = true; u.seed = 6;
            u.moveFrom = new[] { new Vector2Int(10, 1) }; u.moveTo = new[] { new Vector3(11f, -0.5f, 0.71f) }; // the square by the title: up, half off the top edge, a bit smaller than the half square under the page numbers
        }
        if (leaveDialog != null && leaveDialog.panel != null)
            foreach (var (top, right) in new[] { (true, false), (true, true), (false, false), (false, true) }) // the same pattern, mirrored
            {
                var c = WallPatch.Make(leaveDialog.panel.transform, "WallCorner"); c.edge = WallPatch.Edge.Corner; c.rows = 4; c.plain = true; c.offEdge = 0.3f; c.seed = 21; c.fromRight = right; c.fromBottom = !top;
                c.gameObject.AddComponent<RectMask2D>(); // cut at the window's edges
            }
        if (endWindow != null) endWindow.covered = () => { if (leaveDialog != null && leaveDialog.panel.activeSelf) leaveDialog.Close(); }; // End level: the Leave screen goes once the Level complete screen covers it
        if (rulesPopup != null) { var box = rulesPopup.transform.Find("RulesPanel"); SideWall.Make(box != null ? box : rulesPopup.transform, 48f, 1f); }
    }

    void Awake()
    {
        BuildWalls();
        foreach (var tab in rulesTabs)
        {
            if (tab.selectedWidth > 0f)
                tab.normalWidth = ((RectTransform)tab.button.transform).sizeDelta.x;
            if (tab.subTabs != null)
                tab.normalSubTabsPosition = ((RectTransform)tab.subTabs.transform).anchoredPosition;
            tab.button.onClick.AddListener(() => ShowRulesPage(tab.firstPage));
            // the same hover as the Settings tabs and other buttons (lighter under the mouse), sub-tabs too
            AddHover(tab.button);
            if (tab.subTabs != null) foreach (var b in tab.subTabs.GetComponentsInChildren<Button>(true)) AddHover(b);
        }
        FillTabGaps();
    }

    // the gaps between the Rules tabs take clicks (and do nothing), so a click between two tabs doesn't land on what's
    // behind them and close Rules: one see-through button behind the whole tab column
    void FillTabGaps()
    {
        if (rulesTabs.Length == 0 || rulesTabs[0].button == null) return;
        var parent = (RectTransform)rulesTabs[0].button.transform.parent;
        bool any = false; Vector2 min = default, max = default;
        var corners = new Vector3[4];
        foreach (var tab in rulesTabs)
        {
            if (tab.button == null || tab.button.transform.parent != parent) continue;
            ((RectTransform)tab.button.transform).GetWorldCorners(corners);
            foreach (var c in corners)
            {
                Vector2 p = parent.InverseTransformPoint(c);
                min = any ? Vector2.Min(min, p) : p; max = any ? Vector2.Max(max, p) : p; any = true;
            }
        }
        if (!any) return;
        var filler = UIBuilder.NewImage("TabGaps", parent, Color.clear);
        filler.raycastTarget = true;
        var rt = filler.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = max - min;
        rt.localPosition = (min + max) / 2f;
        int first = int.MaxValue; foreach (var tab in rulesTabs) if (tab.button != null && tab.button.transform.parent == parent) first = Mathf.Min(first, tab.button.transform.GetSiblingIndex());
        rt.SetSiblingIndex(first); // behind the tabs
        var b = filler.gameObject.AddComponent<Button>(); // takes the click, does nothing
        b.transition = Selectable.Transition.None;
        b.navigation = new Navigation { mode = Navigation.Mode.None };
    }

    static void AddHover(Button b) { if (b != null && b.GetComponent<ButtonHover>() == null) b.gameObject.AddComponent<ButtonHover>(); }

    // the Rules pages' fixed dark greys (the cards, the demos' panels and roads): the theme in them like the panels. each
    // image's own color is kept the first time, so a later theme change tints it again from there; palette-colored
    // and colorful images (objects, rings, gold) are left alone
    readonly System.Collections.Generic.Dictionary<Graphic, Color> darkSource = new();

    // the pictures drawn in the scene (the Scoring cards): their fixed tile, road and door greys, as in a level
    static readonly (Color c, RulesDemoUI.Look look)[] SceneLooks =
    {
        (new Color32(0xC1, 0xC4, 0xCC, 255), RulesDemoUI.Look.Square), (new Color32(0xDB, 0xDD, 0xE2, 255), RulesDemoUI.Look.Square),
        (new Color32(0x28, 0x2D, 0x3A, 255), RulesDemoUI.Look.Road), (new Color32(0x2E, 0x32, 0x3C, 255), RulesDemoUI.Look.Road),
        (new Color32(0x9E, 0xA3, 0xAD, 255), RulesDemoUI.Look.Door),
    };
    static RulesDemoUI.Look? SceneLook(Color c)
    {
        foreach (var (k, look) in SceneLooks)
            if (Mathf.Abs(c.r - k.r) < 0.01f && Mathf.Abs(c.g - k.g) < 0.01f && Mathf.Abs(c.b - k.b) < 0.01f) return look;
        return null;
    }
    void TintDarks(GameObject page)
    {
        foreach (var g in page.GetComponentsInChildren<Graphic>(true))
        {
            if (!(g is TMP_Text) && !RulesDemoUI.Looks.ContainsKey(g) && !darkSource.ContainsKey(g) && SceneLook(g.color) is RulesDemoUI.Look seen) RulesDemoUI.Looks[g] = seen; // the Scoring cards' tiles, roads, doors
            if (RulesDemoUI.Looks.TryGetValue(g, out var look)) { var lc = RulesDemoUI.Of(look); lc.a = g.color.a; g.color = lc; continue; } // demo parts: the level's colors
            if (g is TMP_Text || g.GetComponent<PaletteColor>() != null || g.GetComponent<Button>() != null) continue; // tabs and buttons are colored elsewhere
            if (!darkSource.TryGetValue(g, out var own))
            {
                own = g.color;
                float max = Mathf.Max(own.r, Mathf.Max(own.g, own.b)), min = Mathf.Min(own.r, Mathf.Min(own.g, own.b));
                bool darkGrey = own.a > 0.5f && max < 0.4f && max - min < 0.1f;
                darkSource[g] = darkGrey ? own : new Color(0, 0, 0, -1); // alpha -1: not one of them
                if (!darkGrey) continue;
            }
            if (own.a < 0f) continue;
            Color.RGBToHSV(own, out _, out _, out float v);
            var c = UIPalette.Layered(own, v >= 0.26f ? UIPalette.Current.rulesPanels : UIPalette.Current.rulesRoads); c.a = own.a; // the Rules panels / roads colors
            g.color = c;
        }
    }

    // the Rules pages' yellow text (the page titles, the Scoring points): in the theme color lightened instead. each text's
    // yellow parts are found once (as written in the scene), so a later theme change recolors them again
    static readonly Color RulesYellow = new Color(0.96f, 0.77f, 0.33f); // #F5C454
    readonly System.Collections.Generic.Dictionary<TMP_Text, string> yellowSource = new();
    readonly System.Collections.Generic.HashSet<TMP_Text> yellowColor = new();
    void YellowToContrast(TMP_Text t)
    {
        if (!yellowSource.ContainsKey(t))
        {
            yellowSource[t] = t.text.IndexOf("F5C454", System.StringComparison.OrdinalIgnoreCase) >= 0 ? t.text : null;
            var c = t.color;
            if (Mathf.Abs(c.r - RulesYellow.r) < 0.03f && Mathf.Abs(c.g - RulesYellow.g) < 0.03f && Mathf.Abs(c.b - RulesYellow.b) < 0.03f) yellowColor.Add(t);
        }
        var p = UIPalette.Current; bool lightVersion = UIPalette.LightVersion; // the light color version: its own Rules colors
        var tutorial = lightVersion ? p.RulesHighlight : p.themeTint; // Light: the Rules highlight; Dark: the theme color lightened
        if (yellowColor.Contains(t)) t.color = lightVersion ? p.LightTurn(p.rulesHeadingsLight) : p.text; // the headings (whole yellow texts): white, as the other screen titles
        if (yellowSource[t] != null) t.text = System.Text.RegularExpressions.Regex.Replace(yellowSource[t], "#F5C454", "#" + ColorUtility.ToHtmlStringRGB(tutorial), System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    }

    // the title screen. startText: the Start button's text
    // wall: the wall builds back over the screen, landing last on Start (Level complete's Home, the ending's Home)
    // covered: runs as the screens switch (under the whole wall)
    public void ShowStart(string startText = null, bool wall = false, System.Action covered = null)
    {
        if (startLabel != null && startText != null) startLabel.text = startText;
        void Switch() { CloseOverlays(); covered?.Invoke(); ShowStartNow(); } // the end window stays up under the wall till it's whole
        if (!wall) { Switch(); return; }
        Transition(true, Switch);
    }

    void ShowStartNow()
    {
        startScreen.SetActive(true);
        if (levelsScreen != null) levelsScreen.SetActive(false);
        gameScreen.SetActive(false);
    }

    // the mosaic wall between screens: from the title screen it breaks open into the level (Start); from a level or the
    // ending it builds up over it (switchNow runs once it's whole) and the title screen is under it (toHome)
    void Transition(bool toHome, System.Action switchNow)
    {
        if (closing) return; // one at a time (its blocker stops clicks meanwhile)
        bool fromHome = startScreen.activeSelf, fromOther = gameScreen.activeSelf || (levelsScreen != null && levelsScreen.activeSelf);
        if (homeWall == null || (!fromHome && !fromOther)) { switchNow(); return; } // the first screen: no transition
        if (fromHome && toHome) { switchNow(); return; } // already there
        var canvas = startScreen.GetComponentInParent<Canvas>(true);
        if (fromHome) { StartCoroutine(homeWall.Play(canvas, null, false)); switchNow(); return; }
        closing = true;
        StartCoroutine(homeWall.Play(canvas, () => { closing = false; switchNow(); }, true));
    }

    public void ShowGame()
    {
        CloseOverlays();
        if (gameScreen.activeSelf || (levelsScreen != null && levelsScreen.activeSelf)) // a restart, the next level, or a level card: no transition
        { startScreen.SetActive(false); if (levelsScreen != null) levelsScreen.SetActive(false); gameScreen.SetActive(true); return; }
        Transition(false, () =>
        {
            startScreen.SetActive(false);
            if (levelsScreen != null) levelsScreen.SetActive(false);
            gameScreen.SetActive(true);
        });
    }

    public void CloseOverlays()
    {
        rulesPopup.SetActive(false);
        HideMenu();
        if (settings != null) settings.Close();
    }

    // the title screen's Levels button
    public void ShowLevels()
    {
        if (levelsScreen == null || levelSelect == null) { Debug.LogWarning("MenuView: Levels Screen and Level Select aren't set up yet."); return; }
        CloseOverlays();
        startScreen.SetActive(false); // no transition
        levelsScreen.SetActive(true);
        levelSelect.Open(); // refresh, and open on the last opened level's page
    }

    // the Levels page's Back button
    public void HideLevels()
    {
        levelsScreen.SetActive(false); // no transition
        startScreen.SetActive(true);
    }

    // the title screen's Settings button (and the Settings panel's Close)
    public void ShowSettings()
    {
        if (settings == null) { Debug.LogWarning("MenuView: Settings isn't set up yet."); return; }
        settings.Open();
    }
    public void HideSettings() { if (settings != null) settings.Close(); }

    public void SetRulesVisible(bool visible)
    {
        if (visible)
            ShowRulesPage(0);

        rulesPopup.SetActive(visible);
    }

    public void ShowNextRulesPage()
    {
        ShowRulesPage(currentRulesPage + 1);
    }

    public void ShowPreviousRulesPage()
    {
        ShowRulesPage(currentRulesPage - 1);
    }

    public void ShowRulesPage(int pageIndex)
    {
        if (rulesPages == null || rulesPages.Length == 0)
            return;

        currentRulesPage = Mathf.Clamp(
            pageIndex,
            0,
            rulesPages.Length - 1
        );

        for (int i = 0; i < rulesPages.Length; i++)
            rulesPages[i].SetActive(i == currentRulesPage);
        var purple = UIPalette.Current.purpleStar; // the theme color once one is chosen
        foreach (var star in rulesPages[currentRulesPage].GetComponentsInChildren<StarGraphic>(true))
            if (star.name.StartsWith("StarResult4Icon")) { star.color = purple; StarSparkle.Set(star, true); } // the Stars page's purple stars glitter
        // the Rules page's colored words, all in its one theme color (rulesAccent, as the selected tabs)
        var themeColor = UIPalette.LightVersion ? RulesDemoUI.HighlightText : UIPalette.Current.rulesAccent; // (light color version: the Rules Highlight pick)
        rulesTintPending = true; // once the window shows (a page's demo builds its pieces as it first appears)
        foreach (var t in rulesPages[currentRulesPage].GetComponentsInChildren<TMP_Text>(true)) // hidden ones too: the window opens after this (SetRulesVisible), so a theme change shows on the first open
        {
            YellowToContrast(t);
            bool stars = t.name == "PurpleStarsCondition", title = t.name.EndsWith("Card_Title");
            if (!stars && !title) continue;
            var readable = t.GetComponent<ReadableRulesText>();
            if (readable != null) readable.enabled = false;
            if (stars) t.text = System.Text.RegularExpressions.Regex.Replace(t.text, "<color=#[0-9A-Fa-f]{6}>", "<color=#" + ColorUtility.ToHtmlStringRGB(themeColor) + ">"); // "Stage 2 hints"
            if (title) t.color = UIPalette.LightVersion ? RulesDemoUI.HighlightText : themeColor; // the Scoring cards' titles (light color version: its own color)
            if (stars && UIPalette.LightVersion) t.color = UIPalette.Current.LightTurn(UIPalette.Current.rulesTextLight); // its words (light color version: the Rules text pick)
        }

        // as the Levels page's arrows: both show (with more than one page), greyed at the ends
        bool several = rulesPages.Length > 1;
        previousRulesButton.gameObject.SetActive(several);
        previousRulesButton.interactable = currentRulesPage > 0;
        nextRulesButton.gameObject.SetActive(several);
        nextRulesButton.interactable = currentRulesPage < rulesPages.Length - 1;

        rulesPageIndicator.text =
            $"{currentRulesPage + 1} / {rulesPages.Length}";
        rulesPageIndicator.color = UIPalette.LightVersion ? UIPalette.Current.LightTurn(UIPalette.Current.rulesPageLight) : UIPalette.Current.text; // white, as written (ReadableRulesText keeps it readable)

        var palette = UIPalette.Current;
        foreach (var tab in rulesTabs)
        {
            bool selected = currentRulesPage >= tab.firstPage && currentRulesPage < tab.firstPage + tab.pageCount;
            Color selectedColor = UIPalette.LightVersion ? palette.LightTurn(palette.rulesTabSelectedLight) : palette.accent; // every selected tab: the theme color
            tab.button.targetGraphic.color = selected ? selectedColor : UIPalette.LightVersion ? palette.LightTurn(palette.rulesTabLight) : palette.button;
            tab.button.GetComponentInChildren<TMP_Text>(true).color = UIPalette.LightVersion ? palette.LabelTurn(selected ? palette.rulesTabSelectedTextLight : palette.rulesTabTextLight, tab.button.targetGraphic.color) : selected || !(UIPalette.LightMode || UIPalette.HighContrast) ? Color.white : UIPalette.BestText(palette.button); // white; Light mode and High contrast pick black or white
            if (tab.selectedWidth > 0f)
            {
                var rect = (RectTransform)tab.button.transform;
                rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, selected ? tab.selectedWidth : tab.normalWidth);
            }
            if (tab.subTabs != null)
            {
                // Keep all Special Routes mini-tabs at the same height.
                var subTabsRect = (RectTransform)tab.subTabs.transform;
                subTabsRect.anchoredPosition = tab.normalSubTabsPosition
                    + new Vector2(0, -12f);
                tab.subTabs.SetActive(selected);
            }
        }
    }

    // hides the Leave and End screens
    // End level on the Leave screen: the Leave screen stays up under the fading-in window and goes once it's covered
    public void HideForEnd()
    {
        if (leaveDialog != null && leaveDialog.panel.activeSelf) { if (endWindow != null) endWindow.Close(); }
        else HideMenu();
    }

    public void HideMenu()
    {
        if (leaveDialog != null) leaveDialog.Close();
        if (endWindow != null) endWindow.Close();
    }

    void OnEnable()
    {
        UIPalette.Changed += RefreshTheme;
    }

    void OnDisable()
    {
        UIPalette.Changed -= RefreshTheme;
    }

    bool themeDirty;
    bool rulesTintPending;
    void LateUpdate()
    {
        if (rulesTintPending && rulesPopup != null && rulesPopup.activeInHierarchy) { rulesTintPending = false; TintDarks(rulesPopup); } // the whole window: pages, demos, the strips by the tabs
        if (!themeDirty) return;
        themeDirty = false;
        RefreshThemeNow();
    }
    void RefreshTheme() => themeDirty = true;
    void RefreshThemeNow()
    {
        if (rulesPopup != null && rulesPopup.activeInHierarchy)
        {
            ShowRulesPage(currentRulesPage);
        }
    }
}
