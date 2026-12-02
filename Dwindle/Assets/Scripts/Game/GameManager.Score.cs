using UnityEngine;

// score and stars, and the Leave and End screens that show them. part of GameManager
public partial class GameManager
{
    int deliveryPoints, comboPoints, teleportPoints, unusedPoints; // kept per source, so undo can put each back
    int Score => deliveryPoints + comboPoints + teleportPoints + unusedPoints;
    bool ScoreStar => Score >= level.targetScore;

    // 1 = all but one delivered, 2 = all delivered, 3 = all delivered and the target score
    int Stars()
    {
        if (Delivered < level.Required) return 0;
        if (Delivered < objects.Count) return 1;
        return ScoreStar ? 3 : 2;
    }

    // ended: the End screen; otherwise the Leave screen
    void ShowMenu(bool ended)
    {
        int stars = Stars();
        bool isLast = levelIndex >= Levels.All.Count - 1;

        // the stars earned so far and the goal under each
        bool[] earned = { Delivered >= level.Required, Delivered >= objects.Count, stars == 3 };
        string[] goals = { $"{level.Required} of {objects.Count}", $"{objects.Count} of {objects.Count}", $"{level.targetScore} points" };
        if (!ended)
        {
            if (menu.leaveDialog != null) menu.leaveDialog.Show($"Leave {level.title}?", earned, goals, $"Delivered {Delivered} · Score {Score}");
            return;
        }
        if (menu.endWindow == null) return; // not set up yet (Step 3)
        bool purple = stars == 3 && !hints.PurpleLost;
        AudioManager.LevelEnd(stars, stars >= level.starsToPass);
        menu.endWindow.Show(EndTitle(stars, purple), earned, purple, goals,
            stars == 3 ? $"Score {Score} · target reached!" : $"Score {Score}",
            EndNote(stars, purple, isLast),
            canUndo: history.CanUndo, canNext: isLast ? FinaleAfter(stars) : stars >= level.starsToPass); // the last level's Next: the ending screen (NextLevel)
    }

    // the ending screen: from the last level's Next (Home: the title screen), or from the Levels page's end card
    // (Back: the Levels page again)
    // the last level just ended with these stars: the ending screen opens after it (every level starred, this one too,
    // or Unlock all in the editor; its record isn't saved yet when the end window shows)
    bool FinaleAfter(int stars)
    {
        if (Session.DevTools && Session.unlockAll) return true;
        if (stars < 1) return false;
        for (int i = 0; i < Levels.All.Count; i++) if (i != levelIndex && Session.Get(i).stars < 1) return false;
        return true;
    }

    // the level cards' star (a StarGraphic), for anything that draws a star the same way (the hint button, its check)
    public UnityEngine.UI.Graphic StarModel => menu.levelSelect != null && menu.levelSelect.cardTemplate != null && menu.levelSelect.cardTemplate.stars.Length > 0 ? menu.levelSelect.cardTemplate.stars[0] : null;

    void ShowFinale()
    {
        if (PopupCanvas == null) return;
        menu.HideMenu(); // the end window goes: the last level's score with it
        var colors = menu.levelSelect != null ? menu.levelSelect.SectionColors() : null; // the swatches as the cards' colors
        var star = menu.levelSelect != null && menu.levelSelect.cardTemplate != null && menu.levelSelect.cardTemplate.stars.Length > 0 ? menu.levelSelect.cardTemplate.stars[0] : null; // drawn as the cards' stars
        FinaleScreen finale = null;
        finale = FinaleScreen.Show(PopupCanvas, PopupFont, colors, () => GoHome(true, () => { if (finale != null) Destroy(finale.gameObject); }), "home", star, Confetti()); // Home: the wall builds over the ending itself, then the title screen
        finale.stayOnClose = true;
    }

