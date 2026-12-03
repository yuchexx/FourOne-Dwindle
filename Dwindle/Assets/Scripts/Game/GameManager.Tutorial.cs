using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// for the tutorial (TutorialController and Tutorials.cs): what its steps and coaches look at and do on the level.
// objects go by name and squares by their board's own coordinates, as in Levels.cs. part of GameManager
public partial class GameManager
{
    // an object's circle and its ring on this level (Target.Object and Target.Ring frame them); null when the level
    // has no object of that name
    public RectTransform ObjectRect(string name) => Named(name)?.view.Rect;
    public RectTransform RingRect(string name) { var o = Named(name); return o != null ? (RectTransform)o.dest.transform : null; }
    MovingObject Named(string name) => objects?.Find(o => o.spec.name == name);

    // a board's square (its cell, with or without a tile), as (board, x, y) as in Levels.cs; null off the boards
    public RectTransform CellRect(int boardIndex, int x, int y)
    {
        var p = level.At(boardIndex, x, y);
        var cell = board.Cells != null && board.InGrid(p) ? board.Cells[p.x, p.y] : null;
        return cell?.view != null ? (RectTransform)cell.view.transform : null;
    }

    // a door's bar, or its letter's badge (see BoardView.DoorPart)
    public RectTransform DoorRect(string label, int which, bool badge) => board.DoorPart(label, which, badge);
    public List<string> DoorLabels() => level == null ? new List<string>() : level.doors.Select(d => d.label).Distinct().ToList(); // each door pair's letter
    // the open level's object names in a text (Red, Blue...) as the colors they show now (Pink, Purple...), all in one pass
    public string ColorNames(string text)
    {
        if (level == null || string.IsNullOrEmpty(text) || level.objects.Count == 0) return text;
        var names = level.objects.ToDictionary(o => o.name, o => ObjectColors.Name(o.color));
        var pattern = @"\b(" + string.Join("|", names.Keys.Select(System.Text.RegularExpressions.Regex.Escape)) + @")\b";
        return System.Text.RegularExpressions.Regex.Replace(text, pattern, m => names[m.Value]);
    }
    public void HighlightDoor(string label, bool on) => board.SetDoorHighlight(label, on); // both ends lit, as under the mouse
    public RectTransform BoardFrameRect(int i) => board.BoardFrame(i);
    public int BoardCount => level == null ? 0 : level.boards.Count;

    // how many of a tile type are left in the supply
    public int TilesLeft(TileType t) => inventory != null ? inventory.GetValueOrDefault(t) : 0;

    // for the tutorial: the tile on a board's square (as in Levels.cs), or null
    public TileType? TileAt(int boardIndex, int x, int y) { var c = level.At(boardIndex, x, y); return Cells[c.x, c.y].tile; }

    // while held, a level that's over doesn't end: no end window, no stuck notice, no result saved. for a coach about
    // to reset the level (ReloadLevel), so the attempt it throws away doesn't count as played. LoadLevel lets go
    bool levelEndHeld;
    public void HoldLevelEnd(bool hold) { levelEndHeld = hold; if (!hold && !levelOver && !busy && level != null) CheckLevelEnd(); } // a level end skipped while held is checked again
    public void ClearLevelEndHold() => levelEndHeld = false; // let go without checking (the level is about to reload)

    // called as each object a placement delivered breaks its tile (gone from the board already), one at a time, with
    // the names of everyone that placement delivered; true holds the deliveries there (the next tile, the combo, the
    // Delivered report) until ReleaseRemoval, so a step can show that tile. LoadLevel lets go of a hold
    public System.Func<Arrival, string[], bool> onRemoval;
    bool removalHeld;
    public void ReleaseRemoval() => removalHeld = false;

    // while held, delivering together doesn't flash the + slot (the earned flash) right away: the tutorial plays it
    // later with FlashEarnedPlus, once a step frames the slot. LoadLevel lets go
    bool earnedFlashHeld;
    bool earnedFlashOwed; // a + was earned while held: the flash still has to play
    public void HoldEarnedFlash(bool hold) => earnedFlashHeld = hold;

