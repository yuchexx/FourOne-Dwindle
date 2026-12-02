using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// the pop-ups before a color group's first level (LevelData.popup): a title, a line or two, 1x1 demos drawn with the
// game's own tiles (a dot runs each tile's road), and a Continue icon. GameManager.StartGuide shows them
public class LevelPopup : MonoBehaviour
{
    // one demo: squares in a row (gap = a separate board), each with a tile and door bars; dots run paths over them
    class Demo
    {
        public string caption;
        public bool endLines = true;            // the dotted lines at starts and rings
        public readonly List<(TileType? tile, Dir[] doors)> squares = new();
        public bool apart;                       // squares drawn as separate boards (a gap and a frame each)
        public TileType[] runTiles;              // the first square's tile for each run (a tile turning through its rotations)
        public TileView view;                    // the first square's tile view, to turn it
        public Color tileColor; public int shownRun = -1;
        public readonly List<Vector2[][]> runs = new(); // each run: one or more dot paths shown together; runs take turns
        public Dir[] choices; public Dir chosen; // arrows shown at the middle (a + or T), and the one picked
        public List<(Dir d, RectTransform rt, int run)> arrows = new(); // run: the turn it belongs to (-1: every run)
        public Image cellBg; public Color cellColor, highlight; // the square, highlighted while the arrows show
        public float captionY;
        public Rect area; public bool hasArea;   // the space its board must cover (squares, starts, rings, padding), from its middle
        public RectTransform captionRt; // placed by the pop-up's layout (Layouts)
        public bool oneBoard;                    // the squares as one board: one frame, empty squares shown
        public readonly List<(Vector2 at, bool across, string letter)> doorMarks = new(); // doors as in a level (bar + lettered badge), on edges, in square units
        public readonly List<(string letter, Image bar, Image badge)> doorViews = new();
        public Color doorColor, doorLit;
        public int jumpAt = -1;                  // the path segment (point i to i+1) crossed through a door: hidden a moment, no travel
        public int stopAt = 1;                   // the path point where it stops for the arrows
        public Vector2 choiceAt;                 // where the arrows centre, in square units ((0,0) = the first square's middle)
        public int gridW, gridH;                 // a square board (gridH > 1): its size; squares by (x, y) in gridTiles, (0,0) bottom left
        public readonly Dictionary<Vector2Int, TileType> gridTiles = new();
        public List<Turn> turns;                 // runs by different objects: each run's own settings, object and ring in its color
        public int curRun = -1;
        public bool outlineTile, outlineChosen; public bool keyChosen;  // the hint's still square outline (contrast color): on the first square, or round the picked arrow; keyChosen: just the key on the picked arrow (no outline)
        public Image hintKey; public TMP_Text hintKeyText; // the picked arrow's key: lights up when it's picked (as the doors pop-up's keys)
    }

    // one run of a demo with turns: its door crossing, its stop with arrows, and the door pair it uses (lit meanwhile)
    class Turn
    {
        public int jumpAt = -1, stopAt = 1;
        public Vector2 choiceAt;
        public Dir[] choices; public Dir chosen;
        public string door;
    }

    const float Cell = 90f, Gap = 46f, Run = 1.6f, Pause = 0.5f;
    const float StopRun = 2.6f; // a run with a stop for arrows
    static bool HasStops(Demo d) => d.choices != null || (d.turns != null && d.turns.Exists(tu => tu.choices != null));
    readonly List<(Demo d, RectTransform root, List<ObjectView> objs, List<List<DestinationView>> rings)> demos = new();
    // a demo board's frame: the board color
    static Color PopupBoard => UIPalette.Current.boardFrame;
    Action onClose;
    float started;

    public static LevelPopup Show(Canvas canvas, string key, TMP_FontAsset font, BoardView board, Action onClose)
    {
        var (title, body, list) = Content(key);
        var p = UIPalette.Current;
        var root = new GameObject("LevelPopup " + key, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)root.transform;
        rt.SetParent(canvas.rootCanvas.transform, false);
        UIBuilder.Fill(rt);
        root.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.5f); // takes every click while it's up
        rt.SetAsLastSibling();

