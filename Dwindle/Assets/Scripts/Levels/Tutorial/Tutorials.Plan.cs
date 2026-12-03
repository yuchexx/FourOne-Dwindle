using System;
using System.Collections.Generic;
using UnityEngine;

// the plan's guided levels: "FirstLevel" (Level 1: tiles, move, take back, score) and "PlusCombo" (Level 3: the + and
// a combo, with what happens if one arrives alone or picks the wrong way). "do it" steps (TutorialStep.doneWhen) have
// no button: the player does the thing and the guide moves on. think guides are in Tutorials.For
public static partial class Tutorials
{
    // HUD parts the old Target list doesn't have
    static Func<RectTransform> Score(GameManager game) => () => game.hud.scoreText != null ? game.hud.scoreText.rectTransform : null;
    static Func<RectTransform> Redo(GameManager game) => () => game.hud.redoButton != null ? (RectTransform)game.hud.redoButton.transform : null;
    // the level title's text only (its object is wider than the words): a helper rect kept over the text's bounds
    static RectTransform titleBounds;
    static Func<RectTransform> TitleText(GameManager game) => () =>
    {
        var t = game.hud != null ? game.hud.levelTitleText : null;
        if (t == null) return null;
        if (titleBounds == null || titleBounds.parent != t.transform)
        {
            titleBounds = (RectTransform)new GameObject("TitleBounds", typeof(RectTransform)).transform;
            titleBounds.SetParent(t.transform, false);
        }
        var b = t.textBounds;
        titleBounds.anchorMin = titleBounds.anchorMax = t.rectTransform.pivot; // textBounds are around the pivot
        titleBounds.pivot = new Vector2(0.5f, 0.5f);
        titleBounds.anchoredPosition = b.center; titleBounds.sizeDelta = b.size;
        return titleBounds;
    };

    // a box around something with room on each side (x across, y up and down): a helper rect kept over it
    static readonly Dictionary<string, RectTransform> pads = new();
    static Func<RectTransform> Padded(Func<RectTransform> of, float x, float y) => () =>
    {
        var t = of();
        if (t == null) return null;
        string key = t.GetInstanceID() + "/" + x + "/" + y;
        if (!pads.TryGetValue(key, out var p) || p == null)
        {
            p = (RectTransform)new GameObject("PaddedBox", typeof(RectTransform)).transform;
            p.SetParent(t, false);
            pads[key] = p;
        }
        p.anchorMin = Vector2.zero; p.anchorMax = Vector2.one; p.offsetMin = new Vector2(-x, -y); p.offsetMax = new Vector2(x, y);
        return p;
    };

    // a game screen object and everything shown inside it (the More menu with its items open)
    static Func<RectTransform>[] HudAll(GameManager game, string path)
    {
        var parts = new List<Func<RectTransform>>();
        for (int i = 0; i < 24; i++)
        {
            int k = i;
            parts.Add(() =>
            {
                var root = Hud(game, path)();
                if (root == null) return null;
                var all = root.GetComponentsInChildren<UnityEngine.UI.Selectable>(false); // its buttons only (the menu's own object is wider)
                return k < all.Length ? (RectTransform)all[k].transform : null;
            });
        }
        return parts.ToArray();
    }

    // a game screen object by name (a path under GameScreen, as in the scene)
    static Func<RectTransform> Hud(GameManager game, string path) => () =>
    {
        var screen = game.hud != null && game.hud.levelTitleText != null ? game.hud.levelTitleText.transform.parent : null;
        var t = screen != null ? screen.Find(path) : null;
        return t != null && t.gameObject.activeInHierarchy ? (RectTransform)t : null;
    };

    static bool Is(GameAction a, GameActionKind kind, TileType tile) => a.kind == kind && a.tile == tile;
    static bool At(GameAction a, int x, int y) => a.square == new Vector2Int(x, y);

    // ---- Level 1: Level5's board, its straight starting free in the top row ----

    // the score history panel (shown while the score is hovered, or held open at the level's end)
    static Func<RectTransform> History(GameManager game) => () => game.hud != null && game.hud.scoreHistory != null && game.hud.scoreHistory.gameObject.activeInHierarchy ? game.hud.scoreHistory : null;

