using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// the hint button, this session's progress and the settings. part of GameManager
public partial class GameManager
{
    readonly Hints hints = new Hints();
    bool hintQueued; // the hint button was pressed during a move

    // what the player has done, for matching the board against the best plans (kept by undo's snapshots)
    List<DeliveryRecord> deliveriesSoFar = new List<DeliveryRecord>();
    Dictionary<string, List<ArrowRecord>> arrowsSoFar = new Dictionary<string, List<ArrowRecord>>();
    Vector2Int lastPlaced; // the square placed in the round being played

    public event System.Action HintsChanged; // the hint button and the board's hint overlay should redraw
    public int HintStage => hints.Stage;     // 0 = none yet, 2 = the answer (the number analytics has always sent for it)
    public bool PurpleLost => hints.PurpleLost;
    public int HintLimit => hints.Limit;     // the answer's presses that keep the purple stars

    // the answer (Stage3, named for the old third stage): made at its first press, null before. placedForHints: a placement waiting to be checked
    Stage3 stage3;
    bool placedForHints;
    // the answer's last tile (outlined while it's there; an outlined arrow BoardView keeps)
    Vector2Int? hintSquare;
    Snapshot hintSnap; // the placement it made (Undo can take it away, Redo bring it back)
    HintRunner hintRunner;
    bool hintWorking; // an answer press is rewinding or placing
    bool hintUndo;    // the answer's own undo (the player's Undo waits while it works)
    bool replanHint;  // something went back (an undo, a hint's rewind): the answer picks its plan again once everything is still
    readonly HashSet<string> shownSteps = new HashSet<string>(); // the answer's steps already shown on this attempt
    // the hint button is lit: there's a solution, the level is on, and no answer press is still working (UseHint itself waits out a move)
    public bool HintAvailable => level != null && level.solution != null && !levelOver && !hintWorking;

    // the outlined arrow is still up: a press adds nothing
    public bool AnswerPressFree => hints.Stage >= Hints.Stages && asking != null && board.HintedWay != null;
    // the next press gives up the purple stars (asked first, see HintButton): at the limit (0: the very first), a new step
    public bool AnswerPressCostsPurple => !AnswerPressFree && hints.Presses == hints.Limit && !NextPressFree;

    bool hintConfirmed; // the coming press was OK'd in the "Use this hint?" window
    // the hint button: the answer's next step (during a move it waits till things stop or the arrows show)
    public void UseHint() => UseHint(false);
    public void UseHint(bool confirmed)
    {
        if (confirmed) hintConfirmed = true;
        hintQueued = false;
        if (level == null || level.solution == null || levelOver || hintWorking) { hintConfirmed = false; return; }
        if (busy && asking == null) { hintQueued = true; return; }
        if (hints.Stage == 0) { if (!HintIntroFirst()) StartAnswer(); } // the very first press: the hint guide first
        else AnswerStep();
    }

    void StartAnswer()
    {
        stage3 = new Stage3(level, CurrentState());
        hints.Stage = 2;
        AnswerStep();
    }

    // one answer press: rewinds if needed, then plays a step
    void AnswerStep()
    {
        if (AnswerPressFree) { hintConfirmed = false; return; } // the outlined arrow is still the one to pick
        if (hintRunner == null) hintRunner = gameObject.AddComponent<HintRunner>();
        hintRunner.StartCoroutine(AnswerRoutine());
    }

