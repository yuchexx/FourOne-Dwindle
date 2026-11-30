using UnityEngine;
using UnityEngine.UI;

// the mosaic wall's squares: plain squares in shades, a few accent squares, lit tiles with a road, and squares holding an
// object. shared by every wall (the title screen and its transition, the Levels page, the Leave, Rules and Level complete
// screens)
public static class Wall
{
    // what a square shows, from two random numbers kept per square (so a repaint keeps the same pattern)
    public enum Kind { Plain, Accent, Tile, Object }
    public struct Look { public Kind kind; public int shade; public string arms; public int obj; }

    const float LitShare = 0.035f, ObjectShare = 0.012f, AccentShare = 0.12f;
    static readonly string[] Arms = { "EW", "NS", "ES", "SW", "NE", "WN", "NES", "ESW" };

    public static Look LookOf(float r, float r2)
    {
        if (r < LitShare) return new Look { kind = Kind.Tile, arms = Arms[Mathf.Min(7, (int)(r2 * 8))] };
        if (r < LitShare + ObjectShare) return new Look { kind = Kind.Object, obj = Mathf.Min(5, (int)(r2 * 6)) };
        if (r < LitShare + ObjectShare + AccentShare) return new Look { kind = Kind.Accent, shade = Mathf.Min(2, (int)(r2 * 3)) };
        return new Look { kind = Kind.Plain, shade = Mathf.Min(3, (int)(r2 * 4)) };
    }
    // no tiles with a road, no objects: plain squares in their place
    public static Look PlainLookOf(float r, float r2) { var look = LookOf(r, r2); return look.kind == Kind.Tile || look.kind == Kind.Object ? new Look { kind = Kind.Plain, shade = Mathf.Min(3, (int)(r2 * 4)) } : look; }

    // ---- the colors: worked out once per palette change and shared by every square ----

    sealed class Colors { public Color[] plain, accent; public Color tile, road, objectBack; }
    static Colors colors; static int colorsVersion = -1;
    static Colors Now { get { if (colors == null || colorsVersion != UIPalette.Version) { colors = Make(); colorsVersion = UIPalette.Version; } return colors; } }

    // a wall repaints only when the palette changed since it last painted (on showing again, or the palette's Changed)
    public static bool Stale(ref int painted) { if (painted == UIPalette.Version) return false; painted = UIPalette.Version; return true; }

    // dark: plain shades between the page and the board color, the accents Purple's accent turned to the theme (as bright
    // and strong as in Purple; High contrast: its own accent). light: flipped, the plain squares a soft theme color and the
    // accents pale tints of it (Light + High contrast: stronger and spread in lightness, as every light color). the
    // board's colors are turned to the theme as the page is (the board itself stays as it is)
    static Colors Make()
    {
        var p = UIPalette.Current;
        var c = new Colors { tile = UIPalette.ThemeTurn(p.squares), road = UIPalette.ThemeTurn(p.tilePaths) };
        if (UIPalette.LightMode)
        {
            var (_, kc, kh) = OkColor.Lch(p.accent);
            Color F(float l, float share) => LightContrast(OkColor.Make(l, kc * share, kh));
            c.plain = new[] { F(0.82f, 0.45f), F(0.78f, 0.5f), F(0.74f, 0.55f), F(0.85f, 0.4f) };
            c.accent = new[] { F(0.97f, 0.1f), F(0.94f, 0.16f), F(0.91f, 0.22f) };
            c.objectBack = c.plain[2];
            return c;
        }
        Color bg = p.background, b = UIPalette.ThemeTurn(p.board), a = DarkAccent;
        c.plain = new[] { Color.Lerp(bg, b, 0.35f), Color.Lerp(bg, b, 0.65f), b, Shift(b, 0.03f) };
        c.accent = new[] { a, Shift(a, -0.12f), Shift(a, -0.2f) };
        c.objectBack = b;
        return c;
    }
    public static Color DarkAccent => UIPalette.HighContrast ? UIPalette.Current.accent : UIPalette.Turned(UIPalette.Current.defaultAccent); // (the ending's confetti too)
    static Color LightContrast(Color c) { if (!UIPalette.LightContrast) return c; var (l, ch, h) = OkColor.Lch(c); return UIPalette.Spread(OkColor.Make(l, ch * UIPalette.Current.highContrastVivid, h, c.a)); }
    static Color Shift(Color c, float by) { var (l, ch, h) = OkColor.Lch(c); return OkColor.Make(Mathf.Clamp01(l + by), ch, h, c.a); }
    static Color ObjectColor(int i) => i switch { 0 => ObjectColors.Red, 1 => ObjectColors.Orange, 2 => ObjectColors.Green, 3 => ObjectColors.Cyan, 4 => ObjectColors.Blue, _ => ObjectColors.Purple };