    // the Settings window (its Box), or a part of it by name (e.g. CloseButton)
    static Func<RectTransform> SettingsPart(GameManager game, string name) => () =>
    {
        var panel = game.menu?.settings?.panel;
        var box = panel != null ? panel.transform.Find("Box") : null;
        if (box == null) return null;
        var t = name == null ? box : box.Find(name);
        return t != null && t.gameObject.activeInHierarchy ? (RectTransform)t : null;
    };

    // the Show tile removal row: the row and each of its children (its title, description and switch)
    static Func<RectTransform>[] BreaksRow(GameManager game)
    {
        RectTransform Row() => game.menu?.settings?.showBreaksToggle != null ? (RectTransform)game.menu.settings.showBreaksToggle.transform : null;
        var parts = new List<Func<RectTransform>> { Row };
        for (int i = 0; i < 6; i++) { int k = i; parts.Add(() => Row() != null && k < Row().childCount ? Row().GetChild(k) as RectTransform : null); }
        return parts.ToArray();
    }

    static bool SettingsOpen(GameManager game) =>
        game.menu != null && game.menu.settings != null && game.menu.settings.panel != null && game.menu.settings.panel.activeInHierarchy;

    // the screen tour's boxes
    static (Func<RectTransform>[] parts, string text)[] TourBoxes(GameManager game) => new[]
    {
        (new[] { Hud(game, "HomeButton"), TitleText(game) }, "Pause menu"),
        (new[] { Padded(Score(game), 14f, 4f) }, "Hover score\nto see details"),
        (HudAll(game, "MoreMenu"), "Rules\n& settings"),
        (new[] { Target.Hint(game) }, "Hints\nfor help"),
        (new[] { Target.Supply(game) }, "Tile supply"),
        (new[] { Target.Undo(game), Redo(game), Hud(game, "Restart") }, "Controls\nfor placing"),
    };

    // Level 1, before the tiles pop-up: the screen, a box around each HUD group, a short line outside it
    public static List<TutorialStep> ScreenTour(GameManager game) => new()
    {
        new TutorialStep
        {
            text = "Check the game screen.",
            dim = true, // only this step darkens the rest
            labels = TourBoxes(game),
            bubble = BubbleSide.TopLeft,
            bubbleUnderLabel = 0, // under "PAUSE MENU", lined up with its box
            align = new[] { (0, 'L', 2), (2, 'B', 4), (3, 'B', 4), (5, 'B', 4), (1, 'R', 5) }, // pause box left = Rules box left; bottom boxes level with the tiles box; score box right = controls box right
            onShow = () => game.hud.HoldMoreMenu(true), // the More menu open, so its box shows what's inside
            onDone = () => game.hud.HoldMoreMenu(false),
            ownSkip = true, // one box: no Skip by the title
        },
    };