    IEnumerator AnswerRoutine()
    {
        hintWorking = true;
        if (!OnSomePlan()) CatchHintLoop(); // off the plans right after following the hint's own arrow: that way is dead
        var before = !OnSomePlan() && history.CanUndo ? SaveBeforeHint() : null; // it will rewind: Undo after it brings this back
        // off every best plan: back one step at a time to where one fits (Show hint rewind off: snaps back)
        bool rewound = false, show = Session.showHintRewind;
        for (int guard = 0; guard < 200 && !OnSomePlan() && history.CanUndo; guard++)
        {
            if (!rewound && show && RewindStop() is { } stop) board.ShowRewindSpinner(stop.at); // where it will act, a turning loading ring meanwhile
            rewound = true;
            if (show) yield return new WaitForSecondsRealtime(rewindPause);
            hintUndo = true;
            board.animateUndo = show;
            UndoBy(true);
            board.animateUndo = Session.animateUndo;
            hintUndo = false;
            yield return null;
            while (board.UndoPlaying || (busy && asking == null)) yield return null; // the rewind plays; a resumed round asks again
        }
        if (rewound && show) yield return new WaitForSecondsRealtime(rewindPause);
        board.HideRewindSpinner();
        // the step it will play (so showing it again later is free)
        Dir? way = asking != null ? PlanWay() : null;
        Vector2Int p = default; TileType t = default; Vector2Int? free = null;
        string step = way is Dir w0 ? ArrowKey(asking.Value.o.spec.name, w0) : !busy && PickNextTile(out p, out t, out free, out var tileStep) ? tileStep : null;
        // a new step past the limit that wasn't asked about (the guess before the press was off): asked now; Cancel puts the board back
        bool confirmed = hintConfirmed; hintConfirmed = false;
        if (step != null && !confirmed && !shownSteps.Contains(step) && hints.Presses == hints.Limit && FindAnyObjectByType<HintButton>() is HintButton hb)
        {
            bool? use = null;
            hb.Ask(() => use = true, () => use = false);
            while (use == null) yield return null;
            if (use == false)
            {
                if (before != null && rewound) CancelPress(before);
                hintWorking = false;
                HintsChanged?.Invoke();
                yield break;
            }
        }
        hintWorking = false; // the step itself goes through the game's own placing (which waits while it works)
        bool played = false;
        if (way is Dir w1)
        {
            lastOutlined = step;
            lastOutlinedIn = history.CanUndo ? history.Peek() : null;
            RememberArrowHint(w1);
            board.SetHintedArrow(w1); // the arrow to pick, outlined; the player picks it
            hintSquare = null; hintSnap = null;
            played = true;
        }
        else if (step != null)
        {
            PlaceTile(p, t, free);
            hintSquare = p;
            hintSnap = history.CanUndo ? history.Peek() : null;
            if (hintSnap != null) hintSnap.hinted = true;
            played = true;
        }
        if (before != null && played && history.CanUndo) { before.after = history.Peek(); before.afterPicks = before.after.choices.Count(c => c.answered); hintBefore = before; } // one Undo now takes the whole press back
        if (played && shownSteps.Add(step)) // shown before on this attempt (a wrong pick after it, its tile taken away): free
        {
            hints.Presses++;
            Report(new GameAction { kind = GameActionKind.Hint, hintStage = hints.Stage, answerStep = hints.Presses }); // for analytics
        }
        HintsChanged?.Invoke();
    }

    // a rewinding press, for Undo: the board and history from before it (mid-move: that move's start, plus its placement
    // and picks for Redo to replay), each move's questions and recorded steps as they were (the rewind trims them), lastPlaced
    class BeforeHint
    {
        public Snapshot[] history; public Snapshot board; public Snapshot after; public Snapshot placement; public ChoicePoint[] answers; // after: the history's top once the press was done
        public List<ChoicePoint>[] choices; public List<BoardView.RewindStep>[] steps; public Vector2Int lastPlaced;
        public int afterPicks; // arrows picked in that move when the press was done
    }
    BeforeHint hintBefore;

    BeforeHint SaveBeforeHint()
    {
        var saved = history.Saved();
        var b = asking == null && !busy
            ? new BeforeHint { history = saved, board = Capture() }
            : new BeforeHint { history = saved.Take(saved.Length - 1).ToArray(), board = saved[saved.Length - 1], placement = saved[saved.Length - 1], answers = saved[saved.Length - 1].choices.Where(c => c.answered).ToArray() }; // mid-move: before its placement
        b.choices = b.history.Select(s => new List<ChoicePoint>(s.choices)).ToArray();
        b.steps = b.history.Select(s => s.rewind != null ? new List<BoardView.RewindStep>(s.rewind.steps) : null).ToArray();
        b.lastPlaced = lastPlaced;
        return b;
    }

