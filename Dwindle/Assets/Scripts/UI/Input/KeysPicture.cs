using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// a picture of the direction keys: four keys round an object, with W A S D or arrows (the arrow keys) on them.
// Level 3's arrow step, the doors pop-up, and the Rules page's Junction and Doors cards. Images with made sprites
// (made Graphics don't draw here)
public static class KeysPicture
{
    public class Cluster
    {
        public readonly Dictionary<Dir, Image> keys = new(); // by the way each key points
        public readonly Dictionary<Dir, Graphic> marks = new(); // the arrow or letter on each key, by way
        public Image body; // the object
    }

    // one group, centered at pos: the object in the middle, a key on each side. key: a key's size
    public static Cluster Make(Transform parent, Vector2 pos, bool arrows, float key, Color cap, Color glyph, Color objectColor, TMP_FontAsset font = null)
    {
        float step = key * Spacing;
        var c = new Cluster();
        var root = new GameObject(arrows ? "Arrow keys" : "WASD keys", typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(parent, false);
        root.anchoredPosition = pos;
        root.sizeDelta = Vector2.one * Size(key);
        var body = c.body = Img("Object", root, Vector2.zero, Vector2.one * key * 0.8f, Circle, objectColor);
        Img("Heading", body.transform, new Vector2(0f, key * 0.04f), Vector2.one * key * 0.32f, Triangle, Color.white); // faces up, as the board's objects
        foreach (var d in DirUtil.All)
        {
            var off = DirUtil.Offset(d);
            var keyImg = Img("Key " + d, root, new Vector2(off.x, off.y) * step, Vector2.one * key, null, cap); // a plain square key
            c.keys[d] = keyImg;
            if (arrows)
            {
                var a = Img("Arrow", keyImg.transform, Vector2.zero, Vector2.one * key * 0.42f, Triangle, glyph);
                a.rectTransform.localEulerAngles = new Vector3(0f, 0f, DirUtil.Angle(d));
                c.marks[d] = a;
            }
            else
            {
                var t = UIBuilder.NewText("Letter", keyImg.transform, Letter(d), key * 0.55f, glyph, font);
                UIBuilder.Fill(t.rectTransform);
                t.alignment = TextAlignmentOptions.Center;
                t.fontStyle = FontStyles.Bold;
                c.marks[d] = t;
            }
        }
        return c;
    }

    // both groups side by side (W A S D left, arrow keys right), centered at pos
    public static void Both(Transform parent, Vector2 pos, float key, float gap, Color cap, Color glyph, Color objectColor, TMP_FontAsset font = null)
    {
        float half = (Size(key) + gap) / 2f;
        Make(parent, pos + new Vector2(-half, 0f), false, key, cap, glyph, objectColor, font);
        Make(parent, pos + new Vector2(half, 0f), true, key, cap, glyph, objectColor, font);
    }

    const float Spacing = 1.12f; // from a key's middle to the object's, in key sizes
    // a group's full width or height
    public static float Size(float key) => key + 2f * key * Spacing;

    static string Letter(Dir d) => d switch { Dir.N => "W", Dir.E => "D", Dir.S => "S", _ => "A" };

    static Image Img(string name, Transform parent, Vector2 pos, Vector2 size, Sprite sprite, Color color)
    {
        var img = UIBuilder.NewImage(name, parent, color);
        img.sprite = sprite;
        img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        img.rectTransform.anchoredPosition = pos;
        img.rectTransform.sizeDelta = size;
        return img;
    }

    // the sprites, made once (again if Unity let them go)
    static Sprite circle, triangle;
    static Sprite Circle => circle != null ? circle : circle = MakeSprite((x, y, n) => n * 0.5f - 1f - Vector2.Distance(new Vector2(x, y), Vector2.one * n * 0.5f));
    static Sprite Triangle => triangle != null ? triangle : triangle = MakeSprite(TriangleUp);

    const int N = 128;
    // inside(x, y, size): how far a pixel's center is inside the shape, in pixels (below 0: outside)
    static Sprite MakeSprite(System.Func<float, float, float, float> inside)
    {
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
                px[y * N + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(0.5f + inside(x + 0.5f, y + 0.5f, N)) * 255f));
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
    }

    // pointing up: the smallest distance to its three edges, inside positive (corners counter-clockwise, so inside is
    // left of each edge)
    static float TriangleUp(float x, float y, float n)
    {
        Vector2 a = new(n * 0.5f, n * 0.92f), b = new(n * 0.08f, n * 0.12f), c = new(n * 0.92f, n * 0.12f), p = new(x, y);
        return Mathf.Min(Edge(p, a, b), Mathf.Min(Edge(p, b, c), Edge(p, c, a)));
    }
    static float Edge(Vector2 p, Vector2 from, Vector2 to)
    {
        var e = (to - from).normalized;
        return e.x * (p.y - from.y) - e.y * (p.x - from.x);
    }
}