    static List<TutorialStep> FirstLevel(GameManager game) => new()
    {
        // read: Red's start and its ring, each boxed with its own small guide box saying what it is
        new TutorialStep
        {
            text = "Look at Red and the ring\nof the same color.\nBring Red to its ring.",
            labels = new[]
            {
                (new[] { Target.Object(game, "Red") }, "Red starts here."),
                (new[] { Target.Ring(game, "Red") }, "The ring is where it goes."),
            },
            labelsAsBoxes = true, // small guide boxes, not capital lines
            labelSides = "AR", // Red's above its box; the ring's right of it, on one line
            bubble = BubbleSide.TopLeft,
            onShow = () => game.PauseControls(true), // Undo, Redo, Restart and Hint paused from here till the score
        },
        // do: move the free straight next to the start (a right-click on it is undone too)
        new TutorialStep
        {
            text = "Move (click or drag)\nthe tile on the board\nnext to Red.",
            targets = new[] { Target.Cell(game, 0, 0, 1), Target.Cell(game, 0, 0, 0) },
            bubble = BubbleSide.Left, bubbleBy = new[] { Target.Cell(game, 0, 0, 1) }, // left of the free tile, not the top-left to-do spot
            keepSide = true,
            doneWhen = a => Is(a, GameActionKind.PlaceTile, TileType.StraightH) && At(a, 0, 0),
            wrong = a => a.kind == GameActionKind.PlaceTile || Is(a, GameActionKind.TakeBack, TileType.StraightH) ? "Put it right next to Red." : null,
        },
        // read: locked
        new TutorialStep
        {
            text = "Look at this tile:\nRed has gone over it.\n\nObjects travel right away\nwhen the road ahead is open.\nSince this tile has been traveled,\nyou can't move it anymore.",
            bubbleWidth = -1f, // as wide as its longest line: no wrapping
            targets = new[] { Target.Cell(game, 0, 0, 0) },
            bubble = BubbleSide.Left, bubbleBy = new[] { Target.Cell(game, 0, 0, 0) }, keepSide = true, // left of the tile
            delay = 1.2f, // Red moves first
            onDone = () => game.TutorialPlace(0, 1, 0, TileType.CornerES), // a tile with no opening toward Red
        },
        // read: the X on Red (stuck)
        new TutorialStep
        {
            text = "See the X on Red?\nIt means Red is stuck:\nit can't go any further.",
            targets = new[] { Target.Object(game, "Red") },
            bubble = BubbleSide.Above, bubbleBy = new[] { Target.Object(game, "Red") },
            keepSide = true,
            delay = 0.5f, // Red stops first
        },
        // do: take the blocking tile back
        new TutorialStep
        {
            text = "Because this tile blocks Red.\n\nPut it back in your supply:\nright-click it, or drag or click it back.",
            bubbleWidth = -1f, // as wide as its longest line: breaks only at its line breaks
            targets = new[] { Target.Cell(game, 0, 1, 0), Target.Supply(game) },
            bubble = BubbleSide.Right, bubbleBy = new[] { Target.Cell(game, 0, 1, 0) }, // right of the blocking tile, not the top-left to-do spot
            keepSide = true,
            until = () => game.TilesLeft(TileType.CornerES) > 0, // back in the supply (a move elsewhere doesn't count)
            wrong = a => a.kind == GameActionKind.PlaceTile ? "Put it back in your supply." : null,
        },
        // read: the road is clear, so the X on Red is gone
        new TutorialStep
        {
            text = "With the road ahead open,\nthe X on Red is gone.",
            targets = new[] { Target.Object(game, "Red") },
            bubble = BubbleSide.Left, bubbleBy = new[] { Target.Object(game, "Red") }, keepSide = true, // left of Red, not the slot too
            labels = new[] { (new[] { Target.Slot(game, TileType.CornerES) }, "Back in your supply!") },
            labelsAsBoxes = true, // its own guide box
            labelSides = "A",     // above the returned tile's slot
        },
        // do: finish Red's road (the coach takes over once both squares are filled, so it can pause on the removal)
        new TutorialStep
        {
            text = "Now finish Red's road.",
            until = () => game.TileAt(0, 1, 0) != null && game.TileAt(0, 1, 1) != null,
            // a tile off Red's road, or one that doesn't fit it: undone, "try again" (so Red can't end up stuck)
            wrong = a => a.kind == GameActionKind.PlaceTile && !((At(a, 1, 0) && a.tile == TileType.CornerWN) || (At(a, 1, 1) && a.tile == TileType.StraightV))
                ? "That won't get Red to its ring.\nTry again!" : null,
        },
    };

    // after the road: the game pauses as Red's tile is removed, boxes that square, then Settings, before the level ends
    static TutorialCoach FirstLevelCoach(GameManager game) => new()
    {
        onAction = a => a.kind == GameActionKind.Delivered ? CoachReply.Done : CoachReply.None,
        removalSteps = (arrival, together) => !arrival.broke ? null : new List<TutorialStep>
        {
            new TutorialStep
            {
                text = "Look at Red's road: one tile is gone.\nThat's because Red was delivered,\nand each delivery removes one tile it used.",
                bubbleWidth = -1f, // as wide as its longest line: no wrapping
                bubble = BubbleSide.Right, // right of the tile, off the board
                targets = new[] { Target.Cell(game, arrival.board, arrival.square.x, arrival.square.y) },
                delay = 0.3f, // the tile is seen to go first
            },
            new TutorialStep
            {
                text = "Turn this on to see which tile\nwill go, or off if you don't want to.",
                targets = BreaksRow(game),
                labels = new[] { (new[] { SettingsPart(game, "CloseButton") }, "Close Settings when done,\nor click outside it.") },
                labelsAsBoxes = true, // its own guide box, left of the close button
                bubble = BubbleSide.Right,
                bubbleBy = new[] { SettingsPart(game, null) }, // right of the Settings window
                keepSide = true,
                onShow = () => { game.menu?.ShowSettings(); game.menu?.settings?.ShowPageOf(game.menu.settings.showBreaksToggle); }, // Settings opened on its Help page
                until = () => !SettingsOpen(game),
                hideWhen = () => game.menu?.settings?.showBreaksToggle != null && !game.menu.settings.showBreaksToggle.gameObject.activeInHierarchy, // another tab: hidden till Help is back
            },
        },
    };