    // the arrows the hint outlined this attempt (object, its nth pick, where): shown again when that question is back
    // (and the board then: tiles down and deliveries, so a changed board doesn't get an old outline)
    readonly List<(string question, Dir way)> arrowHints = new();
    string QuestionNow()
    {
        var (o, door, _) = asking.Value;
        var key = new System.Text.StringBuilder($"{o.spec.name}|{(arrowsSoFar.TryGetValue(o.spec.name, out var p) ? p.Count : 0)}|{o.pos}|{door?.label}|{deliveriesSoFar.Count}|");
        for (int x = 0; x < Cells.GetLength(0); x++)
            for (int y = 0; y < Cells.GetLength(1); y++)
                if (Cells[x, y]?.tile is TileType t) key.Append(x).Append(',').Append(y).Append(t).Append(';');
        return key.ToString();
    }
    void RememberArrowHint(Dir way)
    {
        var q = QuestionNow();
        arrowHints.RemoveAll(h => h.question == q);
        arrowHints.Add((q, way));
    }
    void ReshowArrowHint()
    {
        if (arrowHints.Count == 0) return;
        var q = QuestionNow();
        foreach (var h in arrowHints)
            if (h.question == q && asking.Value.ways.Contains(h.way)) { board.SetHintedArrow(h.way); return; }
    }

    // the saved moves as they were before the press
    static void PutBackMoves(BeforeHint b)
    {
        for (int i = 0; i < b.history.Length; i++)
        {
            var s = b.history[i];
            s.choices = new List<ChoicePoint>(b.choices[i]);
            if (s.rewind != null && b.steps[i] != null) { s.rewind.steps.Clear(); s.rewind.steps.AddRange(b.steps[i]); }
        }
    }

    // Undo right after a rewinding press: back to before it
    bool UndoHintPress(bool byStep)
    {
        if (hintBefore == null || !history.CanUndo || history.Peek() != hintBefore.after) return false;
        if (byStep && history.Peek().choices.Count(c => c.answered) > hintBefore.afterPicks) return false; // an arrow picked after it goes back first
        var b = hintBefore;
        hintBefore = null;
        PutBackBeforeHint(b);
        ClearRedo();
        RememberRedoHint(b.placement, b.answers); // Redo plays it again (mid-move: after replaying that move)
        UpdateStuck();
        Report(new GameAction { kind = GameActionKind.Undo, undid = GameActionKind.Hint }); // for analytics
        return true;
    }

    // Cancel in the window after a rewind: the board as before the press (mid-move: that move goes to Redo)
    void CancelPress(BeforeHint b)
    {
        PutBackBeforeHint(b);
        ClearRedo();
        if (b.placement != null) redoSteps.Push(new RedoStep { placement = b.placement, answers = b.answers });
    }

    // the board and history from before a rewinding press
    void PutBackBeforeHint(BeforeHint b)
    {
        StopAllCoroutines(); // the round the hint's tile started, if still going
        board.FinishUndo();
        board.ClearChoices();
        ClearRoundMarks();
        board.StopFlashes();
        hud.ResetSlotFlashes();
        busy = false;
        board.HideGhost();
        DropPickedUp();
        stuck = false;
        HideStuckNotice();
        PutBackMoves(b);
        history.PutBack(b.history);
        lastPlaced = b.lastPlaced;
        roundSnapshot = null;
        hintSquare = null; hintSnap = null; lastOutlined = null; // its outline goes (before the redraw Restore makes)
        Restore(b.board);
        replanHint = true; // the answer picks its plan afresh from this board
        hud.RefreshInventory(inventory, selected);
        UpdateStuck();
    }

