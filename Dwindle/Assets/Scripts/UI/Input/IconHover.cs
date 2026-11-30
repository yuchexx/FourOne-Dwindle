using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// an icon button (an icon, maybe its name under it, no background): under the mouse the icon and name take the hover
// color and grow a little; faded while the button can't be used
[RequireComponent(typeof(Button))]
public class IconHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Tooltip("The icon's Image. Empty: the first Image under the button")]
    public Graphic icon;
    [Tooltip("The name under the icon. Empty: the first text under the button (none for icon-only buttons)")]
    public Graphic label;
    [Tooltip("What grows under the mouse. Empty: the button itself. Set it when the button holds more than its icon and name (the Hints button's menu)")]
    public Transform zoom;

    [Tooltip("On: a white icon and name rest in the palette's HUD text color (the theme's contrast); colored ones keep theirs")]
    public bool paletteRest = true;

    [System.NonSerialized] public bool accentRest; // rests in a light purple instead (set by the Leave and Level complete screens for their other buttons)
    static readonly Color OtherColor = new Color32(0x8E, 0x95, 0xFF, 0xFF); // #8E95FF

    [Header("Hover")]
    [Tooltip("How much bigger under the mouse (1 = no change)")]
    [Range(1f, 1.5f)] public float hoverScale = 1.1f;
    [Tooltip("Seconds to grow and shrink (0 = at once)")]
    [Min(0f)] public float growSeconds = 0.08f;
    [Tooltip("How visible the icon and name are while the button can't be used (1 = no change)")]
    [Range(0f, 1f)] public float disabledAlpha = 0.35f;

    enum Look { Normal, Hover, Disabled }
    Button button;
    Look look = Look.Normal;
    Color iconColor, labelColor; // their own colors, kept while another look shows
    Vector3 baseScale;
    bool hovered, ready, repaint;

    void Awake()
    {
        button = GetComponent<Button>();
        button.transition = Selectable.Transition.None; // the icon and name show the hover, not a background
        if (icon == null) foreach (var g in GetComponentsInChildren<Image>(true)) if (g.gameObject != gameObject) { icon = g; break; }
        if (label == null) label = GetComponentInChildren<TMP_Text>(true);
        if (zoom == null) zoom = transform;
        baseScale = zoom.localScale;
        iconWhite = Whiteish(icon); // every white icon button (game screen and menus)
        labelWhite = Whiteish(label);
        if (icon != null) iconColor = icon.color; // their own colors from the start (else the first rest look would make them see-through)
        if (label != null) labelColor = label.color;
        ready = true;
    }

    // white (or the palette's text color): the ones that rest in the HUD text color
    bool iconWhite, labelWhite;
    static bool Whiteish(Graphic g) => g != null && ((g.TryGetComponent(out PaletteColor pc) && (pc.role == UIPalette.Role.Text || pc.role == UIPalette.Role.ButtonText))
        || (g.color.r > 0.9f && g.color.g > 0.9f && g.color.b > 0.9f));

    // its resting look: its own colors, the white ones in the palette's HUD text color
    void ApplyNormal()
    {
        Restore(icon, iconColor);
        Restore(label, labelColor);
        if (!paletteRest || UIPalette.Current == null) return;
        var rest = accentRest ? OtherColor : UIPalette.Current.hudText;
        if (iconWhite && icon != null) icon.color = new Color(rest.r, rest.g, rest.b, icon.color.a);
        if (labelWhite && label != null) label.color = new Color(rest.r, rest.g, rest.b, label.color.a);
    }

    public void OnPointerEnter(PointerEventData e) => hovered = true;
    public void OnPointerExit(PointerEventData e) => hovered = false;

    void OnEnable() { UIPalette.Changed += Repaint; repaint = true; } // the resting color once it shows
    void Repaint() => repaint = true; // the palette changed: redo the look in Update, after PaletteColor has run

    void OnDisable()
    {
        UIPalette.Changed -= Repaint;
        hovered = false;
        if (!ready) return;
        SetLook(Look.Normal);
        zoom.localScale = baseScale;
    }

    void Update()
    {
        bool usable = button.IsInteractable();
        if (repaint) { repaint = false; if (look == Look.Normal) ApplyNormal(); else SetLook(Look.Normal); } // back to its own (new) colors, then the look again
        SetLook(!usable ? Look.Disabled : hovered ? Look.Hover : Look.Normal);
        var target = usable && hovered ? baseScale * hoverScale : baseScale;
        if (zoom.localScale == target) return;
        float step = growSeconds <= 0f ? float.MaxValue : (hoverScale - 1f) * baseScale.x * Time.unscaledDeltaTime / growSeconds;
        zoom.localScale = Vector3.MoveTowards(zoom.localScale, target, Mathf.Max(step, 0.0001f));
    }

    void SetLook(Look next)
    {
        if (next == look) return;
        if (look == Look.Normal) // leaving its own colors: keep them (a palette change may have set new ones)
        {
            if (icon != null) iconColor = icon.color;
            if (label != null) labelColor = label.color;
        }
        look = next;
        if (look == Look.Normal) { ApplyNormal(); return; }
        var hover = UIPalette.Current != null ? UIPalette.Current.hover : (Color)new Color32(0x7C, 0x83, 0xF7, 0xFF); // the palette's Hover
        if (icon != null) icon.color = Pick(iconColor, hover);
        if (label != null) label.color = Pick(labelColor, hover);
    }

    // its own color: the palette's current one if a PaletteColor sets it, else the one kept
    static void Restore(Graphic g, Color own)
    {
        if (g == null) return;
        if (g.TryGetComponent(out PaletteColor pc)) pc.Apply();
        else g.color = own;
    }

    Color Pick(Color own, Color hover) => look switch
    {
        Look.Hover => new Color(hover.r, hover.g, hover.b, own.a),
        Look.Disabled => new Color(own.r, own.g, own.b, own.a * disabledAlpha),
        _ => own,
    };
}
