using UnityEngine;

// the game's UI colors, in one place. make the asset with Create > Dwindle > UI Palette and keep it at
// Assets/Resources/UIPalette (a folder named Resources, a file named UIPalette); until then the defaults below are used.
// a PaletteColor on a UI object keeps that object's color in step with this, and scripts that color things themselves
// (level cards, stars, switches) read it too. the objects' own colors (Red, Blue...) are part of the levels, not this
[CreateAssetMenu(menuName = "Dwindle/UI Palette", fileName = "UIPalette")]
public class UIPalette : ScriptableObject
{
    public enum Role { Background, Panel, Button, Text, MutedText, Accent, Star, StarEmpty, Success, Danger, Dim, Hint, Tutorial, PurpleStar, HintAccent, Hover, ButtonText, AccentText, Outline, BoardFrame, HintText, HudText, ThemeTint, HomeTitle, HomeSubtitle, HomeStart, HomeStartText, HomeButton, HomeButtonText, RulesWindow, MainButton, MainButtonText, SideButton, SideButtonText, HistoryBox, ScoreLine }

    [Header("Surfaces")]
    [Tooltip("Behind everything: the title screen, the Levels page")]
    [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("background")]
    Color baseBackground = Hex("#202227");
    [Tooltip("Pop-ups and boxes on top of the background")]
    [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("panel")]
    Color basePanel = Hex("#30333D");
    [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("button")]
    Color baseButton = Hex("#52545E");
    [Tooltip("The dimmed backdrop behind a pop-up")]
    public Color dim = new Color(0f, 0f, 0f, 0.6f);

    [Header("Text")]
    [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("text")]
    Color baseText = Hex("#FFFFFF");
    [Tooltip("Subtitles, hints, anything secondary")]
    [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("mutedText")]
    Color baseMutedText = Hex("#B3B3B3");

    [Header("Meaning")]
    [Tooltip("Default UI accent color before a player chooses a theme")]
    [UnityEngine.Serialization.FormerlySerializedAs("accent")]
    public Color defaultAccent = Hex("#7C83F7");

    public Color accent => ThemeAccent;
    

    [Header("Fixed Gameplay Colors")]
    [Tooltip("Purple achievement stars before a theme is chosen; then they take the theme color")]
    [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("purpleStar")]
    Color basePurpleStar = Hex("#7C83F7");
    // the purple stars (and their glitter) follow the chosen theme color
    public Color purpleStar => Application.isPlaying && chosenThemeColor.HasValue ? chosenThemeColor.Value : basePurpleStar;
    [Tooltip("Completed hint stages and hint badges, before a theme is chosen; then the theme color")]
    [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("hintAccent")]
    Color baseHintAccent = Hex("#7C83F7");
    public Color hintAccent => Application.isPlaying && chosenThemeColor.HasValue ? chosenThemeColor.Value : baseHintAccent;

    [Tooltip("The tutorial's frames and its Next button (TutorialOverlay), before a theme is chosen")]
    [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("tutorial")]
    Color baseTutorial = Hex("#F2C740");
    // with a theme: a light tint of it, mixed toward white until it's as bright as the base yellow (so the guide boxes'
    // dark text reads the same in every theme)
    public Color tutorial => Application.isPlaying && chosenThemeColor.HasValue ? (tutorialInContrast ? (LightMode ? LightTurn(lightGuide) : contrastColor) : themeTint) : baseTutorial;
    [System.NonSerialized] public bool tutorialInContrast = true; // trying: the guide in the theme's contrast color (false: the theme color lightened)
    public Color themeTint => Application.isPlaying && chosenThemeColor.HasValue ? TintTo(DerivedTheme, Luminance(baseTutorial)) : baseTutorial; // the theme color lightened to the old yellow's brightness (the Rules pages' titles and highlights)

    // `color` mixed toward white until its luminance reaches `target` (already brighter: unchanged)
    public static Color TintTo(Color color, float target)
    {
        if (Luminance(color) >= target) return color;
        float low = 0f, high = 1f;
        for (int i = 0; i < 16; i++)
        {
            float mid = (low + high) / 2f;
            if (Luminance(Color.Lerp(color, Color.white, mid)) < target) low = mid; else high = mid;
        }
        var c = Color.Lerp(color, Color.white, high); c.a = 1f;
        return c;
    }