    // where a rewind would stop, worked out from the saved moves: the newest point a best plan fits (questions newest
    // first, then the board before that move), with the square the hint acts on there and the step's key
    (Vector2Int at, string step)? RewindStop()
    {
        if (stage3 == null) return null;
        var saved = history.Saved();
        for (int i = saved.Length - 1; i >= 0; i--)
        {
            var s = saved[i];
            for (int c = s.choices.Count - 1; c >= 0; c--)
            {
                var ch = s.choices[c];
                if (!ch.answered) continue;
                var st = StateOf(ch.state);
                var at = ch.state.objects[ch.obj].pos;
                var round = s.rewind != null ? s.rewind.placedAt : at;
                if (!stage3.CanFinish(st, round)) continue;
                var name = objects[ch.obj].spec.name;
                var here = new ArrowRecord { square = ch.door == null ? at : (Vector2Int?)null, door = ch.door?.label };
                if (!(stage3.Way(st, name, here, round, true) is Dir d) || !ch.ways.Contains(d)) continue;
                var key = $"arrow {name} {(st.arrows.TryGetValue(name, out var picks) ? picks.Count : 0)} {d}";
                if (!deadWays.Contains(key)) return (at, key);
            }
            var bst = StateOf(s);
            if (!stage3.CanFinish(bst, null)) continue;
            return PickNextTile(new Stage3(level, bst), bst, q => s.tiles[q.x, q.y], q => s.locked[q.x, q.y], s.inventory, s.deliveries.Count, out var p, out _, out _, out var tileKey) ? (p, tileKey) : null;
        }
        return null;
    }

    // a saved board as the plan matcher reads it (as CurrentState does for the live one)
    PlayerState StateOf(Snapshot s)
    {
        var st = new PlayerState
        {
            deliveries = new List<DeliveryRecord>(s.deliveries),
            arrows = s.arrows.ToDictionary(kv => kv.Key, kv => new List<ArrowRecord>(kv.Value)),
            supply = new Dictionary<TileType, int>(s.inventory),
        };
        for (int x = 0; x < s.tiles.GetLength(0); x++)
            for (int y = 0; y < s.tiles.GetLength(1); y++)
                if (s.tiles[x, y] is TileType t) st.tiles[new Vector2Int(x, y)] = t;
        for (int i = 0; i < objects.Count && i < s.objects.Length; i++) st.passed[objects[i].spec.name] = new List<Vector2Int>(s.objects[i].path);
        PlanMatcher.FreeOffPlanTiles(level, st, p => !s.locked[p.x, p.y] && level.startTiles.Any(t => t.cell == p && t.tile == st.tiles[p]));
        return st;
    }

    const float rewindPause = 0.35f; // before each rewind step, and after the last one

    // some best plan can still be finished from here (at an arrow question: and it has a way to pick)
    bool OnSomePlan()
    {
        if (stage3 == null) return true;
        var st = CurrentState();
        if (asking != null)
        {
            if (!stage3.CanFinish(st, lastPlaced) || !(PlanWay() is Dir way)) return false;
            var (o, _, _) = asking.Value;
            return !deadWays.Contains(ArrowKey(o.spec.name, way)); // a way that led straight off every plan before: further back
        }
        return busy || stage3.CanFinish(st, null);
    }

    // loop guard: an outlined way that led off every plan is dead this attempt (rewind past it, its tile waits)
    string lastOutlined; // the last arrow the hint outlined (its step key)
    Snapshot lastOutlinedIn; // the move it was outlined in (a placement since: not the hint's arrow's fault)
    readonly HashSet<string> deadWays = new HashSet<string>(), deferredTiles = new HashSet<string>();
    string ArrowKey(string obj, Dir way) => $"arrow {obj} {(arrowsSoFar.TryGetValue(obj, out var p) ? p.Count : 0)} {way}";

    // off every plan right after following the outlined arrow: that way is dead
    void CatchHintLoop()
    {
        if (lastOutlined == null || !history.CanUndo || history.Peek() != lastOutlinedIn) return; // only right after that move
        var parts = lastOutlined.Split(' '); // arrow <object> <n> <way>
        if (parts.Length != 4 || !arrowsSoFar.TryGetValue(parts[1], out var picks) || !int.TryParse(parts[2], out int n) || picks.Count != n + 1) return;
        if (picks[n].way.ToString() != parts[3]) return; // the player picked another way: a plain mistake, rewound as usual
        deadWays.Add(lastOutlined);
        var top = history.Peek(); // the placement whose round asked it: its tile waits next time
        if (top.rewind != null) deferredTiles.Add($"tile {top.rewind.placedAt} {top.rewind.placed} {top.deliveries.Count}");
        lastOutlined = null;
    }

