using System.Collections.Generic;
using UnityEngine;

// the Level complete screen's wall: columns of squares piled on the floor, tall at both sides and low in the middle
// under the buttons. each time the screen opens the squares shoot up from below
// into place (EndWindow fades the content in after them); they break off under the mouse (Mosaic hover) and grow back
public class PileWall : MonoBehaviour
{
    const int Cols = HomeWall.Cols;
    const float OffEdge = 0.083f; // how far the outer squares hang past the sides and the bottom, in squares
    const float MidWidth = 8f, MidHeight = 2f; // the low middle under the buttons, in squares

    sealed class Cell { public Wall.Square sq; public float x, y, size, d; }
    readonly List<Cell> cells = new();
    readonly WallTouch touch = new();
    RectTransform rt;
    Vector2 builtFor;
    float shown, sizeY, cs;
    int painted = -1;

    public static PileWall Make(Transform parent)
    {
        var go = new GameObject("PileWall", typeof(RectTransform));
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.SetAsFirstSibling();
        UIBuilder.Fill(r);
        return go.AddComponent<PileWall>();
    }

    void Awake() => rt = (RectTransform)transform;
    void OnEnable() { UIPalette.Changed += Repaint; Repaint(); shown = Time.unscaledTime; } // rises each time the screen opens
    void OnDisable() => UIPalette.Changed -= Repaint;
    void Repaint() { if (Wall.Stale(ref painted)) foreach (var c in cells) c.sq.Paint(c.size); }

    // its own random numbers (a Park-Miller generator), so the same squares come out every time
    sealed class Rng { long s; public Rng(long seed) { s = seed % 2147483647; if (s <= 0) s += 2147483646; } public float Next() { s = s * 16807 % 2147483647; return s / 2147483647f; } }

    void Build()
    {
        foreach (var c in cells) if (c.sq.rt != null) Destroy(c.sq.rt.gameObject);
        cells.Clear();
        var size = rt.rect.size; builtFor = size;
        if (size.x <= 0f) return;
        painted = UIPalette.Version;
        cs = size.x / Cols; sizeY = size.y;
        float rows = size.y / cs;
        // the result and its buttons kept clear (a box measured on a 1280 x 720 screen), and the Home button's corner
        float x0 = 380f / 1280f * size.x - 0.6f * cs, x1 = 900f / 1280f * size.x + 0.6f * cs, y0 = 150f / 720f * size.y - 0.6f * cs, y1 = 610f / 720f * size.y + 0.6f * cs;
        bool InContent(float x, float y) { float px = x * cs, py = y * cs; return px > x0 && px < x1 && py > y0 && py < y1; }
        Wall.Look Plain(float r2) => new Wall.Look { kind = Wall.Kind.Plain, shade = Mathf.Min(3, (int)(r2 * 4)) };
        Wall.Look Accent(float r2) => new Wall.Look { kind = Wall.Kind.Accent, shade = Mathf.Min(2, (int)(r2 * 3)) };
        var P = new Rng(7);
        for (int col = 0; col < Cols; col++)
        {
            float u = Mathf.Abs(col + 0.5f - Cols / 2f) / (Cols / 2f); // tall at both sides, low in the middle
            int h = Mathf.FloorToInt(1f + 5.5f * Mathf.Pow(u, 1.6f) + (P.Next() - 0.5f) * 2.2f + 0.5f);
            if (Mathf.Abs(col + 0.5f - Cols / 2f) < MidWidth / 2f) h = Mathf.Min(h, Mathf.RoundToInt(MidHeight));
            for (int j = 0; j < h; j++)
            {
                float r = P.Next(), r2 = P.Next(), keep = P.Next(); bool top = j == h - 1;
                if (top && j > 0 && keep < 0.2f) continue;
                float x = col + 0.5f, y = rows - j - 0.5f;
                if (InContent(x, y)) continue;
                float d = j * 0.12f + P.Next() * 0.25f; // when it rises: the bottom rows first
                var look = x < 2.2f && y + OffEdge < 2.2f ? Plain(0f) : r < 0.12f ? Accent(r2) : Plain(r2); // (plain by the Home button)
                x += x < Cols / 2f ? -OffEdge : OffEdge; // past the sides, and sunk into the bottom edge
                var c = new Cell { sq = new Wall.Square(transform, look), x = x * cs, y = -(y + OffEdge) * cs, size = cs * (top ? 0.85f : 1f), d = d };
                c.sq.rt.anchoredPosition = new Vector2(c.x, c.y);
                c.sq.Paint(c.size);
                cells.Add(c);
            }
        }
        touch.Clear(); foreach (var c in cells) touch.Add(c.sq.rt);
    }

    void Update()
    {
        if (rt.rect.size != builtFor) Build();
        float since = Time.unscaledTime - shown;
        if (since <= 3f) // shooting up from below the screen into place
            foreach (var c in cells)
            {
                float f = Wall.Ease((since - c.d * 0.8f - 0.1f) / 0.55f);
                c.sq.rt.localScale = f > 0f ? Vector3.one : Vector3.zero;
                c.sq.rt.anchoredPosition = new Vector2(c.x, c.y - (1f - f) * (sizeY + c.y + 2f * cs + c.d * 4f * cs));
            }
        touch.Update(rt, cs * 0.95f);
    }
}
