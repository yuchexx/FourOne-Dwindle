using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// the title screen's mosaic wall (Band layout): the wall fills the screen above a band holding the title and the
// buttons. left alone it repeats (stands, a wave breaks it down, it fills back in); under the player's pointer squares
// break off, up to about half the wall, and holes heal on their own. it also plays the screen transitions: the wall
// breaks open into a level (Start), and builds back over a screen on the way home
public class HomeWall : MonoBehaviour
{
    public const int Cols = 26, BandRows = 4;
    const float PlayerCap = 0.5f, HealSeconds = 8f, IdleSeconds = 4f, FallSeconds = 1.3f;
    const float Hold = 3f, Collapse = 7f, Empty = 1.5f, Refill = 3.5f; // the repeating loop, in seconds

    sealed class Cell { public Wall.Square sq; public int x, y; public float r, r2, born = -9f, broke, fall = -1f, vx, vy, vr; public bool alive = true, hole; public Vector2 home; }
    readonly List<Cell> cells = new();
    readonly List<Cell> live = new(); // the cells with a square (not the band or the ragged edge's gaps)
    static readonly List<RaycastResult> hits = new();
    RectTransform wall, self;
    Vector2 builtFor, lastPointer;
    float cs, time, loop;
    int rows;
    bool player;
    float lastInput = -99f;
    RectTransform title, startButton;
    readonly List<RectTransform> buttons = new();

    // behind the wall's area, so it still shows once the squares are gone: dark mode a deeper shade of the page (in OkLCh:
    // less light, the same hue, a little more color; mixing with black grays it), light mode #E1E6FF (set for Purple,
    // moved with its color family to the theme)
    static readonly Color LightBackdrop = new Color32(0xE1, 0xE6, 0xFF, 0xFF);
    Image backdrop;
    int painted = -1;
    void PaintBackdrop()
    {
        if (wall == null || cs <= 0f) return;
        if (backdrop == null) { var g = new GameObject("WallBackdrop", typeof(RectTransform), typeof(Image)); g.transform.SetParent(transform, false); g.transform.SetAsFirstSibling(); backdrop = g.GetComponent<Image>(); backdrop.raycastTarget = false; }
        var f = backdrop.rectTransform; f.anchorMin = new Vector2(0f, 1f); f.anchorMax = Vector2.one; f.pivot = new Vector2(0.5f, 1f); f.sizeDelta = new Vector2(0f, (rows - BandRows) * cs); f.anchoredPosition = Vector2.zero;
        var p = UIPalette.Current;
        if (UIPalette.LightMode) backdrop.color = p.LightTurn(LightBackdrop);
        else { var (l, ch, h) = OkColor.Lch(p.background); backdrop.color = OkColor.Make(Mathf.Max(0.02f, l - 0.05f), ch * 1.15f, h); }
    }

    void Awake()
    {
        self = (RectTransform)transform;
        var go = new GameObject("Wall", typeof(RectTransform));
        wall = (RectTransform)go.transform;
        wall.SetParent(transform, false);
        wall.SetAsFirstSibling(); // behind the title and the buttons
        UIBuilder.Fill(wall);
        wall.pivot = new Vector2(0f, 1f);
        title = Find("Title");
        foreach (var n in new[] { "StartButton", "LevelsButton", "RulesButton", "SettingsButton" }) { var b = Find(n); if (b != null) buttons.Add(b); }
        startButton = buttons.Count > 0 ? buttons[0] : null;
    }

    RectTransform Find(string n) { var t = transform.Find(n); return t as RectTransform; }

    void OnEnable() { UIPalette.Changed += Repaint; Repaint(); lastPointer = Pointer(); } // repaint: the theme may have changed while hidden
    void OnDisable() { UIPalette.Changed -= Repaint; }
    void Repaint() { if (!Wall.Stale(ref painted)) return; foreach (var c in cells) if (c.sq != null) c.sq.Paint(cs); PaintBackdrop(); }

    static Vector2 Pointer() { var p = UnityEngine.InputSystem.Pointer.current; return p != null ? p.position.ReadValue() : Vector2.zero; }