    // the way the plan goes at the question showing now; null: no best plan from here
    Dir? PlanWay()
    {
        if (asking == null || stage3 == null) return null;
        var (o, door, ways) = asking.Value;
        var here = new ArrowRecord { square = door == null ? o.pos : (Vector2Int?)null, door = door?.label };
        var way = stage3.Way(CurrentState(), o.spec.name, here, lastPlaced, replanHint); // just after an undo: as a fresh pick would
        return way is Dir d && ways.Contains(d) ? way : null;
    }

    // the plan's next tile for this board (tileAt/lockedAt/supply: the live board or a saved one); step: its key
    bool PickNextTile(Stage3 plan, PlayerState st, System.Func<Vector2Int, TileType?> tileAt, System.Func<Vector2Int, bool> lockedAt, Dictionary<TileType, int> supply, int deliveries, out Vector2Int p, out TileType t, out Vector2Int? free, out string step)
    {
        p = default; t = default; free = null; step = null;
        var states = plan.States(st, false, null);
        for (int pass = 0; pass < 2; pass++) // a tile that led into a dead way waits: others first, then it
        for (int i = 0; i < plan.Steps.Count && i < states.Length; i++)
        {
            if (states[i] != StepState.ToDo) continue;
            (p, t) = (plan.Steps[i].square, plan.Steps[i].tile);
            step = $"tile {p} {t} {deliveries}"; // this tile here, before this many deliveries
            if (pass == 0 && deferredTiles.Contains(step)) continue;
            var cell = Cells[p.x, p.y];
            var here = tileAt(p);
            if (cell == null || cell.obstacle || here == t || (here != null && lockedAt(p))) continue;
            free = FreeTileOf(t, p, tileAt, lockedAt);
            if (supply.GetValueOrDefault(t) <= 0 && free == null) continue;
            return true;
        }
        step = null;
        return false;
    }
    bool PickNextTile(out Vector2Int p, out TileType t, out Vector2Int? free, out string step)
    {
        var st = CurrentState();
        FollowBoard(st);
        return PickNextTile(stage3, st, q => Cells[q.x, q.y]?.tile, q => Cells[q.x, q.y]?.locked ?? false, inventory, deliveriesSoFar.Count, out p, out t, out free, out step);
    }

    // places that tile as a click would (a free tile in its way goes back first)
    void PlaceTile(Vector2Int p, TileType t, Vector2Int? free)
    {
        DropPickedUp();
        if (Cells[p.x, p.y].tile != null) OnCellRightClicked(p); // the tile in its way, back to the supply
        if (inventory.GetValueOrDefault(t) > 0)
        {
            var keep = selected;
            selected = t;
            PlaceSelected(p);
            selected = keep != null && inventory.GetValueOrDefault(keep.Value) > 0 ? keep : null;
            hud.RefreshInventory(inventory, selected);
        }
        else if (free != null) OnTileMoved(free.Value, p);
    }

    // a starting tile of this kind still where it started, off every plan and not gone through (Level 1's straight)
    Vector2Int? FreeTileOf(TileType t, Vector2Int not, System.Func<Vector2Int, TileType?> tileAt, System.Func<Vector2Int, bool> lockedAt)
    {
        foreach (var (c, tile) in level.startTiles)
            if (tile == t && c != not && tileAt(c) == t && !lockedAt(c) && !level.solution.families.Any(f => f.squares.Any(a => level.boards[a.at.board].origin + a.at.square == c)))
                return c;
        return null;
    }

    // the step the next press would play, worked out without changing anything (its key; null: can't tell)
    string PredictStep()
    {
        if (stage3 == null) return null;
        if (!OnSomePlan()) return RewindStop()?.step;
        if (asking != null) return PlanWay() is Dir w ? ArrowKey(asking.Value.o.spec.name, w) : null;
        return !busy && PickNextTile(out _, out _, out _, out var key) ? key : null;
    }

    // the next press only shows a step shown before (free, purple or not)
    bool NextPressFree => PredictStep() is string k && shownSteps.Contains(k);