    // the unused row, and each tile type that still has tiles in the dock
    static Func<RectTransform>[] UnusedTargets(GameManager game, Func<RectTransform> row)
    {
        var list = new List<Func<RectTransform>> { row };
        foreach (var t in Tiles.SupplyOrder) if (game.TilesLeft(t) > 0) { var tt = t; list.Add(Target.Slot(game, tt)); }
        return list.ToArray();
    }

    // at the level's end: the score, each step boxing its own row in the history (Back and Next), then a well done
    static List<TutorialStep> FirstLevelEnd(GameManager game)
    {
        var log = game.hud.GetScoreLog(); // newest first, as the history shows it
        int delivered = log.FindIndex(e => e.objects != null && !e.combo);
        int unused = log.FindIndex(e => e.label != null && e.label.Contains("unused"));
        var deliveredRow = Target.ScoreRow(game, Mathf.Max(0, delivered));
        var unusedRow = Target.ScoreRow(game, Mathf.Max(0, unused));
        var steps = new List<TutorialStep>
        {
            new TutorialStep
            {
                text = "Let's look at the score!",
                targets = new[] { Score(game), History(game) }, // the score and its history, boxed together
                bubbleBy = new[] { History(game) },
                alignTop = Score(game), // its top level with the score's
                bubble = BubbleSide.Left,
                onShow = () => game.PauseControls(false), // the guide's pause is over
            },
            new TutorialStep
            {
                text = $"+{game.pointsPerDelivery} for the delivery.",
                backable = true,
                targets = new[] { Target.Ring(game, "Red"), deliveredRow },
                bubbleBy = new[] { History(game) }, // left of the whole history, not over it
                bubble = BubbleSide.Left,
                pops = new[] { new TutorialPop { text = $"+{game.pointsPerDelivery}", near = new[] { Target.Ring(game, "Red") } } },
            },
        };
        if (unused >= 0)
            steps.Add(new TutorialStep
            {
                text = "Look at the tiles you didn't use:\neach one is worth +75\nonce everyone is delivered.",
                targets = UnusedTargets(game, unusedRow), // the row, and each tile still in the dock
                bubbleBy = new[] { History(game) },
                bubble = BubbleSide.Left,
                backable = true,
            });
        steps.Add(new TutorialStep { text = "Well done!\nYou finished Level 1.", buttonText = "Next level", buttonIcon = "nextlvl", onDone = game.MarkGuideDone }); // the guide ran to its end
        return steps;
    }


    // ---- Level 3: the + on 2x2, Red up the left column turns W, Blue along the top row turns N; the + is at (0,1) ----

    static readonly Dictionary<string, Dir> PlusWays = new() { { "Red", Dir.W }, { "Blue", Dir.N } };
    static bool plusBreakShown; // this run: the + break was explained

    // do: the box goes as soon as the first tile is placed (nothing boxed, as Level 1's do steps)
    static List<TutorialStep> PlusCombo(GameManager game)
    {
        plusBreakShown = false;
        return new()
        {
            new TutorialStep
            {
                text = "Try it on your own:\nget Red and Blue to their rings.",
                onShow = () => { game.PauseStuckNotice(true); game.HoldEarnedFlash(true); game.PauseHint(true); }, // no stuck notice; the + flash waits for the score; Hint paused (the guide says what to do)
                doneWhen = a => a.kind == GameActionKind.PlaceTile,
            },
        };
    }

