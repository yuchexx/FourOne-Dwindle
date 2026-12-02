using System;
using System.Collections.Generic;
using UnityEngine;

// what the game remembers: each level's best stars and whether it earned purple, the settings, and analytics' player id
// and try counts. saved in the browser (PlayerPrefs), so a reload keeps it; Reset progress clears it
public static class Session
{
    // every saved value starts with this. each build has its own id (Unity makes a new one per build), so builds
    // never share progress and a new build starts clear. the editor keeps one save
    static readonly string Key = "dwindle." + (string.IsNullOrEmpty(Application.buildGUID) ? "editor" : Application.buildGUID) + ".";

    // Settings: every level can be played, whatever the stars
    static bool unlockAllValue;
    public static bool unlockAll { get => unlockAllValue; set { unlockAllValue = value; SetBool("unlockAll", value); } }

    // Settings: how tiles are placed - click a tile then a square, drag a tile onto a square, or either
    public enum Placement { Both, Click, Drag }
    static Placement placementValue;
    public static Placement placement { get => placementValue; set { placementValue = value; SetInt("placement", (int)value); } }

    // Settings: the player's preferred UI accent theme.
    public enum ThemeColor
    {
        Purple = 0,
        Blue = 1,
        Teal = 2,
        Rose = 3
    }

    static ThemeColor themeColorValue = ThemeColor.Purple;

    public static ThemeColor themeColor
    {
        get => themeColorValue;
        set
        {
            themeColorValue = value;
            SetInt("themeColor", (int)value);
            ApplyThemeColor();
        }
    }

    static void ApplyThemeColor()
    {
        Color color = themeColorValue switch
        {
            ThemeColor.Blue => new Color32(0x39, 0x5B, 0xC7, 0xFF), // was #3977C7: turned 12° toward violet, as its pale shades read green
            ThemeColor.Teal => new Color32(0x24, 0x7E, 0x78, 0xFF),
            ThemeColor.Rose => new Color32(0xAF, 0x4D, 0x79, 0xFF),
            _ => UIPalette.Current.defaultAccent
        };

        UIPalette.SetThemeColor(color);
    }

    public static bool lightMode { get => lightModeValue; set { lightModeValue = value; SetBool("lightMode", value); ApplyAppearance(); } }
    public static bool highContrast { get => highContrastValue; set { highContrastValue = value; SetBool("highContrast", value); ApplyAppearance(); } }
    static bool lightModeValue, highContrastValue;
    // Settings > Visual > Mosaic hover: menu wall squares break off under the mouse (WallTouch)
    public static bool wallHover { get => wallHoverValue; set { wallHoverValue = value; SetBool("wallHover", value); WallTouch.On = value; } }
    static bool wallHoverValue = true;
    static void ApplyAppearance() => UIPalette.SetAppearance(lightModeValue, highContrastValue);

    // Settings: the supply shows only the tiles this level hands out (the + always, since it can be earned)
    static bool compactSupplyValue;
    public static bool compactSupply { get => compactSupplyValue; set { compactSupplyValue = value; SetBool("compactSupply", value); } }

    // Settings: tutorial levels show their step-by-step boxes
    static bool showTutorialsValue;
    public static bool showTutorials { get => showTutorialsValue; set { showTutorialsValue = value; SetBool("showTutorials", value); } }

    // Settings: a hint that goes back plays the rewind (off: it snaps straight back)
    static bool showHintRewindValue;
    public static bool showHintRewind { get => showHintRewindValue; set { showHintRewindValue = value; SetBool("showHintRewind", value); } }

    // Settings: undo plays the move backwards
    static bool animateUndoValue;
    public static bool animateUndo { get => animateUndoValue; set { animateUndoValue = value; SetBool("animateUndo", value); } }

    // Settings: undo goes back to the last arrow question first, then the placement (on by default)
    static bool undoByStepValue;
    public static bool undoByStep { get => undoByStepValue; set { undoByStepValue = value; SetBool("undoByStep", value); } }

    // Settings: hovering a placement (or an arrow) crosses out the tiles it would break (on by default)
    static bool showBreaksValue;
    public static bool showBreaks { get => showBreaksValue; set { showBreaksValue = value; SetBool("showBreaks", value); } }

    // Settings > Sound: 0 to 1
    static float musicVolumeValue, effectsVolumeValue;
    public static float musicVolume { get => musicVolumeValue; set { musicVolumeValue = value; SetFloat("musicVolume", value); } }
    public static float effectsVolume { get => effectsVolumeValue; set { effectsVolumeValue = value; SetFloat("effectsVolume", value); } }

    // the best result per level (index in Levels.All)
    public struct Record
    {
        public int stars;    // 0 to 3
        public bool purple;  // 3 stars without the answer hint
    }
    static readonly Dictionary<int, Record> records = new Dictionary<int, Record>();