    void Build()
    {
        foreach (var c in cells) if (c.sq != null) Destroy(c.sq.rt.gameObject);
        cells.Clear(); live.Clear();
        var size = self.rect.size; builtFor = size;
        if (size.x <= 0f) return;
        cs = size.x / Cols;
        rows = Mathf.CeilToInt(size.y / cs);
        painted = UIPalette.Version;
        var rnd = new System.Random(7);
        for (int y = 0; y < rows; y++) for (int x = 0; x < Cols; x++)
        {
            bool band = y >= rows - BandRows, edge = y == rows - BandRows - 1;
            var c = new Cell { x = x, y = y, r = (float)rnd.NextDouble(), r2 = (float)rnd.NextDouble() };
            c.hole = band || (edge && rnd.NextDouble() < 0.45); // a ragged edge where the wall meets the band
            c.home = new Vector2((x + 0.5f) * cs, -(y + 0.5f) * cs);
            if (!c.hole) { c.sq = new Wall.Square(wall, Wall.LookOf(c.r, c.r2)); c.sq.Paint(cs); c.sq.rt.anchoredPosition = c.home; }
            cells.Add(c); if (!c.hole) live.Add(c);
        }
        LayoutBand();
        PaintBackdrop();
    }

    // band layout in squares (26 across); title and buttons both Edge from the sides, drops below the band's middle
    const float Edge = 0.73f, TitleFont = 1.66f, TitleDrop = 0.24f, ButtonsDrop = 0.26f, ButtonHeight = 1.4f, ButtonGap = 0.31f;
    static readonly float[] ButtonWidths = { 5.4f, 2.5f, 2.5f, 2.5f }; // Start wider for "Continue: Level 12"

    // the title at the band's left, the buttons in a row at its right, all on the band's middle line
    void LayoutBand()
    {
        float mid = BandRows * cs * 0.5f + cs * 0.1f;
        float row = ButtonGap * (ButtonWidths.Length - 1); foreach (var w in ButtonWidths) row += w;
        float x = 26f - Edge - row; // where Start begins
        if (title != null)
        {
            Anchor(title, new Vector2(0f, 0.5f)); title.sizeDelta = new Vector2((x - Edge) * cs, 2.6f * cs); title.anchoredPosition = new Vector2(Edge * cs, mid - TitleDrop * cs);
            if (title.TryGetComponent(out TMP_Text t)) { t.fontSize = TitleFont * cs; t.alignment = TextAlignmentOptions.MidlineLeft; t.enableAutoSizing = false; }
        }
        for (int i = 0; i < buttons.Count && i < 4; i++)
        {
            var b = buttons[i];
            Anchor(b, new Vector2(0f, 0.5f)); b.sizeDelta = new Vector2(ButtonWidths[i] * cs, ButtonHeight * cs); b.anchoredPosition = new Vector2(x * cs, mid - ButtonsDrop * cs);
            x += (ButtonWidths[i] + ButtonGap);
            var label = b.GetComponentInChildren<TMP_Text>(true);
            if (label != null) { label.enableAutoSizing = true; label.fontSizeMax = 0.5f * cs; label.fontSizeMin = 0.3f * cs; label.fontStyle = i == 0 ? FontStyles.Bold : FontStyles.Normal; label.textWrappingMode = TextWrappingModes.NoWrap; } // one line: shrinks to fit instead of wrapping
        }
    }

    static void Anchor(RectTransform r, Vector2 pivot) { r.anchorMin = r.anchorMax = Vector2.zero; r.pivot = pivot; }

    // the wall whole again (after the transition home)
    public void ResetWhole() { player = false; loop = 0f; foreach (var c in live) { c.alive = true; c.fall = -1f; c.born = -9f; Place(c); } }
    void Place(Cell c) { var t = c.sq.rt; t.gameObject.SetActive(true); t.anchoredPosition = c.home; t.localEulerAngles = Vector3.zero; t.localScale = Vector3.one; }