    // `color` turned the way `to` is turned from `from`: hue shifted the same, saturation and brightness scaled the same
    static Color TurnLike(Color color, Color from, Color to)
    {
        Color.RGBToHSV(from, out float fh, out float fs, out float fv);
        Color.RGBToHSV(to, out float th, out float ts, out float tv);
        Color.RGBToHSV(color, out float h, out float s, out float v);
        return Color.HSVToRGB(Mathf.Repeat(h + (th - fh), 1f), Mathf.Clamp01(s * (fs > 0f ? ts / fs : 1f)), Mathf.Clamp01(v * (fv > 0f ? tv / fv : 1f)));
    }
    public Color star = Hex("#FFD133");
    [Tooltip("A star still to earn")]
    [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("starEmpty")]
    Color baseStarEmpty = Hex("#1C1D22");
    [Tooltip("Good news: a delivery, an earned tile")]
    [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("success")]
    Color baseSuccess = Hex("#61C98B");
    [Tooltip("Bad news: a lost tile, a blocked object")]
    [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("danger")]
    Color baseDanger = Hex("#FF7373");
    [Tooltip("The hints drawn on the board: numbers, frames, ghost tiles (before a theme is chosen)")]
    [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("hint")]
    Color baseHint = Hex("#403B8A");
    // hints (marks, order line, badges): Dark: the theme color turned the way the base hint is turned from the base accent,
    // a step darker; Light: a light theme ink. the hinted arrow pulses a step darker in Light; the ghost roads are a bit lighter
    [System.NonSerialized] public float hintDarkDarker = 0.10f, hintArrowLightDarker = 0.10f, hintPathLighter = 0.08f;
    public Color hint => LightVersion ? LightHint(0f) : Lighter(HasTheme ? TurnLike(DerivedTheme, baseHintAccent, baseHint) : baseHint, -hintDarkDarker);
    public Color HintArrow => LightVersion ? LightHint(-hintArrowLightDarker) : hint; // the hinted arrow's pulse (board and guide picture)
    public Color HintPath => Lighter(hint, hintPathLighter);                          // the ghost tiles' roads (answer and junction ghosts)
    Color LightHint(float shift) => LightInk(0.62f + shift, 0.18f);
    static Color Lighter(Color c, float by) { var (l, ch, h) = OkColor.Lch(c); return OkColor.Make(Mathf.Clamp(l + by, 0.05f, 0.97f), ch, h, c.a); }


    static bool lightMode, contrast;
    public static bool LightMode => Application.isPlaying && lightMode;
    public static bool HighContrast => Application.isPlaying && contrast;
    // dark mode: the page, panels and buttons can take their color from the theme color (theme backgrounds
    // below); High contrast mixes its near-blacks toward the theme; light mode keeps its own
    public Color background => LightMode ? Spread(Layered(Hex("#F2F3F7"), lightPage)) : HighContrast ? Themed(Color.black, highContrastTint.x) : Layered(baseBackground, page);
    public Color panel => LightMode ? Spread(Layered(Color.white, lightDock)) : HighContrast ? Themed(Hex("#111318"), highContrastTint.y) : Layered(basePanel, panels);
    public Color button => LightMode ? Layered(Hex("#DFE2EB"), Light(0.85f, 0.065f, 0f)) : HighContrast ? Themed(Hex("#252A34"), highContrastTint.z) : Layered(baseButton, buttons);
    static bool HasTheme => Application.isPlaying && chosenThemeColor.HasValue;
    static Color DerivedTheme => chosenThemeColor.Value; // the theme color the shades are made from (a theme can turn its shades here if needed)
    public static Color? ChosenTheme => HasTheme ? DerivedTheme : (Color?)null; // the theme color in play (null: none chosen, the purple look)
    static bool ThemeBackgrounds => HasTheme && Current.themeBackgrounds;