        bool textOnly = list.Count == 0;
        float panelW = textOnly ? 680f : 760f; float textW = textOnly ? 600f : 700f; // text only: a narrower card, the icon in its own row under the text
        int rowsTall = 1; foreach (var dm in list) rowsTall = Mathf.Max(rowsTall, dm.gridH);
        float demoH = textOnly ? 0f : Cell * (rowsTall + 1.7f) + 70f; // room for the start and ring outside the square
        var panelImg = Box("Panel", rt, Vector2.zero, new Vector2(panelW, 100f), UIPalette.LightVersion ? p.LightTurn(p.rulesWindowLight) : p.panel); // (light color version: as the Rules window)
        var panel = panelImg.rectTransform;
        var titleText = Text("Title", panel, Vector2.zero, new Vector2(700f, 44f), $"<b>{title}</b>", 32, font, UIPalette.LightVersion ? p.LightTurn(p.rulesHeadingsLight) : p.contrastColor); // the theme's contrast color, as the Continue button (light color version: as the Rules headings)
        var bodyText = Text("Body", panel, Vector2.zero, new Vector2(textW, 76f), body, 23, font, UIPalette.LightVersion ? p.LightTurn(p.rulesTextLight) : p.contrastLight); // the contrast color, lighter (light color version: as the Rules text)
        if (textOnly) bodyText.paragraphSpacing = 10f; // a little air between the lines
        float textH = bodyText.GetPreferredValues(body, textW, 0f).y + 4f; // as tall as its lines
        float bodyH = textOnly ? textH : Mathf.Max(76f, textH);
        float blockH = 44f + 18f + bodyH; // text only: the title and the text together, centred in the card
        float h = textOnly ? blockH + 160f : 164f + bodyH + demoH; // text only: just under the text; demos: room under them for the icon
        panel.sizeDelta = new Vector2(panelW, h);
        titleText.rectTransform.anchoredPosition = new Vector2(0f, textOnly ? blockH / 2 - 22f : h / 2 - 46f);
        bodyText.rectTransform.anchoredPosition = new Vector2(0f, textOnly ? blockH / 2 - 62f - bodyH / 2 : h / 2 - 70f - bodyH / 2);
        bodyText.rectTransform.sizeDelta = new Vector2(textW, bodyH);

        var popup = root.AddComponent<LevelPopup>();
        popup.onClose = onClose;
        // every caption at one height, above: right over the squares, or over the highest start or ring if a road leaves a square's top
        bool anyTop = false;
        foreach (var dm in list) foreach (var run in dm.runs) foreach (var path in run) foreach (var pt in path) if (pt.y > 0.4f) anyTop = true;
        foreach (var dm in list) dm.captionY = anyTop ? Cell * 1.32f + 8f : Cell / 2f + 24f;
        if (list.Count > 0)
        {
            float span = 700f / list.Count;
            for (int i = 0; i < list.Count; i++)
            {
                var g = Group("Demo" + i, panel, new Vector2(-350f + span * (i + 0.5f), h / 2 - 165f - (bodyH - 76f) - demoH / 2 - 10f), new Vector2(span, Cell));
                popup.Build(list[i], g, font, board);
            }
        }

        // Continue: the next icon
        var button = Box("Continue", panel, new Vector2(panelW / 2 - 56f, -h / 2 + 40f), new Vector2(64f, 52f), UIPalette.LightVersion ? p.Get(UIPalette.Role.MainButton) : p.contrastColor); // the contrast color (light color version: as the home screen's Start, pink)
        button.raycastTarget = true;
        var b = button.gameObject.AddComponent<Button>();
        button.gameObject.AddComponent<ButtonHover>(); // lightens under the mouse, as the other buttons
        b.targetGraphic = button;
        var icon = Box("Icon", button.rectTransform, Vector2.zero, new Vector2(34f, 34f), Color.white);
        var tex = Resources.Load<Texture2D>("UIIcons/nextpage");
        if (tex != null) icon.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        icon.preserveAspect = true;
        icon.color = UIPalette.LightVersion ? p.Get(UIPalette.Role.MainButtonText) : UIPalette.BestText(button.color); // (light color version: white) // black or white, whichever reads on it
        b.onClick.AddListener(popup.Close);
        popup.started = Time.unscaledTime;