    // one square: its Image, and children for a road or an object, made when first needed
    public sealed class Square
    {
        public RectTransform rt; public Image image; public Look look;
        public Image back; // a page-colored square behind it, for walls that must hide what's under them
        Image[] arms; Image hub, dot;

        public Square(Transform parent, Look look, bool withBack = false)
        {
            var go = new GameObject("Square", typeof(RectTransform));
            rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            if (withBack) back = NewImage("Back", rt);
            image = NewImage("Face", rt);
            this.look = look;
        }

        // size: the cell; face: its share of the cell (the gap between squares)
        public void Paint(float size, float face = 0.9f)
        {
            var c = Now;
            rt.sizeDelta = new Vector2(size, size);
            if (back != null) { Fill(back.rectTransform, 1.02f); back.color = UIPalette.Current.background; }
            Fill(image.rectTransform, face);
            image.color = look.kind switch { Kind.Tile => c.tile, Kind.Object => c.objectBack, Kind.Accent => c.accent[look.shade], _ => c.plain[look.shade] };
            if (look.kind == Kind.Tile) PaintRoad(size * face, c.road);
            if (look.kind == Kind.Object) PaintObject(size * face);
        }

        void PaintRoad(float s, Color col)
        {
            if (arms == null)
            {
                arms = new Image[4];
                for (int i = 0; i < 4; i++) arms[i] = NewImage("Road", image.rectTransform);
                hub = NewImage("Hub", image.rectTransform);
            }
            float w = s * 0.26f, h = s / 2f;
            const string dirs = "NESW";
            for (int i = 0; i < 4; i++)
            {
                bool on = look.arms.IndexOf(dirs[i]) >= 0;
                arms[i].gameObject.SetActive(on);
                if (!on) continue;
                var a = arms[i].rectTransform; a.anchorMin = a.anchorMax = new Vector2(0.5f, 0.5f);
                a.sizeDelta = i == 0 || i == 2 ? new Vector2(w, h) : new Vector2(h, w);
                a.anchoredPosition = i switch { 0 => new Vector2(0, h / 2), 1 => new Vector2(h / 2, 0), 2 => new Vector2(0, -h / 2), _ => new Vector2(-h / 2, 0) };
                arms[i].color = col;
            }
            var hr = hub.rectTransform; hr.anchorMin = hr.anchorMax = new Vector2(0.5f, 0.5f); hr.sizeDelta = new Vector2(w, w); hr.anchoredPosition = Vector2.zero; hub.color = col;
        }

        void PaintObject(float s)
        {
            if (dot == null) { dot = NewImage("Object", image.rectTransform); dot.sprite = Circle(); }
            var d = dot.rectTransform; d.anchorMin = d.anchorMax = new Vector2(0.5f, 0.5f); d.sizeDelta = new Vector2(s * 0.6f, s * 0.6f); d.anchoredPosition = Vector2.zero;
            dot.color = ObjectColor(look.obj);
        }
    }

    static Image NewImage(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>(); img.raycastTarget = false;
        return img;
    }

    // centered in its parent at a share of its size
    static void Fill(RectTransform rt, float share)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = ((RectTransform)rt.parent).sizeDelta * share;
        rt.anchoredPosition = Vector2.zero;
    }

    // a soft-edged white circle, for the objects
    static Sprite circle;
    public static Sprite Circle()
    {
        if (circle != null) return circle;
        const int n = 64; var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n]; float r = n / 2f - 1f;
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float d = Mathf.Sqrt((x + 0.5f - n / 2f) * (x + 0.5f - n / 2f) + (y + 0.5f - n / 2f) * (y + 0.5f - n / 2f));
            px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(r - d + 0.5f) * 255));
        }
        tex.SetPixels32(px); tex.Apply();
        return circle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
    }

    public static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
}