    // ---- the light color version: colors set for Purple; other themes move each with its family (LightTurn) ----
    // shared picks: one color used by several parts on purpose (change it here and they all follow)
    static readonly Color lightInk = Hex("#7177EA");        // the Rules headings, text and page number
    static readonly Color lightPeriwinkle = Hex("#7C83F7"); // the Rules step labels and selected tab (the base accent)
    static readonly Color lightGold = Hex("#FFC600");       // Purple's contrast color: the icon hover
    static readonly Color lightPink = Hex("#FF0451");       // Purple's titles color: titles, score, icons, the score history
    static readonly Color lightLabel = Color.white;         // labels on colored buttons and tabs
    // the Rules page
    [System.NonSerialized] public Color rulesWindowLight = Hex("#E3E8FF");     // the window behind it all
    [System.NonSerialized] public Color rulesHeadingsLight = lightInk;         // the headings (DWINDLE, TILE CONTROL...)
    [System.NonSerialized] public Color rulesTextLight = lightInk;             // the body text
    [System.NonSerialized] public Color rulesPageLight = lightInk;             // the page number
    [System.NonSerialized] public Color rulesHighlightLight = Hex("#F55A7D"); // highlighted words, "Level 1", the Scoring card titles, the score lines (set for Light Purple)
    public Color RulesHighlight => LightTurn(rulesHighlightLight);
    [System.NonSerialized] public Color rulesStepLabelsLight = lightPeriwinkle; // the demos' step labels (< Place >, < Take Back >) and tile state label
    [System.NonSerialized] public Color rulesMutedLight = Hex("#899CFF");      // quieter text: the used-tile state label, small grey notes
    [System.NonSerialized] public Color rulesTabSelectedLight = lightPeriwinkle; // the selected tab
    [System.NonSerialized] public Color rulesTabSelectedTextLight = lightLabel;  // its label
    [System.NonSerialized] public Color rulesTabLight = Hex("#AEB7F5");        // the other tabs
    [System.NonSerialized] public Color rulesTabTextLight = lightLabel;        // their labels
    [System.NonSerialized] public Color rulesSquaresLight = Hex("#FAF9FF");    // the demo squares and tile backs
    [System.NonSerialized] public Color rulesRoadsLight = Hex("#8E99EA");     // the roads on the demo tiles
    [System.NonSerialized] public Color rulesLockedLight = Hex("#E0E7FF");     // the demo locked squares
    [System.NonSerialized] public Color rulesDoorsLight = Hex("#939CEF");      // the demo doors
    [System.NonSerialized] public Color rulesMarksLight = Hex("#FFC800");      // the demo marks (press, selection, outline, lock)
    [System.NonSerialized] public Color rulesJunctionLight = Hex("#FEF0A9");   // a demo junction while its arrows ask
    // the game and the home screen
    [System.NonSerialized] public Color lightPage = Hex("#EAEDFE");            // the page behind every screen
    [System.NonSerialized] public Color lightDock = Hex("#D0DCFF");            // panels: the dock, pop-ups, notes, the score history
    [System.NonSerialized] public Color lightTitles = lightPink;               // titles, score, icons and the score history
    [System.NonSerialized] public Color lightContrast = Hex("#FFE700");        // the dock selection (solid; its hovers are lighter mixes with white)
    [System.NonSerialized] public Color lightHover = lightGold;                // icon buttons under the mouse
    [System.NonSerialized] public Color lightBadge = Hex("#A1AAFF");           // the dock's count badges (a used-up one: white with this color, faded)
    [System.NonSerialized] public Color lightGuide = Hex("#FF749F");           // the guide boxes
    [System.NonSerialized] public Color lightGuideButtons = Hex("#FFE97A");    // the guide's Next and Back buttons
    [System.NonSerialized] public Color lightHomeTitle = Hex("#919AFB");       // the Dwindle title
    [System.NonSerialized] public Color lightHomeSubtitle = Hex("#A8AED8");    // the line under the title
    [System.NonSerialized] public Color lightHomeStart = Hex("#FF598C");       // Start Game, the pop-ups' main buttons, door hover
    [System.NonSerialized] public Color lightHomeStartText = lightLabel;       // their labels
    [System.NonSerialized] public Color lightHomeButtons = Hex("#C1CAFF");     // the Levels, Rules and Settings buttons, the pop-ups' other buttons
    [System.NonSerialized] public Color lightHomeButtonText = lightLabel;      // their labels
    public Color LightBadge => LightTurn(lightBadge);
    // each theme's three main colors (theme, titles, contrast); Purple's are in PurpleTrio
    [System.NonSerialized] public Color blueLightTheme = Hex("#638BF9"), blueLightTitles = Hex("#FA1B07"), blueLightContrast = Hex("#FF9E68");
    [System.NonSerialized] public Color tealLightTheme = Hex("#0DA8A0"), tealLightTitles = Hex("#B45AFF"), tealLightContrast = Hex("#FF6681");
    [System.NonSerialized] public Color roseLightTheme = Hex("#DE5F99"), roseLightTitles = Hex("#1EB1BA"), roseLightContrast = Hex("#9CE210");
    // door symbols: the page color in Light mode (turned with the theme), the dark board color in Dark
    [System.NonSerialized] public float doorSymbolSize = 0.8f; // the symbol's size against its badge (1 = about a letter's size)
    public Color DoorSymbol => LightMode ? LightTurn(lightPage) : boardDark;

