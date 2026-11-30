using System.Collections.Generic;
using UnityEngine;

// a quiet piece of the mosaic wall on a screen: a strip along the top or bottom thinning out toward its far end (the
// Levels page), or a corner thinning out along a curve (the Leave screen). the squares break off under the mouse
// (Mosaic hover) and grow back
public class WallPatch : MonoBehaviour
{
    public enum Edge { Top, Bottom, Corner }

    public Edge edge = Edge.Top;
    public int cols = HomeWall.Cols; // squares across the whole width (sets their size)
    public int rows = 2;             // strips: rows deep; corners: how far they reach
    public float span = 1f;          // strips: the share of the width
    public bool fromRight;           // the strip or corner starts at the right edge
    public bool fromBottom;          // corners: a bottom one
    public bool plain;               // no tiles with a road, no objects
    public float offEdge;            // corners: how far past the edges the outer squares hang, in squares
    public int seed = 1;
    public Vector2Int[] moveFrom; public Vector3[] moveTo; // strips: single squares moved: step along the strip, row from the edge (-0.5: half off it), size as a share of a square (0: its own)

    sealed class Cell { public Wall.Square sq; public float x, y, size; }
    readonly List<Cell> cells = new();
    readonly WallTouch touch = new();
    RectTransform rt;
    Vector2 builtFor;
    float cs;
    int painted = -1;

    // a full-screen patch as the first child of parent, so it sits behind everything there
    public static WallPatch Make(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.SetAsFirstSibling();
        UIBuilder.Fill(r);
        return go.AddComponent<WallPatch>();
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
        cs = size.x / cols;
        painted = UIPalette.Version; // painted now, below
        var rnd = new System.Random(seed);
        float R() => (float)rnd.NextDouble();
        if (edge == Edge.Corner) // thick in the corner, thinning to points far along each edge (the curve bows in)
        {
            float down = rows * 1.8f, across = down * size.x / Mathf.Max(1f, size.y); // further along the long edge, like the screen
            for (int j = 0; j < Mathf.CeilToInt(down); j++) for (int i = 0; i < Mathf.CeilToInt(across); i++)
            {
                float r = R(), r2 = R(), keep = R();
                float e = Mathf.Pow(Mathf.Pow((i + 0.5f) / across, 0.7f) + Mathf.Pow((j + 0.5f) / down, 0.7f), 1f / 0.7f); // 0 in the corner, 1 on the curve
                if (e >= 1f || (e > 0.75f && keep < (e - 0.75f) / 0.25f * 0.6f)) continue; // solid inside, the outer band thinning
                float px = (i + 0.5f - offEdge) * cs, py = (j + 0.5f - offEdge) * cs; // from the corner
                Add(fromRight ? size.x - px : px, fromBottom ? -(size.y - py) : -py, cs * (1f - 0.4f * Mathf.Max(0f, e - 0.5f) / 0.5f), r, r2);
            }
        }
        else // a strip, the squares dropping out and shrinking toward its far end
        {
            int across = Mathf.CeilToInt(Mathf.CeilToInt(size.x / cs - 0.01f) * span);
            float bottom = Mathf.CeilToInt(size.y / cs) * cs; // (the Levels page's old grid: a little past the bottom edge)
            for (int y = 0; y < rows; y++) for (int i = 0; i < across; i++)
            {
                float f = i / (float)across, r = R(), r2 = R();
                if (R() < f * 1.1f) continue;
                var at = new Vector3(i, y, 0f);
                int moved = moveFrom != null ? System.Array.IndexOf(moveFrom, new Vector2Int(i, y)) : -1;
                if (moved >= 0 && moveTo != null && moved < moveTo.Length) at = moveTo[moved]; // keeps its look
                float s = at.z > 0f ? cs * at.z : cs * (1f - f * 0.5f);
                float a = (at.x + 0.5f) * cs, d = (at.y + 0.5f) * s; // along the edge; in from it (smaller squares stack closer to it)
                Add(fromRight ? size.x - a : a, edge == Edge.Top ? -d : -(bottom - d), s, r, r2);
            }
        }
        touch.Clear(); foreach (var c in cells) touch.Add(c.sq.rt);
    }

    void Add(float x, float y, float size, float r, float r2)
    {
        var c = new Cell { sq = new Wall.Square(transform, plain ? Wall.PlainLookOf(r, r2) : Wall.LookOf(r, r2)), x = x, y = y, size = size };
        c.sq.Paint(size);
        c.sq.rt.anchoredPosition = new Vector2(x, y);
        cells.Add(c);
    }

    void Update()
    {
        if (rt.rect.size != builtFor) Build();
        touch.Update(rt, cs * 0.95f);
    }
}