    // the hint guide: the Hints pop-up, then Settings and the Hint guide button (first press only; the button reopens it)
    bool hintIntroShowing;
    public void ShowHintGuide() { if (PopupCanvas != null) LevelPopup.Show(PopupCanvas, "hints", PopupFont, board, null); }
    bool HintIntroFirst()
    {
        if (hintIntroShowing || !Session.showTutorials || Session.HintGuideSeen(Hints.Stages) || PopupCanvas == null || tutorial == null) return false;
        hintIntroShowing = true;
        Session.MarkHintGuideSeen(Hints.Stages);
        var hb = FindAnyObjectByType<HintButton>();
        LevelPopup.Show(PopupCanvas, "hints", PopupFont, board, () =>
            tutorial.Play(Tutorials.HintGuide(this, hb), this, () => { if (hb != null) hb.HoldOpen(false); hintIntroShowing = false; UseHint(); }));
        return true;
    }

    // the board's hints: the outline on the answer's last tile
    void DrawHints()
    {
        if (level == null || board.Cells == null) return;
        if (!busy) FollowBoard(CurrentState()); // mid-round the board is half moved: it's judged once everything has stopped
        Vector2Int? outline = hints.Stage >= Hints.Stages && hintSquare is Vector2Int q && history.Contains(hintSnap) && Cells[q.x, q.y]?.tile != null ? q : null; // gone with its tile, or once undone
        board.ShowHints(outline);
    }

    // the palette changed (a theme color, light mode): redraw the board's hints in it
    void RepaintHints()
    {
        RecolorObjects(); // the objects turn with the theme (before the hints, which use their colors)
        if (tutorialButton != null && tutorialButton.targetGraphic != null) // the Tutorial button too, label included
        {
            tutorialButton.targetGraphic.color = UIPalette.Current.tutorial;
            foreach (var t in tutorialButton.GetComponentsInChildren<TMPro.TMP_Text>(true)) t.color = TutorialOverlay.NextTextColor;
        }
        foreach (var tag in new[] { pausedTag, hintPausedTag }) if (tag != null) { tag.color = UIPalette.Current.tutorial; foreach (var t in tag.GetComponentsInChildren<TMPro.TMP_Text>(true)) t.color = TutorialOverlay.NextTextColor; } // and the PAUSED tags
        if (board != null) board.RepaintTheme(); // the board frames and placed tiles
        if (level == null || board == null || board.Cells == null) return; // mid-move too: the outlines and frames take the new colors at once
        DrawHints();
    }
    // a new theme (ObjectColors has turned the colors already): the open level's objects, rings and lines repainted (the score history draws current colors itself)
    void RecolorObjects()
    {
        if (level == null || objects == null || board == null) return;
        board.RepaintObjects(objects);
    }

    // the answer, once everything has stopped: follows the board (see Stage3.Follow), with the placement this round if any
    void FollowBoard(PlayerState st)
    {
        bool placed = placedForHints;
        placedForHints = false; // before the answer nothing is checked, so nothing waits
        if (stage3 == null) return;
        if (replanHint && !busy) { replanHint = false; stage3 = new Stage3(level, st); return; } // after an undo: a fresh pick, not the plan followed before it
        int all = int.MaxValue; // every step counts as shown (the answer has no ghosts)
        stage3.Follow(st, ref all, placed ? lastPlaced : (Vector2Int?)null);
    }

    PlayerState CurrentState()
    {
        var st = new PlayerState
        {
            deliveries = new List<DeliveryRecord>(deliveriesSoFar),
            arrows = arrowsSoFar.ToDictionary(kv => kv.Key, kv => new List<ArrowRecord>(kv.Value)),
            supply = new Dictionary<TileType, int>(inventory),
        };
        for (int x = 0; x < Cells.GetLength(0); x++)
            for (int y = 0; y < Cells.GetLength(1); y++)
                if (Cells[x, y]?.tile != null) st.tiles[new Vector2Int(x, y)] = Cells[x, y].tile.Value;
        foreach (var o in objects) st.passed[o.spec.name] = new List<Vector2Int>(o.path);
        // a starting tile still where it started, off every plan and not gone through: the player can move it (Level 1)
        PlanMatcher.FreeOffPlanTiles(level, st, p => !Cells[p.x, p.y].locked && level.startTiles.Any(s => s.cell == p && s.tile == st.tiles[p]));
        return st;
    }