    // ---- which version is showing ----
    public static bool LightVersion => LightMode;                  // the light color version: all of Light mode
    public static bool LightContrast => LightMode && HighContrast; // the light color version with High contrast
    // Light + High contrast: colors a bit stronger, lightness pushed away from the middle (darker ones darker, lighter
    // ones keep this share of their distance to white, so layers stay apart), white labels black on really light fills
    [System.NonSerialized] public float highContrastVivid = 1.4f;
    [System.NonSerialized] public float highContrastMiddle = 0.80f, highContrastSpread = 2.2f, highContrastLightKeep = 0.5f;
    float Vivid => LightContrast ? highContrastVivid : 1f;
    public static Color Spread(Color c) { if (!LightContrast) return c; var p = Current; var (l, ch, h) = OkColor.Lch(c); l = l < p.highContrastMiddle ? Mathf.Max(0.03f, p.highContrastMiddle + (l - p.highContrastMiddle) * p.highContrastSpread) : 1f - (1f - Mathf.Min(l, 1f)) * p.highContrastLightKeep; return OkColor.Make(l, ch, h, c.a); }
    public static Color WhiteOn(Color fill) => LightContrast && OkColor.ToOk(fill).x >= Current.highContrastMiddle ? Color.black : Color.white; // a white label on this fill
    static bool NearWhite(Color c) { var (l, ch, _) = OkColor.Lch(c); return l >= 0.97f && ch < 0.03f; } // white or very close to it
    // Dark: the home screen's Start, the contrast color a step deeper and stronger so its white label shows
    Color DarkStart { get { var (l, ch, hue) = OkColor.Lch(contrastColor); float deg = Mathf.Repeat(hue * Mathf.Rad2Deg, 360f); bool yellow = deg > 85f && deg < 130f; // a deep yellow goes olive: lean it gold, darken it less
        return OkColor.Make(l - (yellow ? 0.12f : 0.18f), ch * 1.5f, hue - (yellow ? 22f * Mathf.Deg2Rad : 0f)); } }
    // Dark: the home screen's Start and the main icons (Next, Keep playing): soft gold; other themes keep its lightness and
    // strength in their contrast hue
    static readonly Color softGold = Hex("#F0C35A");
    Color SoftStart { get { if (!HasTheme) return softGold; var (l, ch, _) = OkColor.Lch(softGold); return OkColor.Make(l, ch, OkColor.Lch(DarkStart).h); } }

