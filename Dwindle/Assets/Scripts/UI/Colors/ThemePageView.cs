using TMPro;
using UnityEngine;
using UnityEngine.UI;

// the Settings Visual tab: the theme color buttons, Dark / Light, High contrast and Mosaic hover, set up in the scene like the other
// tabs' rows; this hooks them to Session and marks the chosen ones
public sealed class ThemePageView : MonoBehaviour
{
    public ThemeColorSettings colors;
    public SettingsView settings;
    [Tooltip("Interface row: the buttons for dark and light surfaces")]
    public Button darkButton, lightButton;
    [Tooltip("High contrast row's switch")]
    public Toggle contrastToggle;
    [Tooltip("Mosaic hover row's switch: menu wall squares break off under the mouse")]
    public Toggle wallHoverToggle;

    static readonly string[] Swatches = { "PurpleTheme", "BlueTheme", "TealTheme", "RoseTheme" };
    TMP_Text heading;
    bool dirty;

    void Awake()
    {
        if (colors.selectedColorText != null) colors.selectedColorText.gameObject.SetActive(false); // the outline shows the choice
        var h = colors.transform.Find("ThemeColorHeading");
        if (h != null) heading = h.GetComponent<TMP_Text>();
        if (darkButton != null) darkButton.onClick.AddListener(() => Session.lightMode = false);
        if (lightButton != null) lightButton.onClick.AddListener(() => Session.lightMode = true);
        if (contrastToggle != null) contrastToggle.onValueChanged.AddListener(on => Session.highContrast = on);
        if (wallHoverToggle != null) wallHoverToggle.onValueChanged.AddListener(on => Session.wallHover = on);
    }

    void OnEnable() { UIPalette.Changed += RefreshLater; dirty = true; }
    void OnDisable() => UIPalette.Changed -= RefreshLater;
    void RefreshLater() => dirty = true;

    void LateUpdate()
    {
        if (!dirty) return;
        dirty = false;
        var p = UIPalette.Current;
        if (heading != null) heading.color = p.text;
        Mark(darkButton, !Session.lightMode);
        Mark(lightButton, Session.lightMode);
        if (contrastToggle != null) contrastToggle.SetIsOnWithoutNotify(Session.highContrast);
        if (wallHoverToggle != null) wallHoverToggle.SetIsOnWithoutNotify(Session.wallHover);
        for (int i = 0; i < Swatches.Length; i++)
        {
            var t = colors.transform.Find(Swatches[i]);
            var button = t != null ? t.GetComponent<Button>() : null;
            if (button == null) continue;
            if (button.GetComponent<ButtonHover>() == null) button.gameObject.AddComponent<ButtonHover>(); // lightens under the mouse, as the other buttons
            bool selected = (int)Session.themeColor == i;
            var border = button.GetComponent<Outline>();
            if (border == null) border = button.gameObject.AddComponent<Outline>();
            border.effectDistance = Vector2.one * (selected ? 3f : 1f);
            border.effectColor = selected ? p.text : Color.clear;
            foreach (var label in button.GetComponentsInChildren<TMP_Text>(true))
            {
                label.color = UIPalette.BestText(button.targetGraphic.color);
                label.fontStyle = selected ? FontStyles.Bold : FontStyles.Normal; // the outline marks it too
            }
        }
    }

    // selected: the accent with its text color, else the button color (as SettingsView marks Click / Drag / Both)
    static void Mark(Button button, bool selected)
    {
        if (button == null || button.targetGraphic == null) return;
        button.targetGraphic.color = selected ? UIPalette.Current.accent : UIPalette.Current.button;
        foreach (var label in button.GetComponentsInChildren<TMP_Text>(true)) label.color = selected ? UIPalette.Current.accentText : UIPalette.Current.text;
    }
}