    void Break(Cell c, Vector2 from, float force)
    {
        c.alive = false; c.broke = time; c.fall = 0f;
        var d = c.home - from; float len = Mathf.Max(1f, d.magnitude);
        c.vx = d.x / len * force + UnityEngine.Random.Range(-50f, 50f); c.vy = UnityEngine.Random.Range(60f, 260f); c.vr = UnityEngine.Random.Range(-340f, 340f);
    }
    void Heal(Cell c) { c.alive = true; c.born = time; c.fall = -1f; Place(c); c.sq.rt.localScale = Vector3.zero; }

    // is the pointer over the bare wall (not a button, the Settings or the Rules pop-up)?
    bool OverWall(Vector2 screen)
    {
        if (EventSystem.current == null) return true;
        var data = new PointerEventData(EventSystem.current) { position = screen };
        EventSystem.current.RaycastAll(data, hits);
        return hits.Count == 0 || hits[0].gameObject == gameObject;
    }

    void Update()
    {
        if (self.rect.size != builtFor) Build();
        if (cells.Count == 0) return;
        float dt = Time.unscaledDeltaTime; time += dt;

        // the player: squares under the pointer break off (unless Settings > Visual turns this off)
        var screen = Pointer();
        var mouse = UnityEngine.InputSystem.Mouse.current;
        bool click = mouse != null && mouse.leftButton.wasPressedThisFrame, moved = (screen - lastPointer).sqrMagnitude > 1f;
        if (WallTouch.On && (moved || click) && OverWall(screen) && RectTransformUtility.ScreenPointToLocalPointInRectangle(wall, screen, null, out var local))
        {
            player = true; lastInput = time;
            foreach (var c in live) if (c.alive && (c.home - local).magnitude < cs * (click ? 2.3f : 0.95f)) Break(c, local, click ? 520f : 240f);
        }
        lastPointer = screen;

        if (player)
        {
            // about half the wall at most: past that the oldest holes fill back in; every hole heals after a while
            var broken = live.FindAll(c => !c.alive); broken.Sort((a, b) => a.broke.CompareTo(b.broke));
            int extra = broken.Count - Mathf.FloorToInt(live.Count * PlayerCap);
            foreach (var c in broken) { if (extra > 0) { Heal(c); extra--; } else if (time - c.broke > HealSeconds) Heal(c); }
            if (time - lastInput > IdleSeconds) { player = false; loop = Hold + Collapse + Empty; } // left alone: fill back in, then the loop
        }
        else
        {
            loop += dt;
            if (loop > Hold + Collapse + Empty + Refill) { loop = 0f; foreach (var c in live) if (!c.alive) Heal(c); }
            float span = Cols + rows;
            float front = loop > Hold && loop < Hold + Collapse ? (loop - Hold) / (Collapse - 0.5f) * span * 1.15f : -1f;
            float refill = loop > Hold + Collapse + Empty ? (loop - Hold - Collapse - Empty) / (Refill - 0.5f) * span * 1.15f : -1f;
            foreach (var c in live)
            {
                float diag = (Cols - c.x) + c.y * 0.9f;
                if (front > 0f && c.alive && diag < front - c.r * 6f) Break(c, c.home + new Vector2(0f, cs), 70f);
                if (refill > 0f && !c.alive && (c.x + (rows - c.y)) < refill - c.r2 * 3f) Heal(c);
            }
        }

        // moving squares: falling ones tumble and shrink, healing ones grow back
        foreach (var c in live)
        {
            var t = c.sq.rt;
            if (c.fall >= 0f)
            {
                c.fall += dt; float k = c.fall;
                if (k > FallSeconds) { if (t.gameObject.activeSelf) t.gameObject.SetActive(false); continue; }
                c.vy -= 1100f * dt;
                t.anchoredPosition += new Vector2(c.vx, c.vy) * dt;
                t.localEulerAngles = new Vector3(0, 0, c.vr * k);
                t.localScale = Vector3.one * (1f - Wall.Ease(k / FallSeconds));
            }
            else if (c.alive && t.localScale.x < 1f) t.localScale = Vector3.one * Wall.Ease((time - c.born) * 2.4f);
        }
    }