    // ---- Dark mode: each surface's color for the Purple theme; other themes keep its saturation and brightness and its
    // hue's distance from the theme color (theme backgrounds) ----
    [System.NonSerialized] public bool themeBackgrounds = true; // false: every background keeps its original color
    [System.NonSerialized] public Color page = Hex("#1C1E3B");
    [System.NonSerialized] public Color panels = Hex("#373862");       // panels, the dock, notes, the stuck notice
    [System.NonSerialized] public Color buttons = Hex("#9194BF");      // buttons and unselected tabs
    [System.NonSerialized] public Color boardDark = Hex("#2A2B52");       // the board's frame (and the pop-ups' boards)
    public Color board => LightMode ? Light(0.89f, 0.05f, -10f) : Strong(boardDark, "#1E2036");
    [System.NonSerialized] public Color squaresDark = Hex("#DCDEF5");      // the board's squares and the dock tiles' backs
    public Color squares => LightMode ? Light(0.985f, 0.025f, 18f) : Strong(squaresDark, "#EEF0FF");
    // the road on every tile (board, dock, pop-ups) in each mode, set for Purple
    [System.NonSerialized] public Color lightPaths = Hex("#8590D3"), tilePathsDark = Hex("#484A6D"), tilePathsDarkContrast = Hex("#313351");
    public Color tilePaths => LightMode ? Spread(lightPaths) : HighContrast ? tilePathsDarkContrast : tilePathsDark;
    [System.NonSerialized] public Color lockedSquaresDark = Hex("#B8BADB");
    public Color lockedSquares => LightMode ? Light(0.93f, 0.035f, -6f) : Strong(lockedSquaresDark, "#B4B7DA");
    [System.NonSerialized] public Color obstaclesDark = Hex("#18192F");
    [System.NonSerialized] public Color lightObstacles = Hex("#707AB8"); // light mode's obstacles, set for Purple (the board moves it with the theme)
    public Color obstacles => LightMode ? Spread(lightObstacles) : Strong(obstaclesDark, "#07080F");
    [System.NonSerialized] public Color doorsDark = Hex("#9DA0CB");
    public Color doors => LightMode ? Light(0.72f, 0.12f, 0f) : Strong(doorsDark, "#C9CCF2");
    [System.NonSerialized] public Color usedTileBackDark = Hex("#878AA5");
    public Color usedTileBack => LightMode ? Light(0.90f, 0.03f, 0f) : Strong(usedTileBackDark, "#6E7195");
    [System.NonSerialized] public Color usedTilePathDark = Hex("#555778");
    public Color usedTilePath => LightMode ? Light(0.80f, 0.04f, 0f) : Strong(usedTilePathDark, "#33354F");
    [System.NonSerialized] public Color emptyBadgeDark = Hex("#40425E");   // the 0 badge: a dark badge (#2B2C45) faded like the tile
    public Color emptyBadge => LightMode ? Light(0.86f, 0.03f, 0f) : Strong(emptyBadgeDark, "#2A2C45");
    [System.NonSerialized] public Color emptyBadgeTextDark = Hex("#9596A9"); // its 0: a white number faded the same
    public Color emptyBadgeText => LightMode ? Light(0.58f, 0.03f, 0f) : Strong(emptyBadgeTextDark, "#C9CAD8");
    public Color rulesPanels => LightVersion ? board : LightMode ? Light(0.93f, 0.04f, 5f) : rulesRoads; // Dark: as the demo boxes on the other Rules pages (the board color; High contrast too)
    public Color rulesRoads => board;   // the roads in the Rules animations
    [System.NonSerialized] public Color mutedInk = Hex("#ADAFCC");   // muted text (captions, descriptions, Used and Left): the grey with the theme in it
    [System.NonSerialized] public Vector3 highContrastTint = new Vector3(0.12f, 0.18f, 0.28f); // High contrast: page, panels, buttons