        // each pop-up's layout (Layouts): the card, title, text, the demos, their captions, the icon
        popup.key = key; popup.panelRt = panel; popup.titleRt = titleText.rectTransform; popup.bodyRt = bodyText.rectTransform;
        popup.buttonRt = button.rectTransform; popup.list = list;
        popup.ApplyLayout();
        return popup;
    }

    // a pop-up's layout: card size,
    // title and text places, the demos' middle and the gap between them, the captions' offset from just under the boards,
    // (the Continue button: the guide's Next button size, in the bottom-right corner, ButtonPad in)
    class Layout
    {
        public string key;
        public Vector2 panel, title, body, demos;
        public float spacing;
        [Tooltip("From just under the lowest board (0, 0 = right under it)")] public Vector2 caption;
    }
    static readonly Vector2 ButtonSize = new Vector2(120f, 44f); // as the guide's Next button
    const float ButtonPad = 20f;
    // the layouts set by hand in Play mode, then made taller for the guide-size button (the content moved down
    // by half the extra, so it keeps its place from the top)
    static readonly List<Layout> Layouts = new()
    {
        new Layout { key = "welcome",   panel = new Vector2(600f, 380f), title = new Vector2(0f, 100f), body = new Vector2(0f, -15f) },                                                // Level 1, before "tiles"
        new Layout { key = "tiles",     panel = new Vector2(700f, 470f), title = new Vector2(0f, 180f), body = new Vector2(0f, 130f), demos = new Vector2(0f, -40f),  spacing = 300f }, // Level 1
        new Layout { key = "junctions", panel = new Vector2(700f, 520f), title = new Vector2(0f, 205f), body = new Vector2(0f, 155f), demos = new Vector2(0f, -20f),  spacing = 220f }, // Level 3
        new Layout { key = "realplay",  panel = new Vector2(600f, 380f), title = new Vector2(0f, 115f), body = new Vector2(0f, -15f) },                                                // Level 5
        new Layout { key = "groups",    panel = new Vector2(600f, 380f), title = new Vector2(0f, 85f),  body = new Vector2(0f, -15f) },                                                // Level 9
        new Layout { key = "doors",     panel = new Vector2(700f, 700f), title = new Vector2(0f, 300f), body = new Vector2(0f, 200f), demos = new Vector2(0f, -76f) },              // Level 18
        new Layout { key = "hints",     panel = new Vector2(760f, 630f), title = new Vector2(0f, 260f), body = new Vector2(0f, 125f), demos = new Vector2(0f, -110f), spacing = 300f }, // the first Hint press
    };

    string key; RectTransform panelRt, titleRt, bodyRt, buttonRt; List<Demo> list;
    void ApplyLayout()
    {
        var lay = Layouts.Find(l => l.key == key);
        if (lay == null || panelRt == null) return;
        panelRt.sizeDelta = lay.panel;
        titleRt.anchoredPosition = lay.title;
        bodyRt.anchoredPosition = lay.body;
        buttonRt.sizeDelta = ButtonSize;
        buttonRt.anchoredPosition = new Vector2(lay.panel.x / 2f - ButtonPad - ButtonSize.x / 2f, -lay.panel.y / 2f + ButtonPad + ButtonSize.y / 2f); // the bottom-right corner, as the guide's
        var groups = new List<RectTransform>();
        foreach (Transform c in panelRt) if (c.name.StartsWith("Demo")) groups.Add((RectTransform)c);
        for (int i = 0; i < groups.Count; i++) groups[i].anchoredPosition = lay.demos + new Vector2((i - (groups.Count - 1) / 2f) * lay.spacing, 0f);
        // one board under every demo, as in a level: around all their squares, starts and rings
        bool any = false; Rect all2 = default;
        for (int i = 0; i < groups.Count && i < list.Count; i++)
        {
            if (!list[i].hasArea) continue;
            var r = list[i].area; r.position += groups[i].anchoredPosition;
            all2 = any ? Rect.MinMaxRect(Mathf.Min(all2.xMin, r.xMin), Mathf.Min(all2.yMin, r.yMin), Mathf.Max(all2.xMax, r.xMax), Mathf.Max(all2.yMax, r.yMax)) : r;
            any = true;
        }
        if (any)
        {
            // the board centred across the card's middle: as far out on both sides as the content reaches on its further side
            // (the demos stay where they are)
            float half = Mathf.Max(lay.demos.x - all2.xMin, all2.xMax - lay.demos.x);
            all2 = Rect.MinMaxRect(lay.demos.x - half, all2.yMin, lay.demos.x + half, all2.yMax);
            if (boardRt == null) boardRt = Box("Board", panelRt, Vector2.zero, Vector2.zero, PopupBoard).rectTransform;
            boardRt.anchoredPosition = all2.center; boardRt.sizeDelta = all2.size;
            int first = int.MaxValue; foreach (var g in groups) first = Mathf.Min(first, g.GetSiblingIndex());
            if (first != int.MaxValue && boardRt.GetSiblingIndex() > first) boardRt.SetSiblingIndex(first); // behind the demos
        }
        if (key == "doors" && any && keyClusters == null) // the keys: W A S D left of the board, arrow keys right of it
        {
            float half = all2.width / 2f, x = (half + lay.panel.x / 2f) / 2f; // halfway between the board's side and the card's
            var cap = UIPalette.Current.accent;
            keyClusters = new[]
            {
                KeysPicture.Make(panelRt, new Vector2(lay.demos.x + x, all2.center.y), true, KeyCap, cap, UIPalette.WhiteOn(cap), ObjectColors.Blue),
                KeysPicture.Make(panelRt, new Vector2(lay.demos.x - x, all2.center.y), false, KeyCap, cap, UIPalette.WhiteOn(cap), ObjectColors.Blue),
            };
        }
        // every caption at one height, just under the board
        for (int i = 0; i < groups.Count && i < list.Count; i++)
            if (list[i].captionRt != null) list[i].captionRt.anchoredPosition = new Vector2(0f, (any ? all2.yMin : 0f) - groups[i].anchoredPosition.y - 22f) + lay.caption;
    }
    RectTransform boardRt;

    // the doors pop-up's keys; the picked way's key lights up as the demo's arrow does (in the Continue button's color)
    const float KeyCap = 34f;
    KeysPicture.Cluster[] keyClusters;
    Dir? litWay;
    void PaintKeys()
    {
        if (keyClusters == null) return;
        var p = UIPalette.Current;
        Color cap = p.accent, lit = UIPalette.LightVersion ? p.Get(UIPalette.Role.MainButton) : p.contrastColor;
        foreach (var c in keyClusters)
            foreach (var kv in c.keys)
            {
                bool on = litWay == kv.Key;
                kv.Value.color = on ? lit : cap;
                c.marks[kv.Key].color = on ? UIPalette.BestText(lit) : UIPalette.WhiteOn(cap);
            }
    }

    void Close()
    {
        var done = onClose;
        Destroy(gameObject);
        done?.Invoke();
    }

    // each pop-up's words and demos. paths are in square units: (0,0) the first square's centre, 0.5 its edge
    static (string title, string body, List<Demo> demos) Content(string key)
    {
        var list = new List<Demo>();
        Demo One(string caption, TileType t, params Vector2[][] runs)
        {
            var d = new Demo { caption = caption };
            d.squares.Add((t, null));
            foreach (var r in runs) d.runs.Add(new[] { r });
            list.Add(d);
            return d;
        }
        Vector2 V(float x, float y) => new Vector2(x, y);
        switch (key)
        {
            case "welcome": // the very first pop-up, before the tiles' (Level 1)
                return ("Welcome!", "Every object wants to reach its ring.\nLet's build them a road!\nWe'll start with the tiles, then show you\naround the screen and its controls.", list);
            case "tiles":
            {
                One("I goes straight", TileType.StraightH, new[] { V(-0.5f, 0), V(0.5f, 0) }); // lying down: in from the left, out the right
                One("L turns", TileType.CornerWN, new[] { V(-0.5f, 0), V(0, 0), V(0, 0.5f) });
                return ("Tiles", "Place tiles to make the road.", list);
            }
            case "junctions":
                var plus = One("+", TileType.Cross, new[] { V(-0.5f, 0), V(0, 0), V(0, 0.5f) }); // in from the left, picks up
                plus.choices = new[] { Dir.N, Dir.E, Dir.S }; plus.chosen = Dir.N; plus.keyChosen = true; // the picked way's key lights up
                var tee = One("T", TileType.TeeNES, new[] { V(0, -0.5f), V(0, 0), V(0, 0.5f) }); // in from the bottom, picks up (ring on top)
                tee.choices = new[] { Dir.N, Dir.E }; tee.chosen = Dir.N; tee.keyChosen = true;
                var br = new Demo { caption = "Bridge" };
                br.squares.Add((TileType.Bridge, null));
                br.runs.Add(new[] { new[] { V(-0.5f, 0), V(0.5f, 0) }, new[] { V(0, -0.5f), V(0, 0.5f) } });
                list.Add(br);
                return ("Junctions", "+ and T: pick a way.\nBridge: both go straight.", list);
            case "realplay":
                return ("Now it's real play", "From here on, you plan the roads yourself.\nTry to deliver everyone with as few tiles as you can.\nEach combo earns a +.\nUse it, or keep it for +75 at the end.\nIf you get stuck, press Hint.", list);
            case "hints": // the first Hint press (and the Hint guide button): what a press does
            {
                var tile = One("A tile: placed for you", TileType.CornerWN, new[] { V(-0.5f, 0), V(0, 0), V(0, 0.5f) });
                tile.outlineTile = true;
                var way = One("A direction: squared out", TileType.Cross, new[] { V(-0.5f, 0), V(0, 0), V(0, 0.5f) });
                way.choices = new[] { Dir.N, Dir.E, Dir.S }; way.chosen = Dir.N; way.outlineChosen = true;
                return ("Hints", "Each press of Hint plays the next step\nof a best plan based on your board.\n\nNo best plan fits? Hint first rewinds\nto the last move where one does.\n\nUndo brings your previous moves back.", list);
            }
            case "groups":
                return ("More than three objects", "Now there are more objects to deliver.\nYou choose which ones travel together,\nand which group arrives first.", list);
            case "doors":
            {
                // one 3x3 board, two door pairs, as in a level; Red then Blue take turns, each pair lit in its turn.
                // A (Red): both on the board's edge, one way out. B (Blue): the second B between two squares, arrows to pick a way
                var d = new Demo { gridW = 3, gridH = 3, turns = new List<Turn>(), endLines = true };
                d.gridTiles[new Vector2Int(0, 2)] = TileType.CornerWN;
                d.gridTiles[new Vector2Int(2, 0)] = TileType.CornerES;
                d.gridTiles[new Vector2Int(0, 0)] = TileType.StraightH;
                d.gridTiles[new Vector2Int(1, 2)] = TileType.StraightV;
                d.doorMarks.Add((V(0, 2.5f), true, "A"));
                d.doorMarks.Add((V(2, -0.5f), true, "A"));
                d.doorMarks.Add((V(0.5f, 0), false, "B"));
                d.doorMarks.Add((V(1, 1.5f), true, "B"));
                d.runs.Add(new[] { new[] { V(-0.5f, 2), V(0, 2), V(0, 2.5f), V(2, -0.5f), V(2, 0), V(2.5f, 0) } }); // Red: up into A, out of the bottom A, right
                d.turns.Add(new Turn { jumpAt = 2, door = "A" });
                d.runs.Add(new[] { new[] { V(-0.5f, 0), V(0, 0), V(0.5f, 0), V(1, 1.5f), V(1, 2), V(1, 2.5f) } }); // Blue: into B, out of the middle B, picks up
                d.turns.Add(new Turn { jumpAt = 2, stopAt = 3, choiceAt = V(1, 1.5f), choices = new[] { Dir.N, Dir.S }, chosen = Dir.N, door = "B" });
                list.Add(d);
                return ("Doors", "Go in a door, and come out of the one with the same symbol.\nOn the board's edge, there's one way out.\nBetween two squares, pick a way (click or use the keys).\n+50 for going through.", list);
            }
            case "teleport":
                return ("Doors across boards", "Doors with the same symbol are linked, even on different boards:\ngo in one, and you come out of the other.\nNot every door helps. Trace the roads first, or try it and undo.", list);
        }
        return (key, "", list);
    }

    // the squares (the game's cell color and tile), door bars, the caption; the game's own objects and rings, sized and
    // placed as on the board (objectSize, ringSize, endDistance), each run's rings at its paths' ends
    static Color[] RunColors => new[] { ObjectColors.Red, ObjectColors.Blue }; // Red, Blue (ObjectColors)
    void Build(Demo d, RectTransform g, TMP_FontAsset font, BoardView board)
    {
        Image firstCell = null;
        float step = Cell + (d.apart ? Gap : 0f);
        var root = Group("Squares", g, Vector2.zero, new Vector2(step * d.squares.Count, Cell));
        // the board, as in a level: one frame around the squares and every start and ring (they sit on it), padded as
        // BoardView pads it
        {
            float endOutB = board != null ? board.endDistance : 0.5f;
            float pad = Cell * (board != null ? Mathf.Max(board.framePadding, board.ringSize / 2f) : 0.35f);
            float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;
            void Grow(Vector2 c, float half) { xMin = Mathf.Min(xMin, c.x - half); yMin = Mathf.Min(yMin, c.y - half); xMax = Mathf.Max(xMax, c.x + half); yMax = Mathf.Max(yMax, c.y + half); }
            if (d.gridH > 1) for (int x = 0; x < d.gridW; x++) for (int y = 0; y < d.gridH; y++) Grow(Pos(d, new Vector2(x, y)), Cell / 2f);
            for (int i = 0; i < d.squares.Count; i++) if (d.squares[i].tile != null || d.oneBoard) Grow(SquarePos(d, i), Cell / 2f);
            foreach (var run in d.runs)
                foreach (var path in run)
                    if (path.Length >= 2) { var e = Extend(path, endOutB); Grow(Pos(d, e[0]), 0f); Grow(Pos(d, e[e.Length - 1]), 0f); }
            if (xMin <= xMax)
            {
                d.area = Rect.MinMaxRect(xMin - pad, yMin - pad, xMax + pad, yMax + pad); d.hasArea = true; // the pop-up draws one board under all its demos (ApplyLayout)
            }
        }
        if (d.gridH > 1) // a square board: every square, the tiles placed on it
        {
            for (int x = 0; x < d.gridW; x++)
                for (int y = 0; y < d.gridH; y++)
                {
                    var cell = Box("Cell", root, Pos(d, new Vector2(x, y)), Vector2.one * (Cell - 4f), board != null ? board.CellBase : Color.gray);
                    if (d.gridTiles.TryGetValue(new Vector2Int(x, y), out var gt) && board != null && board.tilePrefab != null)
                    {
                        var view = Instantiate(board.tilePrefab, cell.rectTransform);
                        var vrt = (RectTransform)view.transform;
                        vrt.anchorMin = Vector2.zero; vrt.anchorMax = Vector2.one; vrt.offsetMin = vrt.offsetMax = Vector2.zero;
                        view.Show(gt, board.TileColor);
                    }
                }
        }
        for (int i = 0; i < d.squares.Count; i++)
        {
            var (tile, doors) = d.squares[i];
            var at = SquarePos(d, i);
            if (tile == null && !d.oneBoard) continue; // the gap between door ends (or between boards)
            var cell = Box("Cell", root, at, Vector2.one * (Cell - 4f), board != null ? board.CellBase : Color.gray);
            if (i == 0) firstCell = cell;
            if (tile != null && board != null && board.tilePrefab != null)
            {
                var view = Instantiate(board.tilePrefab, cell.rectTransform);
                var vrt = (RectTransform)view.transform;
                vrt.anchorMin = Vector2.zero; vrt.anchorMax = Vector2.one; vrt.offsetMin = vrt.offsetMax = Vector2.zero;
                view.Show(tile.Value, board.TileColor);
                if (i == 0) { d.view = view; d.tileColor = board.TileColor; }
            }
            if (i == 0 && d.outlineTile) Outline(cell.rectTransform, Cell - 4f, board != null ? board.hintFrameWidth : 7f); // over its tile, as the hint squares out the tile it placed
            if (doors != null)
                foreach (var side in doors)
                {
                    var o = DirUtil.Offset(side);
                    bool across = side == Dir.N || side == Dir.S;
                    var bar = Box("Door", root, at + new Vector2(o.x, o.y) * (Cell / 2f - 4f), across ? new Vector2(Cell - 20f, 8f) : new Vector2(8f, Cell - 20f), board != null ? board.DoorBase : Color.white);
                    DoorSymbols.Add(bar.rectTransform, "A", UIPalette.Current.DoorSymbol, Vector2.one * 30f * DoorSymbols.scale);
                }
        }
        d.doorColor = board != null ? board.DoorBase : Color.gray;
        d.doorLit = board != null ? board.DoorHover : Color.yellow;
        foreach (var (pt, across, letter) in d.doorMarks) { var (bar, badge) = DoorMark(root, Pos(d, pt), across, letter, font, board); d.doorViews.Add((letter, bar, badge)); }
        if (!string.IsNullOrEmpty(d.caption))
        {
            d.captionRt = Text("Caption", g, new Vector2(0f, d.captionY), new Vector2(g.sizeDelta.x, 30f), d.caption, 20, font, UIPalette.LightVersion ? UIPalette.Current.LightTurn(UIPalette.Current.rulesTextLight) : UIPalette.Current.contrastLight).rectTransform; // as the body text
        }

        float endOut = board != null ? board.endDistance : 0.5f;
        // each path: its ends pushed out past the square's edge, where the board puts starts and rings, each with the
        // board's dotted line back to the edge (drawn first, so the object and ring sit on top)
        for (int ri = 0; ri < d.runs.Count; ri++)
            for (int j = 0; j < d.runs[ri].Length; j++)
            {
                var path = d.runs[ri][j];
                var ext = Extend(path, endOut);
                if (d.endLines && board != null && path.Length >= 2)
                {
                    var color = RunColors[(d.turns != null ? ri : j) % RunColors.Length];
                    EndDots(root, Pos(d, ext[0]), Pos(d, path[0]), color, board);
                    EndDots(root, Pos(d, ext[ext.Length - 1]), Pos(d, path[path.Length - 1]), color, board);
                }
                d.runs[ri][j] = ext;
            }
        var objs = new List<ObjectView>();
        var rings = new List<List<DestinationView>>();
        int most = 0;
        foreach (var r in d.runs) most = Mathf.Max(most, r.Length);
        if (d.turns != null) most = d.runs.Count; // an object per run, in its own color
        for (int ri = 0; ri < d.runs.Count; ri++)
        {
            var run = d.runs[ri];
            var list = new List<DestinationView>();
            for (int j = 0; j < run.Length; j++)
            {
                if (board == null || board.destinationPrefab == null) continue;
                var ring = Instantiate(board.destinationPrefab, root);
                ring.Setup(RunColors[(d.turns != null ? ri : j) % RunColors.Length], Cell * board.ringSize);
                ring.SetHole(PopupBoard); // on the board, as in a level
                var rrt = (RectTransform)ring.transform;
                rrt.anchorMin = rrt.anchorMax = new Vector2(0.5f, 0.5f);
                rrt.anchoredPosition = Pos(d, run[j][run[j].Length - 1]);
                list.Add(ring);
            }
            rings.Add(list);
        }
        for (int k = 0; k < most; k++)
        {
            if (board == null || board.objectPrefab == null) break;
            var o = Instantiate(board.objectPrefab, root);
            o.Setup(RunColors[k % RunColors.Length], Cell * board.objectSize);
            var ort = o.Rect;
            ort.anchorMin = ort.anchorMax = new Vector2(0.5f, 0.5f);
            objs.Add(o);
        }
        // the arrows a + or T shows when the object reaches its middle: the board's own arrow buttons, sized, placed and
        // colored as in a level (a quarter of a square, 0.39 out, in the object's color), the square highlighted meanwhile
        void Arrows(Dir[] choices, Vector2 center, int run)
        {
            if (choices == null || board == null || board.arrowButtonPrefab == null) return;
            foreach (var dir in choices)
            {
                var o = DirUtil.Offset(dir);
                var button = Instantiate(board.arrowButtonPrefab, root);
                button.enabled = false; // a picture only: nothing to click in the pop-up
                var rt = (RectTransform)button.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = Vector2.one * Cell * 0.25f;
                rt.anchoredPosition = Pos(d, center) + new Vector2(o.x, o.y) * Cell * 0.39f;
                rt.localEulerAngles = new Vector3(0, 0, DirUtil.Angle(dir)); // the prefab's arrow points up
                var arrowGraphic = button.GetComponent<Graphic>();
                arrowGraphic.color = RunColors[Mathf.Max(0, run) % RunColors.Length];
                foreach (var gr in button.GetComponentsInChildren<Graphic>(true)) gr.raycastTarget = false;
                if ((d.outlineChosen || d.keyChosen) && dir == d.chosen) // its key (W A S D) on top, upright; the hint's outline round it too (outlineChosen)
                {
                    float s = Cell * 0.25f * 1.6f, k = s; // the key box as wide as the outline
                    if (d.outlineChosen) Outline(rt, s, Mathf.Max(3f, s * 0.12f));
                    var key = Box("HintKey", rt, new Vector2(0f, s / 2f + k / 2f + s * 0.08f), Vector2.one * k, UIPalette.Current.contrastColor);
                    key.rectTransform.localEulerAngles = new Vector3(0f, 0f, -DirUtil.Angle(dir));
                    var letter = Text("Letter", key.rectTransform, Vector2.zero, Vector2.one * k, dir switch { Dir.N => "W", Dir.E => "D", Dir.S => "S", _ => "A" }, k * 0.5f, font, UIPalette.BestText(UIPalette.Current.contrastColor));
                    letter.alignment = TextAlignmentOptions.Center; letter.fontStyle = FontStyles.Bold;
                    d.hintKey = key; d.hintKeyText = letter;
                }
                button.gameObject.SetActive(false);
                d.arrows.Add((dir, rt, run));
            }
        }
        Arrows(d.choices, d.choiceAt, -1);
        if (d.turns != null) for (int ri = 0; ri < d.turns.Count; ri++) Arrows(d.turns[ri].choices, d.turns[ri].choiceAt, ri);
        if (d.choices != null && board != null && d.doorMarks.Count == 0) { d.cellBg = firstCell; d.cellColor = board.CellBase; d.highlight = board.CrossHighlight; }
        demos.Add((d, root, objs, rings));
    }

    // the board's dots from a start or ring to the square's edge, the last touching it (BoardView's size, gap, opacity)
    static void EndDots(RectTransform parent, Vector2 from, Vector2 to, Color color, BoardView board)
    {
        float dot = Cell * board.endLineDotSize, step = dot + Cell * board.endLineGap, length = Vector2.Distance(from, to);
        if (!(dot > 0f) || !(step > 0f) || length < dot) return;
        var dir = (to - from) / length;
        color.a *= board.endLineOpacity;
        for (float t = length - dot / 2f; t >= dot / 2f; t -= step)
            Box("Dot", parent, from + dir * t, Vector2.one * dot, color);
    }

    static Vector2[] Extend(Vector2[] path, float by)
    {
        var p = (Vector2[])path.Clone();
        if (p.Length < 2) return p;
        p[0] -= (p[1] - p[0]).normalized * by;
        int n = p.Length - 1;
        p[n] += (p[n] - p[n - 1]).normalized * by;
        return p;
    }

    static Vector2 SquarePos(Demo d, int i)
    {
        float step = Cell + (d.apart ? Gap : 0f);
        return new Vector2((i - (d.squares.Count - 1) / 2f) * step, 0f);
    }

    // a path point in square units to the demo's position
    static Vector2 Pos(Demo d, Vector2 c)
    {
        if (d.gridH > 1) return new Vector2((c.x - (d.gridW - 1) / 2f) * Cell, (c.y - (d.gridH - 1) / 2f) * Cell); // a square board, centred
        int i = Mathf.Clamp(Mathf.RoundToInt(c.x), 0, d.squares.Count - 1);
        float local = c.x - i;
        return SquarePos(d, i) + new Vector2(local * Cell, c.y * Cell);
    }

    void Update()
    {
        litWay = null; // set by AlongWithStop while a picked arrow shows
        UpdateDemos();
        PaintKeys();
    }

    void UpdateDemos()
    {
        float t = Time.unscaledTime - started;
        foreach (var (d, _, objs, rings) in demos)
        {
            if (d.runs.Count == 0) continue;
            float len = HasStops(d) ? StopRun : Run; // a demo whose object stops for arrows runs longer, so the pick shows
            int run = (int)(t / (len + Pause)) % d.runs.Count;
            float k = Mathf.Clamp01((t % (len + Pause)) / len);
            var paths = d.runs[run];
            if (d.runTiles != null && d.view != null && run != d.shownRun && run < d.runTiles.Length) { d.view.Show(d.runTiles[run], d.tileColor); d.shownRun = run; } // the tile turns with each run
            for (int r = 0; r < rings.Count; r++)
                for (int j = 0; j < rings[r].Count; j++)
                {
                    rings[r][j].gameObject.SetActive(r == run);
                    if (r == run) rings[r][j].SetDelivered(k >= 1f);
                }
            if (d.turns != null) // this run's own settings, and its door pair lit
            {
                var tu = d.turns[run];
                d.jumpAt = tu.jumpAt; d.stopAt = tu.stopAt; d.chosen = tu.chosen; d.curRun = run;
                foreach (var (letter, bar, badge) in d.doorViews) bar.color = badge.color = letter == tu.door ? d.doorLit : d.doorColor;
                foreach (var (_, rt, ar) in d.arrows) if (ar != run) rt.gameObject.SetActive(false);
            }
            bool stops = d.turns != null ? d.turns[run].choices != null : d.choices != null;
            for (int j = 0; j < objs.Count; j++)
            {
                int path = d.turns != null ? (j == run ? 0 : -1) : j; // turns: only this run's object, on its path
                if (path < 0 || path >= paths.Length) { objs[j].gameObject.SetActive(false); continue; }
                var (at, dir, hidden) = stops ? AlongWithStop(d, paths[path], k) : Along(d, paths[path], k); // a + or T (or a door): it stops for the arrows
                objs[j].Rect.anchoredPosition = Pos(d, at);
                objs[j].gameObject.SetActive(!hidden && k < 1f);
                objs[j].Face(dir);
            }
        }
    }

    // to the middle (30%), a stop with the arrows (45%: the picked one lights up after a third of it), then on (25%)
    (Vector2, Dir, bool) AlongWithStop(Demo d, Vector2[] path, float k)
    {
        float total = 0f; for (int i = 1; i < path.Length; i++) total += Seg(d, path, i);
        float toMiddle = 0f; for (int i = 1; i <= Mathf.Min(d.stopAt, path.Length - 1); i++) toMiddle += Seg(d, path, i); // to the stop (a + or T's middle, or a door)
        bool stopped = k >= 0.3f && k < 0.75f;
        foreach (var (dir, rt, ar) in d.arrows)
        {
            if (ar >= 0 && ar != d.curRun) continue; // another run's arrows
            rt.gameObject.SetActive(stopped);
            rt.localScale = Vector3.one * (dir == d.chosen && k >= 0.45f && !d.outlineChosen && !d.keyChosen ? 1.25f : 1f); // (an outlined one stays still) // the picked one, as if pressed
        }
        if (d.hintKey != null) // its key: the accent at rest, the Continue color once picked (as PaintKeys)
        {
            var p = UIPalette.Current; Color cap = p.accent, lit = UIPalette.LightVersion ? p.Get(UIPalette.Role.MainButton) : p.contrastColor;
            bool on = stopped && k >= 0.45f;
            d.hintKey.color = on ? lit : cap; d.hintKeyText.color = on ? UIPalette.BestText(lit) : UIPalette.WhiteOn(cap);
        }
        if (stopped && k >= 0.45f) litWay = d.chosen; // its key too (PaintKeys)
        if (d.cellBg != null) d.cellBg.color = stopped ? d.highlight : d.cellColor;
        float go = k < 0.3f ? k / 0.3f * toMiddle : k < 0.75f ? toMiddle : toMiddle + (k - 0.75f) / 0.25f * (total - toMiddle);
        if (stopped && d.jumpAt == d.stopAt - 1) go += 0.001f; // a stop right after a door: just out of it, so it shows while the arrows ask (as in a level)
        return Along(d, path, total > 0f ? go / total : 1f);
    }

    const float JumpLen = 0.35f; // the time a door crossing takes, as a length of road (hidden meanwhile)
    static float Seg(Demo d, Vector2[] path, int i) => i - 1 == d.jumpAt ? JumpLen : Vector2.Distance(path[i - 1], path[i]);

    // where along its path, facing which way, and whether it's inside a door (between its two ends)
    static (Vector2 at, Dir facing, bool hidden) Along(Demo d, Vector2[] path, float k)
    {
        float total = 0f;
        for (int i = 1; i < path.Length; i++) total += Seg(d, path, i);
        float go = k * total;
        Dir facing = Dir.E;
        for (int i = 1; i < path.Length; i++)
        {
            float seg = Seg(d, path, i);
            if (i - 1 == d.jumpAt) { if (go < seg) return (path[i], facing, true); go -= seg; continue; } // inside the door till the crossing ends (then out, shown)
            var v = path[i] - path[i - 1];
            facing = Mathf.Abs(v.x) > Mathf.Abs(v.y) ? (v.x > 0 ? Dir.E : Dir.W) : (v.y > 0 ? Dir.N : Dir.S);
            if (go <= seg) return (Vector2.Lerp(path[i - 1], path[i], seg > 0f ? go / seg : 1f), facing, false);
            go -= seg;
        }
        return (path[path.Length - 1], facing, false);
    }

    // a door as the board draws it (BoardView.MakeDoor): bar, badge, symbol
    static (Image bar, Image badge) DoorMark(RectTransform parent, Vector2 at, bool across, string letter, TMP_FontAsset font, BoardView board)
    {
        var color = board != null ? board.DoorBase : Color.gray;
        float length = Cell * 0.7f, thickness = Mathf.Max(6f, Cell * 0.1f);
        var bar = Box("Door", parent, at, across ? new Vector2(length, thickness) : new Vector2(thickness, length), color);
        var badge = Box("Badge", bar.rectTransform, Vector2.zero, Vector2.one * Cell * 0.3f, color);
        var ink = UIPalette.Current.DoorSymbol;
        if (DoorSymbols.Add(badge.rectTransform, letter, ink) == null) Text("Letter", badge.rectTransform, Vector2.zero, Vector2.one * Cell * 0.3f, $"<b>{letter}</b>", Cell * 0.22f, font, ink).raycastTarget = false; // the pair's symbol (past H: its letter)
        return (bar, badge);
    }

    static RectTransform Group(string name, Transform parent, Vector2 pos, Vector2 size)
    {
        var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        return rt;
    }

    // a still square frame of side s, w thick, centred in parent, in the contrast color (as the board's hint outlines)
    static void Outline(RectTransform parent, float s, float w)
    {
        foreach (var (pos, size) in new[] {
            (new Vector2(0f, (s - w) / 2f), new Vector2(s, w)), (new Vector2(0f, -(s - w) / 2f), new Vector2(s, w)),
            (new Vector2(-(s - w) / 2f, 0f), new Vector2(w, s - 2f * w)), (new Vector2((s - w) / 2f, 0f), new Vector2(w, s - 2f * w)) })
            Box("HintFrame", parent, pos, size, UIPalette.Current.contrastColor).raycastTarget = false;
    }

    static Image Box(string name, Transform parent, Vector2 pos, Vector2 size, Color color)
    {
        var img = UIBuilder.NewImage(name, parent, color);
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        img.raycastTarget = false;
        return img;
    }

    static TMP_Text Text(string name, Transform parent, Vector2 pos, Vector2 size, string text, float fontSize, TMP_FontAsset font, Color color)
    {
        var t = UIBuilder.NewText(name, parent, text, fontSize, color, font);
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        t.alignment = TextAlignmentOptions.Center;
        return t;
    }
}