    public static Record Get(int level) => records.TryGetValue(level, out var r) ? r : default;

    // the level opened most recently (-1: none yet); the Levels page opens on its page
    static int lastOpenedValue = -1;
    public static int lastOpened { get => lastOpenedValue; set { lastOpenedValue = value; SetInt("lastOpened", value); } }

    // keeps the best: the most stars, and purple once it's been earned
    public static void Save(int level, int stars, bool purple)
    {
        var r = Get(level);
        r.stars = Math.Max(r.stars, stars);
        r.purple |= purple;
        records[level] = r;
        PlayerPrefs.SetInt($"{Key}level{level}.stars", r.stars);
        SetBool($"level{level}.purple", r.purple);
    }

    // enough stars to unlock the next level (most levels 1, teach levels 3: LevelData.starsToPass)
    public static bool Passed(int level) => Get(level).stars >= Levels.All[level].starsToPass;

    // open when it's the first level, the one before it is passed, or Unlock all is on
    public static bool IsUnlocked(int level) => (unlockAll && DevTools) || level == 0 || Passed(level - 1);
    // Unlock all (levels and the ending): the editor, or a build with Tools > Dwindle > Allow Unlock All In Builds checked
#if DWINDLE_UNLOCK_ALL
    public static bool DevTools => true;
#else
    public static bool DevTools => Application.isEditor;
#endif
    public static bool AllStarred { get { for (int i = 0; i < Levels.All.Count; i++) if (Get(i).stars < 1) return false; return true; } }
    // the ending screen can open: once every level has at least one star, or with Unlock all (editor)
    public static bool FinaleOpen => Levels.All.Count > 0 && (AllStarred || (unlockAll && DevTools));

    // where Start goes: the first level not passed (so Level 1 until it's done), or the last level once all are
    public static int StartLevel(int count)
    {
        for (int i = 0; i < count; i++)
            if (!Passed(i)) return i;
        return count - 1;
    }

    // for analytics: one id per player that lasts between visits (a new one after Reset progress)
    public static string PlayerId
    {
        get
        {
            string id = PlayerPrefs.GetString(Key + "playerId", "");
            if (id == "") { id = Guid.NewGuid().ToString(); PlayerPrefs.SetString(Key + "playerId", id); PlayerPrefs.Save(); }
            return id;
        }
    }

    // for analytics: counts one more try on a level, before or after it's passed, and returns the new total
    public static int AddTry(int level, bool afterPassing)
    {
        string k = $"{Key}level{level}.{(afterPassing ? "triesAfter" : "triesBefore")}";
        int n = PlayerPrefs.GetInt(k, 0) + 1;
        PlayerPrefs.SetInt(k, n);
        PlayerPrefs.Save();
        return n;
    }

    // a level's pop-up was seen (it shows once by itself; the Tutorial button replays it)
    public static bool PopupSeen(int level) => PlayerPrefs.GetInt($"{Key}level{level}.popup", 0) == 1;
    public static void MarkPopupSeen(int level) => SetInt($"level{level}.popup", 1);

    // a level's guide was seen to its very end (a level left or restarted before that plays it again from its pop-up)
    public static bool GuideDone(int level) => PlayerPrefs.GetInt($"{Key}level{level}.guide", 0) == 1;
    public static void MarkGuideDone(int level) => SetInt($"level{level}.guide", 1);

    // the hint guide for a stage (1 or 2) has played once (it plays by itself only the first time)
    public static bool HintGuideSeen(int stage) => PlayerPrefs.GetInt(Key + "hintguide" + stage, 0) == 1;
    public static void MarkHintGuideSeen(int stage) => SetInt("hintguide" + stage, 1);

    // Settings > Reset progress: stars, settings, the player id and try counts all go back to a first visit
    // only this build's values go (other builds on the same site keep theirs)
    public static void ResetAll()
    {
        ForgetLevels();
        foreach (var k in new[] {
    "unlockAll", "placement", "themeColor", "lightMode", "highContrast", "wallHover", "compactSupply",
    "showTutorials", "showHintRewind", "animateUndo",
    "undoByStep", "showBreaks", "musicVolume",
    "effectsVolume", "playerId", "levelOrder"
})
            PlayerPrefs.DeleteKey(Key + k);
        PlayerPrefs.Save();
        Load();
    }

    // the level list's version: change it when levels are reordered, so old stars don't land on other levels
    const string LevelOrder = "plan-E2"; // the 36-level plan (Levels.cs)