    // an arrow the player picked, at a junction (door null) or coming out of a door
    void RecordArrow(MovingObject o, string door)
    {
        if (!arrowsSoFar.TryGetValue(o.spec.name, out var list)) arrowsSoFar[o.spec.name] = list = new List<ArrowRecord>();
        list.Add(new ArrowRecord
        {
            square = door == null ? o.pos : (Vector2Int?)null,
            door = door,
            way = o.heading,
            from = door == null ? (Vector2Int?)null : o.pos
        }); // o.pos: still the square it went in from
    }

    // HandleDeliveries: who arrived on this placement, on which square, with which tiles down (before any breaks)
    void RecordDelivery(List<MovingObject> deliveredNow)
    {
        var occupied = new HashSet<Vector2Int>();
        for (int x = 0; x < Cells.GetLength(0); x++)
            for (int y = 0; y < Cells.GetLength(1); y++)
                if (Cells[x, y]?.tile != null) occupied.Add(new Vector2Int(x, y));
        deliveriesSoFar.Add(new DeliveryRecord { objects = deliveredNow.Select(o => o.spec.name).ToArray(), at = lastPlaced, occupied = occupied, happened = true });
    }

    // for analytics: per best plan [family][order], how many deliveries so far happened as its, in order from the first
    public int[][] DeliveriesInOrder()
    {
        var families = level?.solution?.families;
        if (families == null) return new int[0][];
        return families.Select((f, fi) => (f.orders ?? new DeliveryOrder[0])
            .Select((o, oi) => PlanMatcher.MatchingDeliveries(level, fi, oi, deliveriesSoFar)).ToArray()).ToArray();
    }

    // LoadLevel (and so Restart, Replay, Next, picking a level): a fresh start, hints included
    void ResetHintsForLoad()
    {
        if (hintRunner != null) hintRunner.StopAllCoroutines(); // an answer press still working
        hintWorking = hintUndo = false;
        hints.Clear();
        shownSteps.Clear();
        deadWays.Clear(); deferredTiles.Clear(); lastOutlined = null; arrowHints.Clear();
        replanHint = false;
        hintBefore = null;
        if (board != null) board.HideRewindSpinner();
        if (FindAnyObjectByType<HintButton>() is HintButton hb) hb.CloseConfirm(); // a window left open by a stopped press
        hints.Limit = level != null ? Hints.LimitFor(level) : 0;
        hintQueued = false; hintConfirmed = false;
        stage3 = null;
        hintSquare = null; hintSnap = null;
        placedForHints = false;
        deliveriesSoFar = new List<DeliveryRecord>();
        arrowsSoFar = new Dictionary<string, List<ArrowRecord>>();
        HintsChanged?.Invoke();
    }

    // FinishLevel: keeps the level's best this session. purple = 3 stars with the answer used under its limit
    bool SaveResult(int stars)
    {
        bool purple = stars == 3 && !hints.PurpleLost;
        Session.Save(levelIndex, stars, purple);
        return purple;
    }

    // Settings
    public bool AnimateUndo { get => Session.animateUndo; set { Session.animateUndo = value; board.animateUndo = value; } }
    public bool UndoByStep { get => Session.undoByStep; set => Session.undoByStep = value; }
    public bool ShowBreaks { get => Session.showBreaks; set { Session.showBreaks = value; if (!value) board.ClearBreakMarks(); } }
    public bool UnlockAll { get => Session.unlockAll; set => Session.unlockAll = value; }
    // off: the guide on screen ends now (TurnOff); on: tutorials run from the next level start. the Tutorial button changes right away
    public bool ShowTutorials
    {
        get => Session.showTutorials;
        set { Session.showTutorials = value; if (!value && tutorial != null) tutorial.TurnOff(this, levelIndex); RefreshTutorialButton(); }
    }
    public bool CompactSupply
    {
        get => Session.compactSupply;
        set
        {
            Session.compactSupply = value;
            if (level == null) return;
            hud.BuildSlots(SupplyTypes(), SelectTile, SupplyDragStart, e => board.MoveDrag(e), SupplyDragEnd);
            RefreshAll();
        }
    }
}