    // the ending's confetti. dark mode: star gold and a pale gold, the accent with a light tint and a
    // deep shade of it, a bright purple, the Start color and white; the accents and the purple follow the theme (OkLCh hue
    // turn, as the backgrounds), the golds and white stay. light mode: the same soft purples, pinks and blues in every theme,
    // yellow and green very light
    static readonly (float deg, float l, float c)[] LightConfetti = {
        (350f, 0.78f, 0.13f), (10f, 0.84f, 0.10f), (330f, 0.76f, 0.14f),   // pinks
        (305f, 0.72f, 0.15f), (290f, 0.82f, 0.10f), (280f, 0.76f, 0.13f),  // purples and lilac
        (262f, 0.72f, 0.14f), (245f, 0.82f, 0.10f), (230f, 0.86f, 0.08f),  // blues and sky
        (100f, 0.95f, 0.06f), (150f, 0.94f, 0.05f) };                      // yellow and green
    Color[] Confetti()
    {
        if (UIPalette.LightMode) return System.Array.ConvertAll(LightConfetti, k => OkColor.Make(k.l, k.c, k.deg * Mathf.Deg2Rad));
        var p = UIPalette.Current; var gold = p.star; var accent = Wall.DarkAccent;
        var (al, ac, ah) = OkColor.Lch(accent);
        return new Color[] {
            gold, OkColor.Make(0.93f, 0.09f, OkColor.Hue(gold)),                 // star gold, pale gold
            accent, OkColor.Make(Mathf.Min(0.92f, al + 0.16f), ac * 0.6f, ah),   // the accent, a light tint of it
            OkColor.Make(Mathf.Max(0.35f, al - 0.18f), ac * 1.1f, ah),           // a deep accent
            UIPalette.Turned(new Color32(0xB5, 0x4C, 0xFF, 0xFF)),                // a bright purple
            p.Get(UIPalette.Role.HomeStart), Color.white };                       // the Start color, white
    }

    // a card on the Levels page: its level, or the end card past the last level
    void PickCard(int index)
    {
        if (index >= Levels.All.Count) ShowFinale();
        else LoadLevel(index);
    }

    // the end window's title: one of a few per result (0-3 stars, purple), never last time's for that result. picked
    // once per ending (FinishLevel clears it), so reopening the window keeps it
    static readonly string[][] EndTitles =
    {
        new[] { "So close", "Almost there", "Not quite" },
        new[] { "Good start!", "Getting there!", "Nearly!" },
        new[] { "All home!", "Nice work!", "Well done!" },
        new[] { "Solved!", "Great plan!", "Nailed it!" },
        new[] { "Genius!", "Brilliant!", "Masterful!" },
    };
    static readonly int[] lastEndTitle = { -1, -1, -1, -1, -1 };
    static readonly System.Random titleRandom = new System.Random(); // apart from the game's own randomness
    string endTitle;

    string EndTitle(int stars, bool purple)
    {
        if (endTitle != null) return endTitle;
        int group = purple ? 4 : stars;
        var titles = EndTitles[group];
        int pick;
        do pick = titleRandom.Next(titles.Length); while (titles.Length > 1 && pick == lastEndTitle[group]);
        lastEndTitle[group] = pick;
        return endTitle = titles[pick];
    }

    // the end window's short line: a tip toward the next star, or a cheer
    string EndNote(int stars, bool purple, bool isLast)
    {
        string note =
            stars == 3 ? (purple ? (hints.Presses > 0 ? "You found the best plan with only a few hints!" : "You found the best plan on your own!") : "Now try it with fewer hints?")
            : stars == 2 ? Tip(level.bestPlanHint)
            : Tip(level.finishHint); // levels where delivering everyone needs the trick
        if (level.starsToPass > 1 && stars < level.starsToPass && !isLast) // Next stays locked past 1 star: say why
        {
            string unlock = $"Earn {level.starsToPass} stars to unlock the next level.";
            note = note == null ? unlock : note + "\n" + unlock;
        }
        if (isLast && stars > 0)
        {
            string last = FinaleAfter(stars) ? "All levels done!" : null;
            if (last != null) note = note == null ? last : note + "\n" + last;
        }
        return note;
    }

    static string Tip(string hint) => string.IsNullOrEmpty(hint) ? null : "Tip: " + hint;
}