    // the first arrows in Level 3 (do it): how to pick a way, the arrows framed; any pick ends it (the coach judges it)
    public static List<TutorialStep> ArrowKeys(GameManager game, List<Dir> ways, string objectName)
    {
        var arrows = new List<Func<RectTransform>>();
        foreach (var w in ways) arrows.Add(Target.Arrow(game, w));
        // by each framed arrow, a box in the tutorial color as big as the arrow's frame, with its key's letter (W A S D)
        // in black, on the arrow's outer side: above the up arrow, right of the right one, and so on
        var keys = new List<SidePicture>();
        foreach (var w in ways)
        {
            string letter = w switch { Dir.N => "W", Dir.E => "D", Dir.S => "S", _ => "A" };
            keys.Add(new SidePicture
            {
                by = Target.Arrow(game, w),
                side = w switch { Dir.N => BubbleSide.Above, Dir.S => BubbleSide.Below, Dir.W => BubbleSide.Left, _ => BubbleSide.Right },
                frameSize = true,
                gapScale = 0.5f, // half the usual distance from the arrow's frame
                draw = box =>
                {
                    var t = UIBuilder.NewText("Letter", box, letter, 24f, Color.black);
                    UIBuilder.Fill(t.rectTransform); // fills its picture area: as big as the arrow itself
                    t.alignment = TMPro.TextAlignmentOptions.Center;
                    t.fontStyle = TMPro.FontStyles.Bold;
                    t.enableAutoSizing = true; t.fontSizeMin = 8f; t.fontSizeMax = 200f; // as big as that area allows: about the arrow's size
                },
            });
        }
        return new()
        {
            new TutorialStep
            {
                text = "Pick a way: click an arrow,\nor use the keys.",
                sidePictures = keys.ToArray(),
                targets = arrows.ToArray(),
                bubble = BubbleSide.Below, keepSide = true, bubbleWidth = -1f, // the text right under the arrows and their key boxes, as wide as its lines
                centerOn = new[] { Target.Object(game, objectName) }, // centred left to right on the waiting object
                until = () => arrows.TrueForAll(a => a() == null), // picked before it showed (it waited behind another box): it ends
                doneWhen = a => a.kind == GameActionKind.ChooseDirection,
            },
        };
    }

    // as Level 1's slips: a wrong arrow, or one delivered alone, is undone for the player with a red box
    // (a lone delivery's first time has the break step before it); the undo jumps back, no rewind shown
    static TutorialCoach PlusComboCoach(GameManager game) => new()
    {
        undoNoteFor = a => a.kind == GameActionKind.ChooseDirection ? "Wrong way: each object heads to its own ring."
            : "Delivering only one object first removes\nthe + tile needed by the other object.\nPlace the + last to deliver both at the same time.",
        onAction = a =>
        {
            if (a.kind == GameActionKind.ChooseDirection && a.objectName != null && PlusWays.TryGetValue(a.objectName, out var way) && a.direction != way)
                return CoachReply.Undo;
            if (a.kind != GameActionKind.Delivered || a.arrivals == null) return CoachReply.None;
            if (a.arrivals.Length >= 2) return CoachReply.Done;
            return CoachReply.Undo; // the other can't get there now: the placement is undone
        },
        // as Level 1's: the game pauses as the + breaks, its square boxed, the box right of the board. the first lone
        // delivery explains the break; the combo says good call (the break part only if not explained yet)
        removalSteps = (arrival, together) =>
        {
            if (!arrival.broke || arrival.brokenTile != TileType.Cross) return null;
            bool both = together != null && together.Length >= 2;
            if (!both && plusBreakShown) return null; // later lone deliveries: the red box only
            string text = both
                ? (plusBreakShown
                    ? "Good call: you delivered both at the same time!\nIf only one arrives, the + breaks for the other."
                    : "Good call: you delivered both at the same time!\nEach delivery removes one tile it used.\nThe + is needed by both, so it goes first.\nIf only one arrives, the + breaks for the other.")
                : $"{arrival.objectName} is delivered, so one tile it used is removed.\nThe + is needed by both, so it goes first:\nnow {(arrival.objectName == "Red" ? "Blue" : "Red")} can't get through.\nTry again: place the + last\nto deliver both at the same time.";
            plusBreakShown = true;
            return new List<TutorialStep>
            {
                new TutorialStep
                {
                    text = text,
                    bubbleWidth = -1f, // as wide as its longest line: no wrapping (e.g. "... is removed." on one line)
                    bubble = BubbleSide.Right,
                    targets = new[] { Target.Cell(game, arrival.board, arrival.square.x, arrival.square.y) },
                    delay = 0.3f, // the tile is seen to go first
                },
            };
        },
    };

