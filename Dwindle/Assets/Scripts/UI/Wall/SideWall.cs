using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// a strip of the mosaic wall down a window's right side (the Rules window), thinning toward the middle; plain squares,
// the outer ones half past the edges and cut there. the squares break off under the mouse (Mosaic hover) and grow back
public class SideWall : MonoBehaviour
{
    int across = 26;   // squares across the window (sets their size)
    float depth = 1f;  // how many squares in from the edge it reaches

    sealed class Cell { public Wall.Square sq; public float size; }
    readonly List<Cell> cells = new();
    readonly WallTouch touch = new();
    RectTransform rt;
    Vector2 builtFor;
    float cs;
    int painted = -1;

    // a wall filling parent as its first child, behind everything there, cut at its edges
    public static SideWall Make(Transform parent, float square, float depth)
    {
        var go = new GameObject("SideWall", typeof(RectTransform), typeof(RectMask2D));
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.SetAsFirstSibling();
        UIBuilder.Fill(r);
        var w = go.AddComponent<SideWall>();
        w.across = Mathf.Max(4, Mathf.RoundToInt(((RectTransform)parent).rect.width / square)); w.depth = Mathf.Max(1f, depth);
        return w;
    }

    void Awake() => rt = (RectTransform)transform;
    void OnEnable() { UIPalette.Changed += Repaint; Repaint(); }
    void OnDisable() => UIPalette.Changed -= Repaint;
    void Repaint() { if (Wall.Stale(ref painted)) foreach (var c in cells) c.sq.Paint(c.size); }

    void Build()
    {
        foreach (var c in cells) if (c.sq.rt != null) Destroy(c.sq.rt.gameObject);
        cells.Clear();
        var size = rt.rect.size; builtFor = size;
        if (size.x <= 0f) return;
        painted = UIPalette.Version;
        cs = size.x / across;
        float csy = size.y / Mathf.Max(1, Mathf.RoundToInt(size.y / cs)); // rows fitting the height, the outer ones half past the top and bottom
        int n = Mathf.CeilToInt(Mathf.Sqrt(size.x * size.x + size.y * size.y) / cs) + 1;
        float firstX = 0.5f * cs - n * cs / 2f, firstY = 0.5f * csy - n * csy / 2f;
        var shift = new Vector2(Mathf.Repeat(-size.x / 2f - firstX, cs), Mathf.Repeat(size.y / 2f - firstY, csy));
        var rnd = new System.Random(3);
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float r = (float)rnd.NextDouble(), r2 = (float)rnd.NextDouble(), keep = (float)rnd.NextDouble();
            var p = new Vector2((x + 0.5f) * cs - n * cs / 2f, (y + 0.5f) * csy - n * csy / 2f) + shift;
            if (Mathf.Abs(p.x) > size.x / 2f + cs || Mathf.Abs(p.y) > size.y / 2f + cs) continue; // off the window
            float e = (size.x / 2f - p.x) / cs; // squares in from the right edge
            if (e > depth || keep < e / depth) continue; // thinning out toward the middle
            var c = new Cell { sq = new Wall.Square(transform, Wall.PlainLookOf(r, r2)), size = cs * (1f - 0.5f * Mathf.Max(0f, e) / depth) };
            c.sq.rt.anchorMin = c.sq.rt.anchorMax = new Vector2(0.5f, 0.5f);
            c.sq.rt.anchoredPosition = p;
            c.sq.Paint(c.size);
            cells.Add(c);
        }
        touch.Clear(); foreach (var c in cells) touch.Add(c.sq.rt);
    }

    void Update()
    {
        if (rt.rect.size != builtFor) Build();
        touch.Update(rt, cs * 0.95f);
    }
}
