using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// the answer hint on the board: a still outline on its tile or arrow, and the rewind's loading ring. part of BoardView
public partial class BoardView
{
    [Header("Hints")]
     [System.NonSerialized] public float hintFrameWidth = 7f; // the frame on the tile the answer placed
     [System.NonSerialized] public float hintPulseSeconds = 1.5f;
     [System.NonSerialized] public float hintPulseDepth = 0.35f; // how far things that pulse with the hints fade

    RectTransform hintsRoot;
    Graphic hintedArrow; // the answer's arrow while the game asks for a way (arrowFrame outlines it)
    readonly List<Image> arrowFrame = new List<Image>();
    readonly List<Image> tileFrame = new List<Image>(); // the frame on the answer's last tile

    static Color HintColor => UIPalette.Current.hint;

    // the outlines' color: the theme's contrast color (as the HUD's titles and icon buttons)
    public Color ArrowOutlineColor => UIPalette.Current.contrastColor;

    // 1 at full, down to 1 - depth: for anything that pulses with the hints (the guide's word badges)
    public float HintPulseLevel => 1f - hintPulseDepth * (0.5f - 0.5f * Mathf.Cos(Time.unscaledTime * 2f * Mathf.PI / hintPulseSeconds));

    // replaces whatever hints were drawn. outline: the square of the tile the answer just placed (null: none)
    public void ShowHints(Vector2Int? outline)
    {
        MakeHintsRoot();
        tileFrame.Clear(); // the old frame went with the hints root
        guideOutline = null;
        if (level == null || !(outline is Vector2Int q)) return;
        var box = (RectTransform)new GameObject("Outline", typeof(RectTransform)).transform;
        box.SetParent(hintsRoot, false);
        box.anchorMin = box.anchorMax = box.pivot = new Vector2(0.5f, 0.5f);
        box.anchoredPosition = CellPos(q);
        box.sizeDelta = Vector2.one * (CellSize - CellGap);
        SquareFrame(box, CellSize - CellGap, hintFrameWidth, tileFrame);
        guideOutline = box;
    }

    // for the hint guide: the answer's outlined tile and arrow
    RectTransform guideOutline;
    public RectTransform HintOutlineRect => guideOutline;
    public RectTransform HintedArrowRect => hintedArrow != null ? hintedArrow.rectTransform : null;
    public Dir? HintedWay { get { if (hintedArrow == null) return null; foreach (var kv in arrowGraphics) if (kv.Value == hintedArrow) return kv.Key; return null; } } // the way the outlined arrow points

    // the answer's arrow: a square frame around it (null: none). it goes with the arrows
    public void SetHintedArrow(Dir? way)
    {
        foreach (var bar in arrowFrame) if (bar != null) Destroy(bar.gameObject);
        arrowFrame.Clear();
        hintedArrow = way is Dir d && arrowGraphics.TryGetValue(d, out var g) ? g : null;
        if (hintedArrow == null) return;
        var r = hintedArrow.rectTransform;
        float s = Mathf.Max(r.rect.width, r.rect.height) * 1.6f;
        SquareFrame(r, s, Mathf.Max(3f, s * 0.12f), arrowFrame);
    }

    // four bars making a square frame of side s, w thick, centred in parent; kept in bars (Update colors them)
    void SquareFrame(RectTransform parent, float s, float w, List<Image> bars)
    {
        foreach (var (pos, size) in new[] {
            (new Vector2(0f, (s - w) / 2f), new Vector2(s, w)), (new Vector2(0f, -(s - w) / 2f), new Vector2(s, w)),
            (new Vector2(-(s - w) / 2f, 0f), new Vector2(w, s - 2f * w)), (new Vector2((s - w) / 2f, 0f), new Vector2(w, s - 2f * w)) })
        {
            var bar = UIBuilder.NewImage("HintFrame", parent, ArrowOutlineColor);
            bar.raycastTarget = false;
            var brt = bar.rectTransform;
            brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(0.5f, 0.5f);
            brt.anchoredPosition = pos; brt.sizeDelta = size;
            bars.Add(bar);
        }
    }