    // at the level's end, as Level 1's: the score, the deliveries, the combo, the earned + as the unused tile, well done
    static List<TutorialStep> PlusComboEnd(GameManager game)
    {
        var log = game.hud.GetScoreLog(); // newest first
        var deliveredRows = new List<Func<RectTransform>>();
        for (int i = 0; i < log.Count; i++) if (log[i].objects != null && !log[i].combo) deliveredRows.Add(Target.ScoreRow(game, i));
        int combo = log.FindIndex(e => e.combo && e.objects != null);
        int unused = log.FindIndex(e => e.label != null && e.label.Contains("unused"));
        Func<RectTransform> red = Target.Ring(game, "Red"), blue = Target.Ring(game, "Blue");
        deliveredRows.InsertRange(0, new[] { red, blue });
        var steps = new List<TutorialStep>
        {
            new TutorialStep
            {
                text = "Let's look at the score!",
                targets = new[] { Score(game), History(game) },
                bubbleBy = new[] { History(game) },
                alignTop = Score(game),
                bubble = BubbleSide.Left,
            },
            new TutorialStep
            {
                text = $"+{game.pointsPerDelivery} for each delivery.",
                backable = true,
                targets = deliveredRows.ToArray(),
                bubbleBy = new[] { History(game) },
                bubble = BubbleSide.Left,
                pops = new[] { new TutorialPop { text = $"+{game.pointsPerDelivery}", near = new[] { red } }, new TutorialPop { text = $"+{game.pointsPerDelivery}", near = new[] { blue } } },
            },
        };
        if (combo >= 0)
            steps.Add(new TutorialStep
            {
                text = $"Look at this line:\nRed and Blue arrived together.\nThat's a combo,\nworth +{game.comboPointsPerObject} more each.",
                backable = true,
                targets = new[] { red, blue, Target.ScoreRow(game, combo) },
                bubbleBy = new[] { History(game) },
                bubble = BubbleSide.Left,
                pops = new[] { new TutorialPop { text = $"+{game.comboPointsPerObject}", near = new[] { red } }, new TutorialPop { text = $"+{game.comboPointsPerObject}", near = new[] { blue } } },
            });
        // one step, two boxes: the earned + in the dock (its own box above it, no buttons) and its +75 line (the
        // main box beside the score history, with Back and Next)
        const string plusText = "Look at your supply:\nthere's an extra +.\nThe combo earned it.";
        if (unused >= 0)
            steps.Add(new TutorialStep
            {
                text = "Look at this line:\nthe extra + is unused,\nso it's worth +75.",
                backable = true,
                targets = new[] { Target.ScoreRow(game, unused), Target.Slot(game, TileType.Cross) },
                bubbleBy = new[] { History(game) },
                bubble = BubbleSide.Left,
                labels = new[] { (new[] { Target.Slot(game, TileType.Cross) }, plusText) },
                labelsAsBoxes = true,
                labelSides = "A", // above the + slot
                onShow = () => game.FlashEarnedPlus(0.4f),
            });
        else
            steps.Add(new TutorialStep
            {
                text = plusText,
                backable = true,
                targets = new[] { Target.Slot(game, TileType.Cross) },
                bubble = BubbleSide.Above,
                onShow = () => game.FlashEarnedPlus(0.4f),
            });
        steps.Add(new TutorialStep
        {
            text = "Well done!\nYou finished Level 3.", buttonText = "Next level", buttonIcon = "nextlvl",
            onDone = () => { game.MarkGuideDone(); game.PauseStuckNotice(false); game.PauseHint(false); }, // the guide ran to its end
        });
        return steps;
    }

    // ---- Level 24: doors across boards. one guide box (top left); the linked doors framed, one pair at a time, in turn ----

    // every board's frame (the boards together)
    static Func<RectTransform>[] Frames(GameManager game)
    {
        var list = new List<Func<RectTransform>>();
        for (int i = 0; i < game.BoardCount; i++) { int k = i; list.Add(() => game.BoardFrameRect(k)); }
        return list.ToArray();
    }