    // the earned flash on the + slot, `delay` seconds from now; it lets go of the hold too
    public void FlashEarnedPlus(float delay)
    {
        earnedFlashHeld = false;
        earnedFlashOwed = false;
        StartCoroutine(FlashEarnedLater(delay));
    }

    IEnumerator FlashEarnedLater(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        hud.FlashSlot(TileType.Cross, hud.earnedFlashColor);
    }

    // ---- the Tutorial button, top left, just right of the level's title, on levels with a tutorial ----

    // made from code the first time it's needed, beside the title: a rectangle like the tutorial's own Next button
    // (the Style's Button Size, the palette's Tutorial yellow, a dark bold label at Next's size), so it reads as the
    // tutorial's. its click plays the tutorial again (ReplayTutorial)
    Button tutorialButton;
    const float TitleButtonGap = 24f; // the first button (Tutorial, or Skip without it) from the end of the title's text: a little past the guide's box around the title
    const float ButtonGap = 16f;      // Skip from the Tutorial button

    bool MakeTutorialButton()
    {
        if (tutorial == null || hud == null || hud.levelTitleText == null) return false;
        var style = tutorial.style;

        var go = new GameObject("TutorialButton", typeof(RectTransform), typeof(Image), typeof(Button));
        var rt = (RectTransform)go.transform;
        rt.SetParent(hud.levelTitleText.transform.parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = style.buttonSize;
        var background = go.GetComponent<Image>();
        background.color = UIPalette.Current.tutorial;
        tutorialButton = go.GetComponent<Button>();
        tutorialButton.targetGraphic = background;
        tutorialButton.onClick.AddListener(ReplayTutorial);

        var label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        label.rectTransform.SetParent(rt, false);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
        label.text = "Tutorial";
        label.fontSize = style.fontSize * 0.85f; // as Next's
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = TutorialOverlay.NextTextColor;
        label.raycastTarget = false;

        go.SetActive(false);
        return true;
    }

    // the Skip button: the Tutorial button's look with "Skip" (as narrow as its word, with the same side room), right of the
    // Tutorial button (or of the title when that isn't there), only while a guide of the level is going on. on its own
    // canvas above the guide's dim, so it can be clicked during a guide
    Image skipButton;
    TextMeshProUGUI skipLabel;
    bool MakeSkipButton()
    {
        if (tutorial == null || hud == null || hud.levelTitleText == null) return false;
        var style = tutorial.style;
        var holder = new GameObject("SkipTutorial", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        var hrt = (RectTransform)holder.transform;
        hrt.SetParent(hud.levelTitleText.transform.parent, false);
        hrt.anchorMin = hrt.anchorMax = new Vector2(0.5f, 0.5f);
        hrt.pivot = new Vector2(0f, 0.5f); // placed by its left edge
        var canvas = holder.GetComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = 460; // above the guide's dim (and the hint tooltip's 450)

        var go = new GameObject("SkipButton", typeof(RectTransform), typeof(Image), typeof(Button));
        var rt = (RectTransform)go.transform;
        rt.SetParent(hrt, false);
        UIBuilder.Fill(rt);
        skipButton = go.GetComponent<Image>();
        skipButton.color = UIPalette.Current.tutorial;
        var button = go.GetComponent<Button>();
        button.targetGraphic = skipButton;
        button.onClick.AddListener(() => { if (tutorial != null) tutorial.Skip(this, levelIndex); });

        skipLabel = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        skipLabel.rectTransform.SetParent(rt, false);
        UIBuilder.Fill(skipLabel.rectTransform);
        skipLabel.fontSize = style.fontSize * 0.85f; // as the Tutorial button's
        skipLabel.fontStyle = FontStyles.Bold;
        skipLabel.alignment = TextAlignmentOptions.Center;
        skipLabel.color = TutorialOverlay.NextTextColor;
        skipLabel.raycastTarget = false;
        if (tutorialButton != null && tutorialButton.GetComponentInChildren<TextMeshProUGUI>() is TextMeshProUGUI t) skipLabel.font = t.font;

        // the Tutorial button's side room around its word, around "Skip"
        skipLabel.text = "Tutorial";
        float room = style.buttonSize.x - skipLabel.GetPreferredValues("Tutorial").x;
        skipLabel.text = "Skip";
        hrt.sizeDelta = new Vector2(skipLabel.GetPreferredValues("Skip").x + Mathf.Max(0f, room), style.buttonSize.y);
        holder.SetActive(false);
        return true;
    }

    // each frame: shown while a guide of the level goes on (not while a menu it steps aside for is open), its colors in
    // the current theme, Button Gap right of the Tutorial button, or Title Button Gap right of the title's text
    void PlaceSkipButton()
    {
        bool show = tutorial != null && level != null && tutorial.GuideGoing && !tutorial.BoxSkips && !(TutorialOverlay.HideWhile?.Invoke() ?? false); // not while the guide has its own Skip in its box
        if (show && skipButton == null && !MakeSkipButton()) return;
        if (skipButton == null) return;
        var hrt = (RectTransform)skipButton.transform.parent;
        if (hrt.gameObject.activeSelf != show) hrt.gameObject.SetActive(show);
        if (!show) return;
        skipButton.color = UIPalette.Current.tutorial;
        skipLabel.color = TutorialOverlay.NextTextColor;
        Vector3 at; float gap = ButtonGap;
        if (tutorialButton != null && tutorialButton.gameObject.activeSelf)
        {
            var brt = (RectTransform)tutorialButton.transform;
            at = hrt.parent.InverseTransformPoint(brt.TransformPoint(new Vector3(brt.rect.xMax, brt.rect.center.y, 0)));
        }
        else
        {
            var trt = hud.levelTitleText.rectTransform;
            float end = hud.levelTitleText.textBounds.size.x > 0 ? hud.levelTitleText.textBounds.max.x : trt.rect.xMax;
            at = hrt.parent.InverseTransformPoint(trt.TransformPoint(new Vector3(end, trt.rect.center.y, 0)));
            gap = TitleButtonGap;
        }
        hrt.localPosition = new Vector3(at.x + gap, at.y, 0);
    }

    // levels with a tutorial that have earned their button (with tutorials off in Settings it shows without this, see
    // TutorialButtonFor): once one's end window has come up (after its level-end steps, if any), it has been restarted
    // (the Restart button, not a coach's reset), or its tutorial, only one opening step, has been closed (TutorialController) this
    // launch, its button stays
    readonly HashSet<int> tutorialButtonEarned = new HashSet<int>();

    // the level's end window just came up, it's being restarted, or its tutorial (only one opening step) just closed (public
    // for TutorialController): from now on its Tutorial button shows (see LoadLevel)
    public void EarnTutorialButton()
    {
        if (tutorial == null || level == null || !HasGuide(level)) return;
        tutorialButtonEarned.Add(levelIndex);
        ShowTutorialButton(true);
    }

    // for the tutorial: Undo, Redo, Restart and Hint greyed out and not clickable while a guide runs, with a PAUSED tag
    // in the middle of the bottom-right controls and one above Hint
    UnityEngine.UI.Image pausedTag, hintPausedTag;
    public void PauseControls(bool paused)
    {
        var screen = hud != null && hud.levelTitleText != null ? hud.levelTitleText.transform.parent : null;
        if (screen == null) return;
        foreach (var name in new[] { "UndoButton", "RedoButton", "HintButton" }) // Restart stays: it replays an unfinished guide
        {
            var t = screen.Find(name);
            if (t == null) continue;
            var cg = t.GetComponent<CanvasGroup>();
            if (cg == null) { if (!paused) continue; cg = t.gameObject.AddComponent<CanvasGroup>(); }
            cg.alpha = paused ? 0.35f : 1f;
            cg.interactable = cg.blocksRaycasts = !paused;
        }
        // in the screen's own space
        Rect R(RectTransform t) { var c = new Vector3[4]; t.GetWorldCorners(c); var a = screen.InverseTransformPoint(c[0]); var b = screen.InverseTransformPoint(c[2]); return Rect.MinMaxRect(a.x, a.y, b.x, b.y); }
        Rect? Around(params string[] names)
        {
            Rect? u = null;
            foreach (var n in names)
                if (screen.Find(n) is RectTransform t) { var r = R(t); u = u == null ? r : Rect.MinMaxRect(Mathf.Min(u.Value.xMin, r.xMin), Mathf.Min(u.Value.yMin, r.yMin), Mathf.Max(u.Value.xMax, r.xMax), Mathf.Max(u.Value.yMax, r.yMax)); }
            return u;
        }
        var controls = Around("UndoButton", "RedoButton"); // the paused pair: Undo and Redo, centred on them
        if (controls != null) PlaceTag(ref pausedTag, "PausedTag", screen, paused, controls.Value.center, Mathf.Max(90f, controls.Value.width), 0.5f);
        // Hint: over its middle
        var hint = Around("HintButton");
        if (hint != null) PlaceTag(ref hintPausedTag, "HintPausedTag", screen, paused, hint.Value.center, Mathf.Max(90f, hint.Value.width), 0.5f); // over the middle of Hint
    }

    // Hint alone greyed out with its PAUSED tag (Level 3's guide: Undo and Restart stay)
    public void PauseHint(bool paused)
    {
        var screen = hud != null && hud.levelTitleText != null ? hud.levelTitleText.transform.parent : null;
        if (screen == null || !(screen.Find("HintButton") is RectTransform t)) return;
        var cg = t.GetComponent<CanvasGroup>();
        if (cg == null) { if (!paused) return; cg = t.gameObject.AddComponent<CanvasGroup>(); }
        cg.alpha = paused ? 0.35f : 1f;
        cg.interactable = cg.blocksRaycasts = !paused;
        var c = new Vector3[4]; t.GetWorldCorners(c);
        var a = screen.InverseTransformPoint(c[0]); var b = screen.InverseTransformPoint(c[2]);
        var r = Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        PlaceTag(ref hintPausedTag, "HintPausedTag", screen, paused, r.center, Mathf.Max(90f, r.width), 0.5f);
    }

    void PlaceTag(ref UnityEngine.UI.Image tag, string name, Transform screen, bool paused, Vector2 at, float width, float pivotY)
    {
        if (paused && tag == null)
        {
            tag = UIBuilder.NewImage(name, screen, UIPalette.Current.tutorial);
            tag.raycastTarget = false;
            var label = UIBuilder.NewText("Text", tag.transform, "PAUSED", 18, TutorialOverlay.NextTextColor, hud.levelTitleText.font); // the guide boxes' text color (light color version: white)
            label.fontStyle = TMPro.FontStyles.Bold;
            label.alignment = TMPro.TextAlignmentOptions.Center;
            label.raycastTarget = false;
            UIBuilder.Fill(label.rectTransform);
        }
        if (tag == null) return;
        tag.gameObject.SetActive(paused);
        if (!paused) return;
        var rt = tag.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, pivotY);
        rt.sizeDelta = new Vector2(width, 28f);
        rt.localPosition = new Vector3(at.x, at.y, 0f);
        rt.SetAsLastSibling();
    }

    // for the tutorial: the stuck notice held back while a guide runs; off again on every level load
    bool stuckPaused;
    public void PauseStuckNotice(bool paused) => stuckPaused = paused;

    // Settings > Tutorials off mid-guide (TutorialController.TurnOff): everything a guide can hold goes
    public void ReleaseGuideHolds()
    {
        removalHeld = false; // held deliveries go on
        stuckPaused = false;
        if (earnedFlashHeld && earnedFlashOwed) FlashEarnedPlus(0f); // a held + flash plays now, if a + was earned (Skip before any: no flash)
        earnedFlashHeld = earnedFlashOwed = false;
        PauseControls(false);
        PauseHint(false);
        foreach (var d in DoorLabels()) HighlightDoor(d, false);
        var hb = FindAnyObjectByType<HintButton>(); if (hb != null) hb.HoldOpen(false); // a hint guide's held-open drop-down
        HoldLevelEnd(false); // a level end it held back is checked now
    }

    // levels whose guide ran to its very end this launch (a restart before that plays it again from the start)
    public void MarkGuideDone() => Session.MarkGuideDone(levelIndex); // saved
    // for the hint guide: a placement's square in the board's own grid (GameAction gives the board and its local square)
    public Vector2Int GridCell(int board, Vector2Int local) => level.boards[board].origin + local;

    // for the tutorial: a supply tile goes on a square as if the player had put it there (Level 1's blocking tile)
    public void TutorialPlace(int boardIndex, int x, int y, TileType t)
    {
        if (inventory == null || inventory.GetValueOrDefault(t) <= 0) return;
        selected = t;
        PlaceSelected(level.At(boardIndex, x, y));
        selected = null;
        hud.RefreshInventory(inventory, selected);
    }

    // a level with something to replay: a pop-up, a tutorial or a think guide
    static bool HasGuide(LevelData l) => !string.IsNullOrEmpty(l.popup) || !string.IsNullOrEmpty(l.tutorial) || !string.IsNullOrEmpty(l.think);

    // whether the level that's on gets the button: it has a guide, and either tutorials are off in Settings (nothing
    // pops up by itself, so the button is the way in) or it has ended or been restarted before
    bool TutorialButtonFor(int index) =>
        tutorial != null && HasGuide(Levels.All[index])
        && (!Session.showTutorials || tutorialButtonEarned.Contains(index));

    bool openedFromMenu; // this load came from a menu (LoadLevel)
    bool forcePopup; // the Tutorial button: the pop-up shows again, even with tutorials off

    // the pop-ups' canvas and font: the HUD's
    Canvas PopupCanvas => tutorial != null && tutorial.canvas != null ? tutorial.canvas : hud != null && hud.levelTitleText != null ? hud.levelTitleText.canvas : null; // the HUD object itself may sit outside the Canvas
    TMPro.TMP_FontAsset PopupFont => hud != null && hud.levelTitleText != null ? hud.levelTitleText.font : null;

    // on load: the level's pop-up first (Guide me, not seen yet; or the Tutorial button), then its tutorial / think guide
    void StartGuide(int index)
    {
        var lg = Levels.All[index];
        if (Session.showTutorials && openedFromMenu && tutorial != null && !string.IsNullOrEmpty(lg.tutorial) && Session.PopupSeen(index) && !Session.GuideDone(index))
        { tutorial.Forget(index); forcePopup = true; } // left part-way before: the guide starts over, pop-up first (not with tutorials off)
        TutorialOverlay.HideWhile = () => menu != null && ((menu.leaveDialog != null && menu.leaveDialog.panel.activeInHierarchy) || (menu.rulesPopup != null && menu.rulesPopup.activeInHierarchy) || (menu.endWindow != null && menu.endWindow.panel.activeInHierarchy && !endWindowHeld)
            || (menu.settings != null && menu.settings.panel != null && menu.settings.panel.activeInHierarchy && !TutorialOverlay.StepPointsInto(menu.settings.panel.transform))); // Settings opened by the player: above the guide (a step about Settings stays on it)
        TutorialOverlay.ColorNames = ColorNames; // the guides name objects by the colors they show now
        var l = Levels.All[index];
        bool forced = forcePopup; // the Tutorial button: runs even with tutorials off
        bool run = Session.showTutorials || forced;
        bool popup = !string.IsNullOrEmpty(l.popup) && (forced || (Session.showTutorials && !Session.PopupSeen(index))); // the first time, with tutorials on (or the Tutorial button); off: it waits, unseen, for later
        forcePopup = false;
        if (popup && PopupCanvas == null) Debug.LogWarning($"{l.title}: no Canvas found for its \"{l.popup}\" pop-up (set TutorialController's Canvas).");
        if (popup && PopupCanvas != null)
        {
            void LevelsPopup() => LevelPopup.Show(PopupCanvas, l.popup, PopupFont, board, () =>
            {
                Session.MarkPopupSeen(index);
                if (levelIndex != index) return; // left meanwhile
                if ((forced || Session.showTutorials) && tutorial != null) tutorial.TryStart(index, this); // the setting as it is now (it may have changed while the pop-up was up)
                if (string.IsNullOrEmpty(l.tutorial) && string.IsNullOrEmpty(l.think)) EarnTutorialButton(); // only a pop-up: the button can bring it back
            });
            if (l.popup == "tiles") LevelPopup.Show(PopupCanvas, "welcome", PopupFont, board, () => // the welcome first, then the screen tour, before the very first pop-up
            {
                if (levelIndex != index) return;
                if (tutorial != null) tutorial.Play(Tutorials.ScreenTour(this), this, () => { if (levelIndex == index) LevelsPopup(); });
                else LevelsPopup();
            });
            else LevelsPopup();
            return;
        }
        if (run && tutorial != null) tutorial.TryStart(index, this);
    }

    // Settings' Show tutorials just changed: the level that's on gets or loses its button right away
    void RefreshTutorialButton() { if (level != null) ShowTutorialButton(TutorialButtonFor(levelIndex)); }

    // called on every level load (LoadLevel), when a level earns its button, and when Show tutorials changes
    void ShowTutorialButton(bool show)
    {
        if (show && tutorialButton == null && !MakeTutorialButton()) return;
        if (tutorialButton == null) return;
        tutorialButton.gameObject.SetActive(show);
        PlaceTutorialButton();
    }

    void LateUpdate() { PlaceTutorialButton(); PlaceSkipButton(); }

    // each frame, as the title's text (and so its width) changes with the level: its left edge Title Button Gap
    // right of where the text ends, level with the title's middle
    void PlaceTutorialButton()
    {
        if (tutorialButton == null || !tutorialButton.gameObject.activeSelf || hud == null || hud.levelTitleText == null) return;
        var title = hud.levelTitleText;
        var trt = title.rectTransform;
        var brt = (RectTransform)tutorialButton.transform;
        float end = title.textBounds.size.x > 0 ? title.textBounds.max.x : trt.rect.xMax; // no text yet: the title's box
        var at = brt.parent.InverseTransformPoint(trt.TransformPoint(new Vector3(end, trt.rect.center.y, 0)));
        var size = brt.rect.size;
        brt.localPosition = new Vector3(at.x + TitleButtonGap + brt.pivot.x * size.x, at.y + (brt.pivot.y - 0.5f) * size.y, 0);
    }

    // the Tutorial button: the level from the start again, its tutorial from its first step and its coach from the
    // start too, even with tutorials off in Settings
    void ReplayTutorial()
    {
        if (tutorial == null || level == null || !HasGuide(level)) return;
        tutorial.Forget(levelIndex);
        forcePopup = true; // StartGuide shows the pop-up and runs the guide, even with tutorials off
        ReloadLevel();
    }

    public void ReloadLevel() => LoadLevel(levelIndex);

    // Level 3's first arrows: how to pick a way (click or the keys), once per run while its guide is going
    bool arrowKeysShown;
    IEnumerator ArrowKeysSoon(List<Dir> ways, string objectName)
    {
        arrowKeysShown = true;
        yield return null; // the arrows are made first
        if (tutorial != null && !levelOver) tutorial.Play(Tutorials.ArrowKeys(this, ways, objectName), this);
    }
}