    // a new level order: stars, purple, tries and the last level opened go; settings and the player id stay
    static void ForgetLevels()
    {
        for (int i = 0; i < 200; i++)
            foreach (var k in new[] { "stars", "purple", "triesBefore", "triesAfter", "popup", "guide" }) PlayerPrefs.DeleteKey($"{Key}level{i}.{k}");
        for (int g = 0; g < 20; g++) PlayerPrefs.DeleteKey($"{Key}group{g}.celebrated");
        PlayerPrefs.DeleteKey(Key + "finale"); // the ending screen shows again
        PlayerPrefs.DeleteKey(Key + "hintguide1"); PlayerPrefs.DeleteKey(Key + "hintguide2"); PlayerPrefs.DeleteKey(Key + "hintguide3"); // the hint guide plays again
        PlayerPrefs.DeleteKey(Key + "lastOpened");
        PlayerPrefs.SetString(Key + "levelOrder", LevelOrder);
        PlayerPrefs.Save();
    }

#if UNITY_EDITOR
    // the tutorials as not seen yet: each level's pop-up and guide, and the hint guide's stages (stars and settings stay)
    static void ForgetSeen()
    {
        for (int i = 0; i < 200; i++) { PlayerPrefs.DeleteKey($"{Key}level{i}.popup"); PlayerPrefs.DeleteKey($"{Key}level{i}.guide"); }
        for (int s = 1; s <= 3; s++) PlayerPrefs.DeleteKey(Key + "hintguide" + s);
        PlayerPrefs.Save();
    }
#endif

    static void SetBool(string name, bool value) => SetInt(name, value ? 1 : 0);
    static void SetInt(string name, int value) { PlayerPrefs.SetInt(Key + name, value); PlayerPrefs.Save(); }
    static void SetFloat(string name, float value) => PlayerPrefs.SetFloat(Key + name, value); // a slider: written out by SaveNow
    public static void SaveNow() => PlayerPrefs.Save(); // Settings closed: the volumes go to disk
    static bool GetBool(string name, bool fallback) => PlayerPrefs.GetInt(Key + name, fallback ? 1 : 0) == 1;

    // each time the game starts (and each time Play is pressed in the editor). in the editor, with Tools > Dwindle > Fresh
    // Save Each Play on (the default), every pop-up and guide shows again as for a new player; stars and settings stay
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void OnStart()
    {
#if UNITY_EDITOR
        if (FreshSaveEachPlay) ForgetSeen();
#endif
        Load();
    }
    public const string FreshSaveKey = "Dwindle.FreshSaveEachPlay"; // (Editor/FreshSaveMenu.cs)
#if UNITY_EDITOR
    static bool FreshSaveEachPlay => UnityEditor.EditorPrefs.GetBool(FreshSaveKey, true);
#endif

    // reads what was saved (defaults on a first visit)
    static void Load()
    {
        unlockAllValue = GetBool("unlockAll", DevTools); // the editor: on from a first visit (it only works there)
        placementValue = (Placement)PlayerPrefs.GetInt(Key + "placement", (int)Placement.Both);
        int savedTheme = PlayerPrefs.GetInt(
    Key + "themeColor",
    (int)ThemeColor.Purple
);

        themeColorValue = Enum.IsDefined(typeof(ThemeColor), savedTheme)
            ? (ThemeColor)savedTheme
            : ThemeColor.Purple;

        lightModeValue = GetBool("lightMode", false);
        highContrastValue = GetBool("highContrast", false);
        wallHoverValue = GetBool("wallHover", true); WallTouch.On = wallHoverValue;
        ApplyAppearance();
        ApplyThemeColor();

        compactSupplyValue = GetBool("compactSupply", true); // default on: the dock shows only the level's own tiles
        showTutorialsValue = GetBool("showTutorials", true);
        showHintRewindValue = GetBool("showHintRewind", true); // default on
        animateUndoValue = GetBool("animateUndo", true);
        undoByStepValue = GetBool("undoByStep", true);
        showBreaksValue = GetBool("showBreaks", true);
        musicVolumeValue = PlayerPrefs.GetFloat(Key + "musicVolume", 0.8f);
        effectsVolumeValue = PlayerPrefs.GetFloat(Key + "effectsVolume", 0.8f);
        if (PlayerPrefs.GetString(Key + "levelOrder", "") != LevelOrder) ForgetLevels(); // stars are saved by place in the list
        lastOpenedValue = PlayerPrefs.GetInt(Key + "lastOpened", -1);
        if (lastOpenedValue >= Levels.All.Count) lastOpenedValue = -1; // the levels changed since
        records.Clear();
        for (int i = 0; i < Levels.All.Count; i++)
        {
            int stars = PlayerPrefs.GetInt($"{Key}level{i}.stars", 0);
            bool purple = GetBool($"level{i}.purple", false);
            if (stars > 0 || purple) records[i] = new Record { stars = stars, purple = purple };
        }
    }
}
