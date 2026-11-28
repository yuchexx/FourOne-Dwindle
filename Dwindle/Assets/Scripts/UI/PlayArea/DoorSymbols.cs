using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// each door pair's symbol (A open triangle, B open diamond, C sparkle, D asterisk, E bowtie, F wave, G open hexagon,
// H open star), drawn once as a white sprite; shapes in a 100 box, y down, outlines with sharp corners
public static class DoorSymbols
{
    public const string ImageName = "Symbol"; // the symbol's Image: door recolors skip it
    public static float scale => UIPalette.Current.doorSymbolSize; // the symbol's size against its badge (UIPalette, Door symbols)
    const int Size = 128;
    static readonly Dictionary<string, Sprite> cache = new();

    // outlines: a shape and its stroke width (the stroke sits on the outline, half each side)
    static readonly Dictionary<string, (Vector2[] shape, float stroke)> outlines = new()
    {
        ["A"] = (P(50, 24, 77, 73, 23, 73), 13f),
        ["B"] = (P(50, 22, 78, 50, 50, 78, 22, 50), 13f),
        ["G"] = (P(36, 24, 64, 24, 78, 50, 64, 76, 36, 76, 22, 50), 12f),
        ["H"] = (P(50, 22, 57.5f, 41, 78, 41, 61.5f, 53, 68, 74, 50, 61.5f, 32, 74, 38.5f, 53, 22, 41, 42.5f, 41), 9f),
    };
    static readonly Dictionary<string, Vector2[]> filled = new()
    {
        ["C"] = Curves(new Vector2(50, 12), (55, 45, 88, 50), (55, 55, 50, 88), (45, 55, 12, 50), (45, 45, 50, 12)), // a four-point sparkle
        ["E"] = P(18, 24, 50, 46, 82, 24, 82, 76, 50, 54, 18, 76),                                               // a bowtie
    };
    static readonly Vector2[] wave = Curves(new Vector2(14, 58), (32, 30, 50, 50), (68, 70, 86, 42)); // F: a wave line, 13 wide, square ends

    static readonly Dictionary<string, Vector2[][]> rings = new(); // outlines as outer and inner shapes (made once)

    public static bool Has(string label) => label == "D" || label == "F" || outlines.ContainsKey(label) || filled.ContainsKey(label);