    // while a hint rewinds: a loading ring turning on the square where it will act
    Image rewindSpinner;
    public void ShowRewindSpinner(Vector2Int p)
    {
        HideRewindSpinner();
        if (objectsRoot == null || Cells == null || Cells[p.x, p.y] == null) return;
        rewindSpinner = UIBuilder.NewImage("RewindSpinner", objectsRoot, UIPalette.Current.contrastColor);
        rewindSpinner.raycastTarget = false;
        rewindSpinner.sprite = NotchRing(spinnerThickness);
        var rt = rewindSpinner.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = Vector2.one * CellSize * spinnerSize;
        rt.anchoredPosition = CellPos(p);
        rt.SetAsLastSibling(); // over the objects
    }
    public void HideRewindSpinner() { if (rewindSpinner != null) Destroy(rewindSpinner.gameObject); rewindSpinner = null; }

    [Tooltip("The rewind's loading ring: its size against a square, its ring's thickness against its size, and turns per second")]
    [Range(0.2f, 1f)] public float spinnerSize = 0.5f;
    [Range(0.04f, 0.3f)] public float spinnerThickness = 0.14f;
    [Min(0f)] public float spinnerTurns = 0.9f;

    // a loading ring with a gap at the top and round ends (as the circle-notch icon), white, drawn once per thickness
    static Sprite notchSprite; static float notchThickness = -1f;
    static Sprite NotchRing(float thickness)
    {
        if (notchSprite != null && Mathf.Approximately(notchThickness, thickness)) return notchSprite;
        const int N = 128;
        float c = (N - 1) / 2f, half = N * thickness / 2f, r = N / 2f - half - 1f; // the ring's middle line, inside the texture
        const float gapFrom = 66f, gapTo = 114f; // the gap at the top, in degrees from the right, as the icon's
        Vector2 End(float deg) => new Vector2(c + r * Mathf.Cos(deg * Mathf.Deg2Rad), c + r * Mathf.Sin(deg * Mathf.Deg2Rad));
        Vector2 e1 = End(gapFrom), e2 = End(gapTo);
        var px = new Color32[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                var q = new Vector2(x, y);
                float deg = Mathf.Repeat(Mathf.Atan2(y - c, x - c) * Mathf.Rad2Deg, 360f);
                float d = deg > gapFrom && deg < gapTo
                    ? Mathf.Min(Vector2.Distance(q, e1), Vector2.Distance(q, e2)) - half // in the gap: only the round ends reach here
                    : Mathf.Abs(Vector2.Distance(q, new Vector2(c, c)) - r) - half;    // along the ring
                px[y * N + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(0.5f - d) * 255f)); // a soft edge, one pixel wide
            }
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        tex.SetPixels32(px); tex.Apply();
        notchThickness = thickness;
        return notchSprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f));
    }

    // the outlines in the theme's colors now (still, no pulsing)
    void Update()
    {
        if (rewindSpinner != null) // turning, in the theme's contrast color
        {
            rewindSpinner.rectTransform.Rotate(0f, 0f, -360f * spinnerTurns * Time.unscaledDeltaTime); // clockwise, as loading rings go
            rewindSpinner.color = UIPalette.Current.contrastColor;
        }
        if (arrowFrame.Count > 0 || tileFrame.Count > 0)
        {
            var oc = ArrowOutlineColor;
            foreach (var bar in arrowFrame) if (bar != null) bar.color = oc;
            foreach (var bar in tileFrame) if (bar != null) bar.color = oc;
        }
    }

    // a layer above the tiles and rings, below the objects; it never takes the mouse
    void MakeHintsRoot()
    {
        if (hintsRoot != null) { UIBuilder.Clear(hintsRoot); return; }
        var go = new GameObject("Hints", typeof(RectTransform), typeof(CanvasGroup));
        hintsRoot = (RectTransform)go.transform;
        hintsRoot.SetParent(objectsRoot.parent, false);
        hintsRoot.anchorMin = objectsRoot.anchorMin;
        hintsRoot.anchorMax = objectsRoot.anchorMax;
        hintsRoot.pivot = objectsRoot.pivot;
        hintsRoot.anchoredPosition = objectsRoot.anchoredPosition;
        hintsRoot.sizeDelta = objectsRoot.sizeDelta;
        hintsRoot.localScale = objectsRoot.localScale;
        hintsRoot.SetSiblingIndex(objectsRoot.GetSiblingIndex());
        KeepDoorsOnTop(); // the doors stay above the hints
        var group = go.GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
    }
}