    // `dark` with this much of the theme color mixed in (backgrounds off or no theme: as it is)
    public static Color Themed(Color dark, float amount) => ThemeBackgrounds ? Color.Lerp(dark, DerivedTheme, amount) : dark;
    // a surface set for Purple, in the current theme (backgrounds off or no theme: fallback). Dark: turned by perceived
    // hue; light color version: moved with the theme family, like its other colors
    public static Color Layered(Color fallback, Color forPurple) => !ThemeBackgrounds ? fallback : LightVersion ? Current.FamilyCore(forPurple, 0) : Turned(forPurple);
    // a color made for Purple, its perceived hue turned as far as the theme is from Purple (perceived lightness and strength kept)
    // the mosaic walls: the board's colors (which stay purple on the board itself) turned to the theme as the backgrounds are
    public static Color ThemeTurn(Color forPurple) => ThemeBackgrounds ? Turned(forPurple) : forPurple;
    public static Color Turned(Color forPurple)
    {
        if (!HasTheme) return forPurple;
        var (l, c, h) = OkColor.Lch(forPurple);
        return OkColor.Make(l, c, h + OkColor.Hue(DerivedTheme) - OkColor.Hue(Current.defaultAccent), forPurple.a);
    }
    // the tiles' road color; a used-up dock tile's back and road
    public static Color ThemedTile(Color tile) => Layered(tile, Current.tilePaths);
    public static Color UsedTileBack(Color fallback) => Layered(fallback, Current.usedTileBack);
    public static Color UsedTilePath(Color fallback) => Layered(fallback, Current.usedTilePath);
    public Color text => LightMode ? LightInk(0.62f, 0.17f) : baseText;
    public Color mutedText => LightMode ? LightInk(0.70f, 0.13f) : HighContrast ? Hex("#E0E4ED") : Layered(baseMutedText, mutedInk);
    public Color hover => LightVersion ? LightTurn(lightHover) : Color.Lerp(accent, Color.white, hoverLighten); // icon buttons under the mouse: the theme color, a little lighter
    [System.NonSerialized] public float hoverLighten = 0.65f; // how far toward white (0 = the theme color itself)
    public Color hudText => LightMode ? LightTurn(lightTitles) : contrastColor; // titles (level, score, screens and pop-ups) and white icon buttons: the theme's contrast (Light mode: dark as usual)
    // the theme's contrast: its opposite hue, pale (door hover, the Rules pages' highlights, icon hover)
    public static Color Opposite(float saturation, float brightness)
    {
        Color.RGBToHSV(Current.accent, out float h, out _, out _);
        return Color.HSVToRGB(Mathf.Repeat(h + 0.5f, 1f), saturation, brightness);
    }
    public Color contrastColor => LightMode ? LightTurn(lightContrast) : HighContrast ? Color.white : Opposite(0.45f, 1f); // High contrast (Dark): white
    public Color contrastLight => LightMode ? Spread(Session.themeColor == Session.ThemeColor.Purple ? OkColor.Make(0.97f, 0.06f, OkColor.Hue(defaultAccent) + Mathf.PI) : Session.themeColor == Session.ThemeColor.Teal ? OkColor.Make(0.91f, 0.09f, OkColor.Hue(Trio()[2])) : OkColor.Make(0.97f, 0.06f, OkColor.Hue(Trio()[2]))) : Color.Lerp(Opposite(0.45f, 1f), Color.white, 0.4f); // a junction square while its arrows ask (Dark: pale, High contrast too)
    public Color success => LightMode ? Spread(Hex("#17643A")) : baseSuccess;
    public Color danger => LightMode ? Spread(Hex("#AD2339")) : baseDanger;
    public Color starEmpty => LightMode ? Color.white : baseStarEmpty; // light color version: white
    public Color outline => LightContrast ? Color.black : HighContrast ? Color.white : LightMode ? Hex("#535967") : Hex("#8E95A6");
    public Color boardFrame => Layered(Hex("#30333D"), board); // the same in both interface modes
    // Dark + High contrast: crisper versions of the colors above (turned with the theme too)
    Color Strong(Color normal, string strong) => HighContrast && !LightMode ? Hex(strong) : normal;
    // the light color version: each part a light color of its family (made for Purple, turned with the theme like the others),
    // by perceived lightness, color strength and a small hue shift in degrees
    Color Light(float lightness, float chroma, float shift) => Spread(OkColor.Make(lightness, chroma * Vivid, OkColor.Hue(defaultAccent) + shift * Mathf.Deg2Rad));
    Color LightInk(float lightness, float chroma) => FamilyMove(OkColor.Make(lightness, chroma, OkColor.Hue(defaultAccent)), 0); // the theme hue, for text and the theme color
    // a color set for Purple, moved with its family to the current theme
    public Color LightTurn(Color forPurple) => FamilyMove(forPurple, -1);
    public Color LabelTurn(Color forPurple, Color fill) => LightContrast && NearWhite(forPurple) ? WhiteOn(fill) : LightTurn(forPurple); // a label color on its fill (white or near-white: see WhiteOn)

    // the light color version's three main colors for Purple (theme, titles, contrast), and for the theme now
    Color[] PurpleTrio() => new[] { OkColor.Make(0.66f, 0.17f, OkColor.Hue(defaultAccent)), lightPink, lightGold };
    Color[] Trio() => !HasTheme ? PurpleTrio() : Session.themeColor switch
    {
        Session.ThemeColor.Blue => new[] { blueLightTheme, blueLightTitles, blueLightContrast },
        Session.ThemeColor.Teal => new[] { tealLightTheme, tealLightTitles, tealLightContrast },
        Session.ThemeColor.Rose => new[] { roseLightTheme, roseLightTitles, roseLightContrast },
        _ => PurpleTrio(),
    };
    // a color made for Purple, moved with its family (0 theme, 1 titles, 2 contrast; -1: the nearest by hue) from
    // Purple's main color to this theme's: the hue turned as far, lightness and strength scaled as much
    Color FamilyMove(Color c, int family) => Spread(FamilyCore(c, family, Vivid));
    // the move alone (no High contrast spread): the surfaces use it, as their colors are spread where they're made
    Color FamilyCore(Color c, int family, float vivid = 1f)
    {
        var from = PurpleTrio(); var to = Trio();
        var (lightness, chroma, hue) = OkColor.Lch(c);
        if (family < 0)
        {
            family = 0; float best = float.MaxValue;
            if (chroma > 0.03f) for (int i = 0; i < 3; i++) { float d = Mathf.Abs(Mathf.DeltaAngle(hue * Mathf.Rad2Deg, OkColor.Hue(from[i]) * Mathf.Rad2Deg)); if (d < best) { best = d; family = i; } }
        }
        var (la, ca, ha) = OkColor.Lch(from[family]); var (lb, cb, hb) = OkColor.Lch(to[family]);
        lightness = Mathf.Clamp01(lightness * (la > 0.001f ? lb / la : 1f));
        chroma *= ca > 0.001f ? cb / ca : 1f;
        return OkColor.Make(lightness, chroma * vivid, hue + hb - ha, c.a);
    }
    public Color lightGuideButton => LightTurn(lightGuideButtons); // light color version: the guide's Next and Back buttons
    // light color version: a light color of the theme hue, turned with the theme (e.g. the Levels page cards)
    public static Color LightShade(float lightness, float chroma, float shift) => Layered(Color.white, Current.Light(lightness, chroma, shift));
    public Color accentText => BestText(accent);
    public Color rulesAccent => Color.Lerp(ReadableAccent, Color.white, 0.15f); // the Rules page's one theme color (tabs, titles, colored words): the theme color made readable on the panels, a little lighter
    public Color ReadableAccent { get { float min = HighContrast ? 7f : 4.5f; return ContrastRatio(accent, panel) >= min ? accent : EnsureContrast(HasTheme ? DerivedTheme : accent, panel, min); } } // the accent as text; lifted from the shade color when it must change