    // the symbol inside a door badge (null: no symbol for this label, keep the letter)
    public static Image Add(RectTransform badge, string label, Color color) => Add(badge, label, color, badge.sizeDelta * scale);
    public static Image Add(RectTransform badge, string label, Color color, Vector2 size)
    {
        var sprite = For(label);
        if (sprite == null) return null;
        var go = new GameObject(ImageName, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(badge, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    public static Sprite For(string label)
    {
        if (label == null || !Has(label)) return null;
        if (cache.TryGetValue(label, out var s) && s != null) return s;
        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[Size * Size];
        float unit = Size / 100f; // pixels per unit of the 100 box
        for (int j = 0; j < Size; j++)
            for (int i = 0; i < Size; i++)
            {
                var p = new Vector2((i + 0.5f) / unit, 100f - (j + 0.5f) / unit); // the 100 box, y down
                float a = Mathf.Clamp01(0.5f - Distance(label, p) * unit);
                px[j * Size + i] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        s = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
        s.name = "Door " + label;
        cache[label] = s;
        return s;
    }

    // signed distance to the symbol's edge (negative inside), in units of the 100 box
    static float Distance(string label, Vector2 p)
    {
        if (outlines.TryGetValue(label, out var o))
        {
            if (!rings.TryGetValue(label, out var r)) rings[label] = r = new[] { Offset(o.shape, o.stroke / 2f), Offset(o.shape, -o.stroke / 2f) };
            return Mathf.Max(Polygon(r[0], p), -Polygon(r[1], p)); // inside the outer edge, outside the inner one
        }
        if (filled.TryGetValue(label, out var f)) return Polygon(f, p);
        if (label == "D") // an asterisk: three bars, 12 by 68, turned 0, 60 and 120 degrees
        {
            float d = float.MaxValue;
            for (int k = 0; k < 3; k++) d = Mathf.Min(d, Box(Rotate(p - new Vector2(50, 50), -60f * k), new Vector2(6f, 34f)));
            return d;
        }
        return Line(wave, p, 6.5f); // F
    }

    // a convex or star shape moved out (or in, when negative) by w, corners kept sharp
    static Vector2[] Offset(Vector2[] v, float w)
    {
        int n = v.Length; float area = 0f;
        for (int i = 0; i < n; i++) { var a = v[i]; var b = v[(i + 1) % n]; area += a.x * b.y - b.x * a.y; }
        float side = area > 0f ? 1f : -1f; // which side is out
        var res = new Vector2[n];
        for (int i = 0; i < n; i++)
        {
            Vector2 prev = v[(i + n - 1) % n], cur = v[i], next = v[(i + 1) % n];
            Vector2 n1 = Normal(prev, cur) * side, n2 = Normal(cur, next) * side;
            Vector2 bis = (n1 + n2).normalized;
            float cos = Mathf.Max(0.1f, Vector2.Dot(bis, n1));
            res[i] = cur + bis * (w / cos);
        }
        return res;
    }
    static Vector2 Normal(Vector2 a, Vector2 b) { var e = (b - a).normalized; return new Vector2(e.y, -e.x); }

    static float Polygon(Vector2[] v, Vector2 p)
    {
        float best = float.MaxValue; bool inside = false;
        for (int i = 0, j = v.Length - 1; i < v.Length; j = i++)
        {
            Vector2 a = v[j], b = v[i], e = b - a, w = p - a;
            float t = Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
            best = Mathf.Min(best, (w - e * t).magnitude);
            if ((a.y > p.y) != (b.y > p.y) && p.x < a.x + (p.y - a.y) / (b.y - a.y) * (b.x - a.x)) inside = !inside;
        }
        return inside ? -best : best;
    }

    static float Box(Vector2 p, Vector2 half)
    {
        var d = new Vector2(Mathf.Abs(p.x) - half.x, Mathf.Abs(p.y) - half.y);
        return Mathf.Min(Mathf.Max(d.x, d.y), 0f) + Vector2.Max(d, Vector2.zero).magnitude;
    }
    static Vector2 Rotate(Vector2 p, float deg) { float r = deg * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r); return new Vector2(c * p.x - s * p.y, s * p.x + c * p.y); }

    // a line of half width w through the points, its ends squared off
    static float Line(Vector2[] v, Vector2 p, float w)
    {
        float best = float.MaxValue;
        for (int i = 0; i + 1 < v.Length; i++)
        {
            Vector2 a = v[i], b = v[i + 1], e = b - a, q = p - a;
            float len = e.magnitude, t = Vector2.Dot(q, e) / len;
            bool first = i == 0, last = i + 2 == v.Length;
            var dir = e / len; var nrm = new Vector2(-dir.y, dir.x);
            float across = Mathf.Abs(Vector2.Dot(q, nrm)), d;
            if (first && t < 0f) d = Mathf.Max(-t - w, across - w);            // a square end, reaching out by w
            else if (last && t > len) d = Mathf.Max(t - len - w, across - w);
            else { float along = t < 0f ? -t : t > len ? t - len : 0f; d = Mathf.Sqrt(along * along + across * across) - w; }
            best = Mathf.Min(best, d);
        }
        return best;
    }

    // quadratic curves from a start point, each (control x, control y, end x, end y), as points
    static Vector2[] Curves(Vector2 start, params (float cx, float cy, float x, float y)[] parts)
    {
        var pts = new List<Vector2> { start }; var from = start;
        foreach (var (cx, cy, x, y) in parts)
        {
            Vector2 c = new(cx, cy), to = new(x, y);
            for (int k = 1; k <= 16; k++) { float t = k / 16f; pts.Add((1 - t) * (1 - t) * from + 2 * (1 - t) * t * c + t * t * to); }
            from = to;
        }
        if (pts.Count > 1 && pts[^1] == pts[0]) pts.RemoveAt(pts.Count - 1); // a closed shape: no repeated point
        return pts.ToArray();
    }

    static Vector2[] P(params float[] xy)
    {
        var v = new Vector2[xy.Length / 2];
        for (int i = 0; i < v.Length; i++) v[i] = new Vector2(xy[2 * i], xy[2 * i + 1]);
        return v;
    }
}