    // the top row of squares on every board (3 wide)
    static Func<RectTransform>[] TopRows(GameManager game)
    {
        var list = new List<Func<RectTransform>>();
        for (int b = 0; b < game.BoardCount; b++) for (int x = 0; x < 3; x++) list.Add(Target.Cell(game, b, x, 2));
        return list.ToArray();
    }

    static List<TutorialStep> DoorsAcross(GameManager game)
    {
        var labels = game.DoorLabels();
        string Pair() => labels.Count == 0 ? null : labels[(int)(Time.unscaledTime / 1.6f) % labels.Count]; // the pair shown now
        string lit = null; // the pair shown with the hover highlight
        void Light(string now)
        {
            if (now == lit) return;
            if (lit != null) game.HighlightDoor(lit, false);
            lit = now;
            if (lit != null) game.HighlightDoor(lit, true);
        }
        Func<RectTransform> End(int which, bool badge) => () => { Light(Pair()); return Pair() == null ? null : game.DoorRect(Pair(), which, badge); };
        return new()
        {
            new TutorialStep
            {
                text = "Now linked doors are on different boards.\nNot every door helps: trace and try!",
                targets = new[] { End(0, false), End(0, true), End(1, false), End(1, true) }, // each end's bar and badge: one frame per door, and the pair lit as on hover
                bubble = BubbleSide.Above, // just above the top row of squares
                bubbleBy = TopRows(game),
                centerOn = new[] { Target.Object(game, "Red"), Target.Ring(game, "Blue") }, // between the red start and the blue ring
                stayPut = true, // it stays put while the pairs take turns
                bubbleWidth = 520f, // two short lines
                buttonText = "Got it",
                onDone = () => { Light(null); game.MarkGuideDone(); },
            },
        };
    }

    // ---- the hint guide after the Hints pop-up: Settings on Show hint rewind, then the Hint guide button ----

    public static List<TutorialStep> HintGuide(GameManager game, HintButton hb)
    {
        var steps = new List<TutorialStep>
        {
            new TutorialStep
            {
                text = "Can turn this off to skip\nthe rewind animation.",
                targets = ToggleRow(game, () => game.menu?.settings?.hintRewindToggle),
                labels = new[] { (new[] { SettingsPart(game, "CloseButton") }, "Close Settings when done,\nor click outside it.") },
                labelsAsBoxes = true, labelSides = "L", // its own guide box, left of the close button
                bubble = BubbleSide.Right, bubbleBy = new[] { SettingsPart(game, null) }, keepSide = true, // right of the Settings window, level with the framed row
                alignTop = () => game.menu?.settings?.hintRewindToggle != null ? (RectTransform)game.menu.settings.hintRewindToggle.transform : null,
                bubbleGap = 0.3f, // close to the window
                onShow = () => { game.menu?.ShowSettings(); game.menu?.settings?.ShowPageOf(game.menu.settings.hintRewindToggle); },
                until = () => !SettingsOpen(game),
                hideWhen = () => game.menu?.settings?.hintRewindToggle != null && !game.menu.settings.hintRewindToggle.gameObject.activeInHierarchy, // another tab: hidden till its page is back
                ownSkip = true, // no Skip by the title
            },
        };
        if (hb != null && hb.GuideRect != null)
            steps.Add(new TutorialStep { text = "Press Hint guide to see this again.", targets = new Func<RectTransform>[] { () => hb.GuideRect }, bubble = BubbleSide.Right, keepSide = true, onShow = () => hb.HoldOpen(true), buttonText = "Done", ownSkip = true });
        return steps;
    }

    // a Settings row (its toggle's row) and its parts, framed together
    static Func<RectTransform>[] ToggleRow(GameManager game, Func<UnityEngine.UI.Toggle> toggle)
    {
        RectTransform Row() => toggle() != null ? (RectTransform)toggle().transform : null;
        var parts = new List<Func<RectTransform>> { Row };
        for (int i = 0; i < 6; i++) { int k = i; parts.Add(() => Row() != null && k < Row().childCount ? Row().GetChild(k) as RectTransform : null); }
        return parts.ToArray();
    }

}