    // the color shades are made from (the theme color), and that color at a luminance,
    // its hue and saturation kept (darker or lighter as needed): e.g. the guide's dark buttons
    public static Color ShadeTheme => HasTheme ? DerivedTheme : Current.accent;
    public static Color ThemeShade(float luminance) => ShadeOf(ShadeTheme, luminance);
    // the contrast color's hue at a luminance, a little stronger than the pale contrast (so a dark one isn't grey)
    public static Color ContrastShade(float luminance)
    {
        Color.RGBToHSV(Current.accent, out float h, out _, out _); h = Mathf.Repeat(h + 0.5f, 1f); // the contrast color's hue (kept when it is white)
        return ShadeOf(Color.HSVToRGB(h, 0.65f, 1f), luminance);
    }
    // the guide's dark buttons: in the guide's own color family (contrast or theme)
    public static Color GuideShade(float luminance) => Current.tutorialInContrast ? ContrastShade(luminance) : ThemeShade(luminance);
    static Color ShadeOf(Color source, float luminance)
    {
        Color.RGBToHSV(source, out float h, out float s, out _);
        float lo = 0f, hi = 1f;
        for (int i = 0; i < 16; i++) { float mid = (lo + hi) / 2f; if (Luminance(Color.HSVToRGB(h, s, mid)) < luminance) lo = mid; else hi = mid; }
        return Color.HSVToRGB(h, s, (lo + hi) / 2f);
    }

    public static float Luminance(Color c)
    {
        float Linear(float v) => v <= .04045f ? v / 12.92f : Mathf.Pow((v + .055f) / 1.055f, 2.4f);
        return .2126f * Linear(c.r) + .7152f * Linear(c.g) + .0722f * Linear(c.b);
    }
    public static float ContrastRatio(Color a, Color b)
    {
        float x = Luminance(a), y = Luminance(b);
        return (Mathf.Max(x, y) + .05f) / (Mathf.Min(x, y) + .05f);
    }
    // text on a fill: white (the game's usual) while it's readable (3:1, large text; 4.5:1 with High contrast), else
    // black or white, whichever reads better
    public static Color BestText(Color fill)
    {
        if (LightVersion) return OkColor.ToOk(fill).x < 0.9f ? WhiteOn(fill) : Current.text; // the light color version: white on color; the vivid text color on near-white
        if (ContrastRatio(Color.white, fill) >= (HighContrast ? 4.5f : 3f)) return Color.white;
        return ContrastRatio(Color.black, fill) > ContrastRatio(Color.white, fill) ? Color.black : Color.white;
    }
    public static Color EnsureContrast(Color color, Color surface, float minimum)
    {
        if (ContrastRatio(color, surface) >= minimum) return color;
        Color target = BestText(surface);
        float low = 0f, high = 1f;
        for (int i = 0; i < 16; i++)
        {
            float mid = (low + high) / 2f;
            if (ContrastRatio(Color.Lerp(color, target, mid), surface) >= minimum) high = mid; else low = mid;
        }
        return Color.Lerp(color, target, high);
    }
    public static void SetAppearance(bool light, bool highContrast)
    {
        lightMode = light;
        contrast = highContrast;
        Raise();
    }

