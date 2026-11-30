using UnityEngine;
using UnityEngine.UI;

// gives this Image or text its color from the UI palette (UIPalette), by role. change the palette and it follows,
// in the editor too. on a button's background, the Button's tint (Normal, Highlighted...) still shades it
[ExecuteAlways]
[RequireComponent(typeof(Graphic))]
public class PaletteColor : MonoBehaviour
{
    public UIPalette.Role role = UIPalette.Role.Panel;
    [Tooltip("1 = the palette's own alpha")]
    [Range(0f, 1f)] public float alpha = 1f;
    Outline addedBorder; // the High contrast border this added, if any

    void OnEnable()
    {
        UIPalette.Changed += Apply;
        Apply();
    }

    void OnDisable() => UIPalette.Changed -= Apply;

    void OnValidate() => Apply(canAdd: false); // (Unity doesn't allow adding components here: OnEnable and the palette's Changed add the border)

    public void Apply() => Apply(true);
    void Apply(bool canAdd)
    {
        var graphic = GetComponent<Graphic>();
        if (graphic == null) return;
        var c = UIPalette.Current.Get(role);
        if (role == UIPalette.Role.Accent && graphic is TMPro.TMP_Text)
            c = UIPalette.Current.ReadableAccent;
        if (graphic is Image && (role == UIPalette.Role.Button || role == UIPalette.Role.Panel || role == UIPalette.Role.HomeButton || role == UIPalette.Role.SideButton || role == UIPalette.Role.RulesWindow))
        {
            var border = GetComponent<Outline>();
            if (UIPalette.HighContrast && border == null && canAdd) border = addedBorder = gameObject.AddComponent<Outline>();
            if (border != null) { border.enabled = UIPalette.HighContrast; border.effectColor = UIPalette.Current.outline; border.effectDistance = Vector2.one * 2f; }
        }
        else if (addedBorder != null) addedBorder.enabled = false; // a border it added for a role it no longer has (e.g. made as Panel, then set to Text)
        c.a *= alpha;
        graphic.color = c;
    }
}
