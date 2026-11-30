using TMPro;
using UnityEngine;
using UnityEngine.UI;

// small UI parts built in code: images, texts, rows and badges. none of them take the mouse
public static class UIBuilder
{
    // hidden now (out of any layout), destroyed at the end of the frame
    public static void Clear(Transform root)
    {
        foreach (Transform child in root)
        {
            child.gameObject.SetActive(false);
            Object.Destroy(child.gameObject);
        }
    }

    public static Image NewImage(string name, Transform parent, Color color)
    {
        var img = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        img.rectTransform.SetParent(parent, false);
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    public static Image NewImage(string name, Transform parent, UIPalette.Role role)
    {
        var image = NewImage(name, parent, UIPalette.Current.Get(role));
        var binding = image.gameObject.AddComponent<PaletteColor>();
        binding.role = role; binding.Apply(); return image;
    }
    public static TextMeshProUGUI NewText(string name, Transform parent, string text, float size, UIPalette.Role role, TMP_FontAsset font = null)
    {
        var label = NewText(name, parent, text, size, UIPalette.Current.Get(role), font);
        var binding = label.gameObject.AddComponent<PaletteColor>();
        binding.role = role; binding.Apply(); return label;
    }

    // one line, never wrapped. font null: TextMeshPro's default
    public static TextMeshProUGUI NewText(string name, Transform parent, string text, float size, Color color, TMP_FontAsset font = null)
    {
        var t = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        t.rectTransform.SetParent(parent, false);
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }

    // left to right, each part at its own size, centered up and down
    public static RectTransform NewRow(string name, Transform parent, float spacing)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
        go.transform.SetParent(parent, false);
        var h = go.GetComponent<HorizontalLayoutGroup>();
        h.spacing = spacing;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = h.childForceExpandHeight = false;
        return (RectTransform)go.transform;
    }

    // a square of this size in a row
    public static void FixedSize(GameObject go, float size)
    {
        var le = go.GetComponent<LayoutElement>();
        if (le == null) le = go.AddComponent<LayoutElement>();
        le.minWidth = le.preferredWidth = size;
        le.minHeight = le.preferredHeight = size;
    }

    public static void Fill(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    // a badge's white bold number (or #), filling it
    public static TextMeshProUGUI BadgeLabel(RectTransform badge, string text, float size, TMP_FontAsset font = null)
    {
        var t = NewText("Number", badge, text, size, Color.white, font);
        Fill(t.rectTransform);
        t.rectTransform.localEulerAngles = Vector3.zero;
        t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center;
        return t;
    }

    // a board icon drawn at its prefab's own size and scaled down, so its parts keep their places. returns that size
    public static float FitIcon(Transform icon, Transform prefab, float size)
    {
        var rt = (RectTransform)icon;
        float native = Mathf.Max(1f, ((RectTransform)prefab).sizeDelta.x);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = Vector2.one * native;
        rt.localScale = Vector3.one * (size / native);
        return native;
    }

    // a click on its middle would reach it now: nothing (a pop-up, the pause screen, a guide's dim) covers it. for keys
    // that press a button (the arrow keys), so they only work when a click would
    public static bool Clickable(Graphic g)
    {
        var events = UnityEngine.EventSystems.EventSystem.current;
        if (g == null || !g.isActiveAndEnabled || events == null || g.canvas == null) return false;
        var cam = g.canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : g.canvas.worldCamera;
        var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
        events.RaycastAll(new UnityEngine.EventSystems.PointerEventData(events) { position = RectTransformUtility.WorldToScreenPoint(cam, g.rectTransform.position) }, hits);
        return hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(g.transform);
    }

    // the board's circle: an object with only its body showing
    public static ObjectView Circle(ObjectView prefab, Transform parent, Color color, float size)
    {
        var circle = Object.Instantiate(prefab, parent);
        circle.Setup(color, size);
        foreach (var g in circle.GetComponentsInChildren<Graphic>(true))
            if (g != circle.body) g.gameObject.SetActive(false);
        circle.body.raycastTarget = false;
        return circle;
    }
}