    // The player's selected UI color.
    // Null means the default accent is used.
    static Color? chosenThemeColor;

    public Color ThemeAccent
    {
        get
        {
            var selected = Application.isPlaying && chosenThemeColor.HasValue ? chosenThemeColor.Value : defaultAccent;
            if (LightVersion) selected = LightInk(0.66f, 0.17f); // the light color version: a vivid theme color
            return HighContrast && !LightMode ? EnsureContrast(selected, panel, 4.5f) : selected;
        }
    }

    public Color Get(Role role) => role switch
    {
        Role.Background => background,
        Role.Panel => panel,
        Role.Button => button,
        Role.Text => text,
        Role.MutedText => mutedText,
        Role.Accent => accent,
        Role.Star => star,
        Role.StarEmpty => starEmpty,
        Role.Success => success,
        Role.Danger => danger,
        Role.Hint => hint,
        Role.Tutorial => tutorial,
        Role.PurpleStar => purpleStar,
        Role.HintAccent => hintAccent,
        Role.Hover => hover,
        Role.ButtonText => text,
        Role.AccentText => accentText,
        Role.Outline => outline,
        Role.BoardFrame => boardFrame,
        Role.HintText => BestText(hint),
        Role.HudText => hudText,
        Role.HomeTitle => LightVersion ? LightTurn(lightHomeTitle) : ReadableAccent, // the home screen (light color version: its own color)
        Role.HomeSubtitle => LightVersion ? LightTurn(lightHomeSubtitle) : mutedText,
        Role.HomeStart => LightVersion ? LightTurn(lightHomeStart) : !LightMode && !HighContrast ? SoftStart : accent, // (Dark: soft gold, the contrast color in other themes)
        Role.HomeStartText => LightVersion ? LabelTurn(lightHomeStartText, LightTurn(lightHomeStart)) : !LightMode && !HighContrast ? background : hudText, // (Dark: the page color)
        Role.HomeButton => LightVersion ? LightTurn(lightHomeButtons) : ThemeTurn(squares), // (Dark: tiles, as the wall's, turned to the theme)
        Role.HomeButtonText => LightVersion ? LabelTurn(lightHomeButtonText, LightTurn(lightHomeButtons)) : ThemeTurn(board),
        Role.RulesWindow => LightVersion ? LightTurn(rulesWindowLight) : panel, // the Rules window (light color version: its own color)
        Role.MainButton => LightVersion ? LightTurn(lightHomeStart) : accent, // a pop-up's main and other buttons (light color version: as the home screen)
        Role.MainButtonText => LightVersion ? LabelTurn(lightHomeStartText, LightTurn(lightHomeStart)) : accentText,
        Role.SideButton => LightVersion ? LightTurn(lightHomeButtons) : button,
        Role.SideButtonText => LightVersion ? LabelTurn(lightHomeButtonText, LightTurn(lightHomeButtons)) : text,
        Role.HistoryBox => LightVersion ? panel : dim, // the score history's box (light color version: the dock color)
        Role.ScoreLine => LightVersion ? RulesHighlight : text, // the end and leave screens' score line (light color version: the Rules highlight)
        Role.ThemeTint => LightVersion ? hudText : LightMode ? ReadableAccent : themeTint, // the light theme color (Light mode: the readable theme color)
        _ => dim,
    };

    static UIPalette current;
    public static UIPalette Current
    {
        get
        {
            if (current == null) current = Resources.Load<UIPalette>("UIPalette");
            if (current == null) current = CreateInstance<UIPalette>(); // no asset yet: the defaults
            return current;
        }
    }

    // a color was changed in the Inspector: everything using the palette updates
    // notifies UI components when the palette changes.
    public static event System.Action Changed;
    // how many times the palette has changed: the mosaic walls repaint only when it moved on (Wall.Stale)
    public static int Version { get; private set; }
    static void Raise() { Version++; Changed?.Invoke(); }

    void OnValidate()
    {
        if (current == this || current == null)
            Raise();
    }

    static Color Hex(string hex) =>
        ColorUtility.TryParseHtmlString(hex, out var c)
            ? c
            : Color.magenta;

    // Changes the current runtime theme color.
    public static void SetThemeColor(Color color)
    {
        color.a = 1f;
        chosenThemeColor = color;
        Raise();
    }

    // Clears runtime theme state before a new Play session.
    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetThemeColor()
    {
        chosenThemeColor = null;
        lightMode = contrast = false;
    }
}