    // ---- the screen transition: an overlay wall over everything ----

    // the overlay: every cell gets a back (so nothing shows between squares): the backdrop color over the wall's area, the
    // page color over the band, whose cells show their piece of the title and buttons, so the band goes in squares too
    (RectTransform root, List<(Wall.Square sq, Cell c, float d)> list) Overlay(Canvas canvas, Vector2 from)
    {
        var go = new GameObject("WallTransition", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(Image));
        var r = (RectTransform)go.transform;
        r.SetParent(canvas.rootCanvas.transform, false);
        UIBuilder.Fill(r);
        var cv = go.GetComponent<Canvas>(); cv.overrideSorting = true; cv.sortingOrder = 900;
        var blocker = go.GetComponent<Image>(); blocker.color = Color.clear; // no clicks get through while it plays
        var layer = (RectTransform)new GameObject("Squares", typeof(RectTransform)).transform;
        layer.SetParent(r, false); UIBuilder.Fill(layer); layer.pivot = new Vector2(0f, 1f);
        float max = Mathf.Sqrt(builtFor.x * builtFor.x + builtFor.y * builtFor.y);
        var list = new List<(Wall.Square, Cell, float)>();
        foreach (var c in cells)
        {
            var look = c.hole ? new Wall.Look { kind = Wall.Kind.Plain } : Wall.LookOf(c.r, c.r2);
            var sq = new Wall.Square(layer, look, withBack: true);
            sq.Paint(cs);
            sq.rt.anchoredPosition = c.home;
            bool band = c.y >= rows - BandRows;
            if (!band && backdrop != null) sq.back.color = backdrop.color; // the wall's area sits on its backdrop, as the Home screen shows it (not the page color)
            if (c.hole && band) CutBand(sq, c, layer);
            else if (c.hole) sq.image.enabled = false; // (the ragged edge's gaps: the backdrop shows)
            list.Add((sq, c, Mathf.Clamp01((c.home - from).magnitude / max)));
        }
        return (r, list);
    }

    Vector2 StartPoint() { RectTransformUtility.ScreenPointToLocalPointInRectangle(wall, RectTransformUtility.WorldToScreenPoint(null, startButton.TransformPoint(startButton.rect.center)), null, out var p); return p; }

    // where the transition starts: the pointer (the button just pressed), else the Start button
    Vector2 Origin()
    {
        Vector2 screen;
        if (UnityEngine.InputSystem.Pointer.current != null) screen = Pointer();
        else if (startButton != null) screen = RectTransformUtility.WorldToScreenPoint(null, startButton.TransformPoint(startButton.rect.center));
        else return new Vector2(builtFor.x * 0.5f, -builtFor.y * 0.5f);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(wall, screen, null, out var p);
        return p;
    }

