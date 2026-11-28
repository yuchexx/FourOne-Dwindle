using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// a supply slot: a button with a tile icon. click to pick it, or drag it onto a square
public class TileCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public Image background;
    public Button button;
    public RectTransform iconRoot;
    public TMP_Text label;
    [Range(0f, 1f)] public float hoverLighten = 0.22f; // how much lighter the background gets under the mouse, when it can be clicked

    TileView icon;
    TileType type;
    Color tileColor;
    Image iconBack;      // the light square behind the tile (the Icon object's image)
    Color iconBackColor;
    Color baseBackColor; // the prefab's own light color (no theme)
    Color backgroundColor; // the color without the hover
    bool hovered;

    void Awake()
    {
        // the hover is drawn here (only when the card can be clicked); the prefab's Button has no tints of its own
        backgroundColor = background.color;
    }

    public void SetTile(TileView tilePrefab, TileType type, Color color)
    {
        if (icon == null) icon = Instantiate(tilePrefab, iconRoot);
        this.type = type;
        tileColor = color;
        icon.Show(type, color);
        // the light square behind it: a soft shade of the theme, as the board's squares
        if (iconBack == null) { iconBack = iconRoot.GetComponent<Image>(); if (iconBack != null) baseBackColor = iconBack.color; }
        iconBackColor = UIPalette.Layered(baseBackColor, UIPalette.Current.squares);
        if (iconBack != null) iconBack.color = iconBackColor;
    }

    // the background color the card has when the mouse isn't over it
    public void SetBackground(Color color)
    {
        backgroundColor = color;
        ApplyBackground();
    }

    [Tooltip("Under the mouse, in play: the theme's contrast color at this opacity (a ghost of the selected look)")]
    [Range(0f, 1f)] public float hoverGhost = 0.35f;
    [Tooltip("Under the mouse while selected, in play: the contrast color at this opacity (the selected one: HudView Selected Ghost)")]
    [Range(0f, 1f)] public float selectedHoverGhost = 0.65f;

    // under the mouse (in play): a see-through contrast color, fainter on an unselected card than a selected one
    void ApplyBackground()
    {
        if (!(hovered && button.interactable)) { background.color = backgroundColor; return; }
        if (!Application.isPlaying) { background.color = Color.Lerp(backgroundColor, Color.white, hoverLighten); return; }
        var c = UIPalette.Current.contrastColor;
        bool selected = backgroundColor.a > 0.01f;
        if (UIPalette.LightVersion) { background.color = Color.Lerp(c, Color.white, selected ? 0.3f : 0.5f); return; } // light color version: solid, lighter yellows (see-through looks muddy on the blue dock)
        c.a = selected ? selectedHoverGhost : hoverGhost;
        background.color = c;
    }

    public void OnPointerEnter(PointerEventData eventData) { hovered = true; ApplyBackground(); }
    public void OnPointerExit(PointerEventData eventData) { hovered = false; ApplyBackground(); }

    // set by HudView: a drag from this card (GameManager decides whether it may start)
    public System.Action<TileType, PointerEventData> onDragStart;
    public System.Action<PointerEventData> onDrag, onDragEnd;

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left) onDragStart?.Invoke(type, eventData);
    }

    public void OnDrag(PointerEventData eventData) => onDrag?.Invoke(eventData);
    public void OnEndDrag(PointerEventData eventData) => onDragEnd?.Invoke(eventData);

    // a tile type you have none of can't be clicked
    public void SetAvailable(bool available)
    {
        button.interactable = available;
        ApplyBackground(); // the hover goes away when the last one is used
    }

    // an empty tile, dimmed: its square and its path in these colors (still readable, but quiet)
    public void ShowDimmed(bool dimmed, Color backColor, Color pathColor)
    {
        if (iconBack == null)
        {
            iconBack = iconRoot.GetComponent<Image>();
            if (iconBack != null) iconBackColor = baseBackColor = iconBack.color;
        }
        if (iconBack != null) iconBack.color = dimmed ? backColor : iconBackColor;
        if (icon != null) icon.Show(type, dimmed ? pathColor : tileColor);
    }
}