    // a frame step for the transitions, at most 1/30 s: a slow frame (the first level load) no longer skips half of it
    static float Step() => Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);

    // one transition. toHome: the wall flies in over the screen being left, the squares landing last on the Start button
    // (the Start transition played backwards); covered runs once it's whole (switch the screens there) and the title screen
    // is under it. otherwise (Start): the wall breaks open outward from where the player pressed into the next screen
    public IEnumerator Play(Canvas canvas, Action covered, bool toHome)
    {
        if (cells.Count == 0) { covered?.Invoke(); yield break; }
        Repaint(); // the theme may have changed while the title screen was hidden: the backdrop the overlay copies takes the new colors first
        var from = toHome && startButton != null ? StartPoint() : Origin();
        var (root, list) = Overlay(canvas, from);
        var layer = (RectTransform)list[0].sq.rt.parent;
        // each title / button whole on top once all its squares have landed: no lines through it
        var wholes = new List<(GameObject go, List<int> under)>();
        if (toHome) foreach (var p in BandParts())
        {
            var r = InLayer(p, layer); var under = new List<int>();
            for (int i = 0; i < list.Count; i++) if (list[i].c.hole && CellRect(list[i].c).Overlaps(r)) under.Add(i);
            var whole = Copy(p, root); whole.SetActive(false); wholes.Add((whole, under));
        }
        var rnd = new System.Random();
        var motion = list.ConvertAll(e => (vx: (float)(rnd.NextDouble() * 160 - 80), vy: (float)(rnd.NextDouble() * 160 + 120), vr: (float)(rnd.NextDouble() * 500 - 250), jitter: (float)rnd.NextDouble() * 0.08f));
        var at = new float[list.Count];
        void Pose(int i, float k) // 0: in place, 1: fallen and gone
        {
            var (sq, c, _) = list[i]; var m = motion[i]; at[i] = k;
            sq.rt.anchoredPosition = c.home + new Vector2(m.vx * k, m.vy * k - 600f * k * k);
            sq.rt.localEulerAngles = new Vector3(0, 0, m.vr * k);
            sq.rt.localScale = Vector3.one * (1f - k);
            if (sq.back != null) sq.back.enabled = k <= 0f; // only in place: moving, it showed as a dark border
        }
        float t;
        if (toHome) // far squares first, the last ones land on Start
        {
            for (int i = 0; i < list.Count; i++) Pose(i, 1f);
            for (t = 0f; t < 1.4f; t += Step())
            {
                for (int i = 0; i < list.Count; i++) Pose(i, 1f - Mathf.Clamp01((t - ((1f - list[i].d) * 0.85f + motion[i].jitter)) / 0.45f));
                foreach (var (go, under) in wholes) if (!go.activeSelf && under.TrueForAll(i => at[i] <= 0f)) go.SetActive(true);
                yield return null;
            }
            for (int i = 0; i < list.Count; i++) Pose(i, 0f);
        }
        covered?.Invoke();
        if (toHome) ResetWhole(); // the title screen under the overlay matches it square for square, band and all
        else // breaks open outward from where the player pressed
        {
            for (t = 0f; t < 1.6f; t += Step())
            {
                for (int i = 0; i < list.Count; i++)
                {
                    float k = Mathf.Clamp01((t - (list[i].d * 0.85f + motion[i].jitter)) / 0.6f);
                    if (k >= 1f) { if (list[i].sq.rt.gameObject.activeSelf) list[i].sq.rt.gameObject.SetActive(false); }
                    else if (k > 0f) Pose(i, k);
                }
                yield return null;
            }
        }
        Destroy(root.gameObject);
    }

    List<RectTransform> BandParts()
    {
        var parts = new List<RectTransform>();
        foreach (var p in buttons) if (p != null && p.gameObject.activeSelf) parts.Add(p);
        if (title != null && title.gameObject.activeSelf) parts.Add(title);
        return parts;
    }

    Rect CellRect(Cell c) => new Rect(c.home.x - cs / 2f, c.home.y - cs / 2f, cs, cs);

    // a band cell as a window onto the band: a full-size page-colored square (no gap, so the band looks whole while
    // in place) masking look-alike copies of the title and buttons it overlaps; they move with it
    void CutBand(Wall.Square sq, Cell c, RectTransform layer)
    {
        var face = sq.image.rectTransform;
        sq.image.color = UIPalette.Current.background;
        face.sizeDelta = new Vector2(cs, cs);
        sq.image.gameObject.AddComponent<Mask>();
        foreach (var p in BandParts()) if (InLayer(p, layer).Overlaps(CellRect(c))) Copy(p, face);
    }

    // a look-alike of a title or button in the same spot: no button, hover or palette scripts, not clickable
    static GameObject Copy(RectTransform p, Transform parent)
    {
        var copy = (RectTransform)Instantiate(p.gameObject, parent, false).transform;
        copy.position = p.position;
        foreach (var m in copy.GetComponentsInChildren<MonoBehaviour>(true)) if (!(m is Graphic)) m.enabled = false;
        foreach (var g in copy.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        return copy.gameObject;
    }

    static Rect InLayer(RectTransform p, RectTransform layer)
    {
        var w = new Vector3[4]; p.GetWorldCorners(w);
        Vector2 a = layer.InverseTransformPoint(w[0]), b = layer.InverseTransformPoint(w[2]);
        return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
    }
}
