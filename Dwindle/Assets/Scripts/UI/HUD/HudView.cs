using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;

// the supply dock, the level title, the score and its history, Used / Left, and the stuck notice
public class HudView : MonoBehaviour
{
    [Header("Prefabs")]
    public TileView tilePrefab;
    public TileCard slotPrefab; // one slot per tile type in the supply dock

    [Header("Supply dock")]
    public RectTransform slotsRoot;
    public float groupGap = 24f; // extra space between the +, bridge, L, I and T groups
    public float minSlotWidth = 70f; // slots shrink down to this when a level hands out many tile types
    [Tooltip("The panel the slots sit in")]
    public RectTransform supplyDock;
    [Tooltip("On: the code sizes the dock to fit the slots, up to Dock Max Width. Off: the dock keeps the size you set, and the slots fit inside it")]
    public bool fitDockToTiles = true;
    public float dockMaxWidth = 1060f;
    [Tooltip("Space between the dock's edges and the slots: X left and right, Y top and bottom")]
    public Vector2 dockPadding = new Vector2(10f, 10f);
    [Tooltip("The count badge: a graphic with a TMP text inside; copied onto every slot")]
    public GameObject countBadgeTemplate;
    [Tooltip("Where the badge sits on the tile: (0, 0) bottom-left, (1, 0) bottom-right, (1, 1) top-right. In Play mode, changes show right away")]
    public Vector2 badgeCorner = new Vector2(1f, 0f);
    [Tooltip("The badge's center, moved this far from that corner (x right, y up)")]
    public Vector2 badgeOffset = new Vector2(-6f, 6f);
    [FormerlySerializedAs("badgedSlotHeight")] public float slotHeight = 84f;
    [Tooltip("How far the selected or hovered square reaches past the tile (enough to take in the badge)")]
    public float highlightPadding = 8f;
    [Tooltip("The tile picture's size (smaller than the prefab's, so the squares fit narrow slots)")]
    [FormerlySerializedAs("badgedIconSize")] public float iconSize = 56f;
    [Tooltip("A tile you have none of, dimmed: its square and its path")]
    public Color emptyTileBackColor = new Color32(0x6A, 0x6C, 0x72, 0xFF);
    public Color emptyTilePathColor = new Color32(0x3F, 0x42, 0x4C, 0xFF);
    [Tooltip("The badge with some left, and at 0")]
    public Color badgeColor = Color.white;
    public Color badgeTextColor = new Color32(0x1C, 0x1D, 0x22, 0xFF);
    public Color emptyBadgeColor = new Color32(0x3A, 0x3C, 0x44, 0xFF);
    public Color emptyBadgeTextColor = new Color32(0x8C, 0x8F, 0x99, 0xFF);
    [Tooltip("A thin line between the tile groups")]
    public Color groupLineColor = new Color32(0x4A, 0x4D, 0x58, 0xFF);
    Color GroupLine { get { if (!Application.isPlaying) return groupLineColor; var c = UIPalette.Current.mutedText; c.a = 0.4f; return c; } } // shown: as the Settings divider (muted text, 40%)
    [Tooltip("The line's length, as a share of the slot height. In Play mode, changes show right away")]
    [Range(0f, 1f)] public float groupLineLength = 0.6f;
    public float groupLineWidth = 2f;

    [Header("Texts")]
    public TMP_Text levelTitleText;
    public TMP_Text scoreText;        // "Score 420", then "/ 550" under it; hovering it shows the history
    [Tooltip("The target line's size, as a share of the score's")]
    [Range(0.2f, 1f)] public float targetSize = 0.6f;
    [Tooltip("On: the target takes the palette's accent. Off: Target Color")]
    public bool targetAccent = true;
    public Color targetColor = new Color32(0x7C, 0x83, 0xF7, 0xFF);
    public TMP_Text supplyLeftText;   // "6 Left"
    public TMP_Text supplyUsedText;   // "Used 3"
    [Tooltip("Optional: the stage 1 hint's box in the supply dock; Used and Left move out of its way")]
    public RectTransform hintBox;
    [Tooltip("Gap kept between the hint box and Used / Left")]
    public float hintGap = 12f;

    [Header("Score history (in Play mode, changes show right away)")]
    [Tooltip("The panel the rows go in (a Vertical Layout Group); its children are replaced by the rows")]
    public RectTransform scoreHistory;
    public ObjectView objectPrefab;          // the same prefabs as BoardManager's
    public DestinationView destinationPrefab;
    [Tooltip("The arrow between an object and its ring: its text size, its box's width, and a nudge up (+) or down (-)")]
    public float historyArrowSize = 18f;
    public float historyArrowWidth = 18f;
    public float historyArrowOffset = 0f;
    public float historyIconSize = 22f;
    public float historyTextSize = 18f;
    [Tooltip("Space between the icons and texts in a row")]
    public float historySpacing = 4f;
    [Tooltip("The least space between a row's icons and its sum and points")]
    public float historyGap = 16f;
    [Tooltip("The points column's width, so every row's points line up on the right")]
    public float pointsWidth = 56f;
    [Tooltip("More rows than this: the oldest fold into one \"N earlier\" row")]
    [Min(2)] public int historyMaxRows = 8;
    public Color historyTextColor = Color.white;
    public Color historyMutedColor = new Color32(0xB3, 0xB3, 0xB3, 0xFF); // the arrow and the sums
    Color HistoryMuted => Application.isPlaying ? UIPalette.Current.mutedText : historyMutedColor; // shown: the palette's muted text (the theme in it)
    [Tooltip("The door: its bar's length, as a share of History Icon Size (its badge and thickness follow the board's door)")]
    [Range(0.3f, 1.5f)] public float historyDoorSize = 0.9f;
    public Color doorIconColor = new Color(0.62f, 0.64f, 0.68f);
    public Color pointsColor = new Color32(0x61, 0xC9, 0x8B, 0xFF);
    public Color comboPointsColor = new Color32(0x7C, 0x83, 0xF7, 0xFF);

    [Header("Undo / Redo")]
    public Button undoButton;
    public Button redoButton;

    [Header("Stuck notice (nobody left can be delivered)")]
    public StuckBanner stuckNotice;

    [Header("Colors")]
    public Color tileColor = new Color(0.28f, 0.31f, 0.38f);
    public Color selectedSlotColor = new Color(0.95f, 0.78f, 0.25f);
    public Color flashColor = new Color(1f, 0.45f, 0.45f);
    public Color earnedFlashColor = new Color(0.549f, 0.859f, 0.706f); // #8CDBB4 soft green: the + slot when delivering together earns one
    public float flashHoldSeconds = 0.2f;
    public float earnedFlashHoldSeconds = 1f; // the earned + lingers longer than a lost tile
    public static Color LightEarnedFlash => UIPalette.Spread(new Color32(0x5F, 0xD9, 0x8F, 0xFF)); // light color version: fresh green #5FD98F
    public static Color LightLostFlash => UIPalette.Spread(new Color32(0xD6, 0x28, 0x39, 0xFF));   // light color version: deep red #D62839
    public float flashFadeSeconds = 0.2f;

    readonly Dictionary<TileType, TileCard> slots = new Dictionary<TileType, TileCard>();
    readonly HashSet<TileType> flashingSlots = new HashSet<TileType>();
    TileType? lastSelected;
    Dictionary<TileType, int> lastInventory;

    Vector2 usedHome, leftHome; // where Used and Left sit when there's room

    void Awake()
    {
        SetRedoAvailable(false);
        ShowScoreLog();
        if (supplyUsedText != null) usedHome = supplyUsedText.rectTransform.anchoredPosition;
        if (supplyLeftText != null) leftHome = supplyLeftText.rectTransform.anchoredPosition;
    }

    // Used and Left slide outward when the stage 1 hint box is wider than the space between them
    void LateUpdate()
    {
        if (supplyUsedText == null || supplyLeftText == null) return;
        var used = supplyUsedText.rectTransform;
        var left = supplyLeftText.rectTransform;
        float pushUsed = 0f, pushLeft = 0f;
        if (hintBox != null && hintBox.gameObject.activeInHierarchy)
        {
            float dockHalf = ((RectTransform)used.parent).rect.width / 2f;
            float clear = hintBox.rect.width / 2f + hintGap; // keep this far from the dock's centre
            // Used's text starts at its box's left edge; Left's text ends at its box's right edge
            float usedEnd = -dockHalf + usedHome.x - used.rect.width / 2f + supplyUsedText.preferredWidth;
            float leftStart = dockHalf + leftHome.x + left.rect.width / 2f - supplyLeftText.preferredWidth;
            pushUsed = Mathf.Max(0f, usedEnd + clear);
            pushLeft = Mathf.Max(0f, clear - leftStart);
        }
        used.anchoredPosition = usedHome - new Vector2(pushUsed, 0f);
        left.anchoredPosition = leftHome + new Vector2(pushLeft, 0f);
    }

    // every tile type gets a slot with its count badge
    public void BuildSlots(IEnumerable<TileType> types, Action<TileType> onSelect,
                           Action<TileType, PointerEventData> onDragStart = null,
                           Action<PointerEventData> onDrag = null, Action<PointerEventData> onDragEnd = null)
    {
        ListenToSupplyBar();
        UIBuilder.Clear(slotsRoot);
        slots.Clear();
        badges.Clear();
        groupLines.Clear();
        hadTiles.Clear();
        hadTiles.UnionWith(startTypes); // a level's free start tiles count as had: their slot shows its 0 (1 once taken back)
        var list = types.ToList();
        // as wide as with every tile type shown, so leaving some out (Compact supply) only shortens the dock
        float slotWidth = SlotWidth(Tiles.SupplyOrder.ToList());
        TileCategory? previous = null;
        foreach (var t in list)
        {
            var category = Tiles.Category(t);
            if (previous != null && category != previous)
            {
                // a gap with a thin line in it
                var gap = new GameObject("Gap", typeof(RectTransform));
                var rt = (RectTransform)gap.transform;
                rt.SetParent(slotsRoot, false);
                rt.sizeDelta = new Vector2(groupGap, slotHeight);
                var lr = UIBuilder.NewImage("Line", rt, GroupLine).rectTransform;
                PlaceGroupLine(lr);
                groupLines.Add(lr);
            }
            previous = category;

            var slot = Instantiate(slotPrefab, slotsRoot);
            ((RectTransform)slot.transform).sizeDelta = new Vector2(slotWidth, slotHeight);
            AddBadge(slot, t);
            slot.SetTile(tilePrefab, t, UIPalette.ThemedTile(tileColor)); // the theme in it, like the board's tiles
            var type = t; // copy for the click handler below
            slot.button.onClick.AddListener(() => onSelect(type));
            slot.onDragStart = onDragStart;
            slot.onDrag = onDrag;
            slot.onDragEnd = onDragEnd;
            // a press on any card, x0 ones too, counts as a press on the supply bar (it finishes an undo rewind); the
            // card's own click still only works when it has tiles
            slot.gameObject.AddComponent<ClickRelay>().onDown = () => onSupplyBarPressed?.Invoke();
            slots[t] = slot;
        }

        // the slots fill the dock minus the padding, and the dock fits the slots
        if (supplyDock != null && slotsRoot.parent == supplyDock)
        {
            slotsRoot.anchorMin = Vector2.zero; slotsRoot.anchorMax = Vector2.one;
            slotsRoot.offsetMin = dockPadding; slotsRoot.offsetMax = -dockPadding;
        }
        if (supplyDock != null && fitDockToTiles)
            supplyDock.sizeDelta = new Vector2(RowWidth(list, slotWidth) + 2 * dockPadding.x, slotHeight + 2 * dockPadding.y);
    }

    readonly Dictionary<TileType, (GameObject badge, Graphic circle, TMP_Text text)> badges = new Dictionary<TileType, (GameObject, Graphic, TMP_Text)>();
    readonly HashSet<TileType> hadTiles = new HashSet<TileType>(); // types given or earned this level
    readonly HashSet<TileType> startTypes = new HashSet<TileType>(); // the types of the level's free start tiles (Level 1)
    public void SetStartTiles(IEnumerable<TileType> types) { startTypes.Clear(); startTypes.UnionWith(types); }

    // the count badge on the icon's lower-right corner; the label goes and the icon moves to the middle.
    // selected, hover and flashes show on a square around the tile and its badge, instead of the whole slot
    void AddBadge(TileCard slot, TileType t)
    {
        slot.label.gameObject.SetActive(false);
        slot.iconRoot.anchoredPosition = new Vector2(slot.iconRoot.anchoredPosition.x, -slotHeight / 2f);
        slot.iconRoot.sizeDelta = Vector2.one * iconSize;
        slot.background.color = Color.clear; // the slot still takes the clicks
        var squareImage = UIBuilder.NewImage("Highlight", slot.transform, Color.white);
        var sr = squareImage.rectTransform;
        sr.SetAsFirstSibling(); // behind the tile
        sr.anchorMin = sr.anchorMax = slot.iconRoot.anchorMin;
        sr.anchoredPosition = slot.iconRoot.anchoredPosition;
        sr.sizeDelta = slot.iconRoot.sizeDelta + Vector2.one * 2 * highlightPadding;
        slot.background = squareImage;
        if (countBadgeTemplate == null) return;
        var badge = Instantiate(countBadgeTemplate, slot.iconRoot);
        badge.SetActive(true);
        PlaceBadge((RectTransform)badge.transform); // size and font as the CountBadge template has them
        badges[t] = (badge, badge.GetComponent<Graphic>(), badge.GetComponentInChildren<TMP_Text>(true));
    }

    readonly List<RectTransform> groupLines = new List<RectTransform>();

    // centered in its gap
    void PlaceGroupLine(RectTransform lr)
    {
        lr.anchorMin = new Vector2(0.5f, 0.5f - groupLineLength / 2f); lr.anchorMax = new Vector2(0.5f, 0.5f + groupLineLength / 2f);
        lr.sizeDelta = new Vector2(groupLineWidth, 0);
        lr.anchoredPosition = Vector2.zero;
    }

    void PlaceBadge(RectTransform rt)
    {
        rt.anchorMin = rt.anchorMax = badgeCorner;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = badgeOffset;
    }

    void OnValidate()
    {
        if (!Application.isPlaying) return;
        foreach (var b in badges.Values) if (b.badge != null) PlaceBadge((RectTransform)b.badge.transform);
        foreach (var lr in groupLines) if (lr != null) PlaceGroupLine(lr);
        historyChanged = true;
    }

    void OnEnable() => UIPalette.Changed += RefreshPalette;
    void OnDisable() => UIPalette.Changed -= RefreshPalette;
    void RefreshPalette() => historyChanged = true;

    // a badge's number: black or white for its circle; a used-up 0 is faded like its badge
    Color BadgeText(Color fill, bool empty) => LightVersion ? (empty ? UsedFade(UIPalette.Current.LightBadge) : UIPalette.WhiteOn(UIPalette.Current.LightBadge)) // light color version: white on the colored badge; a used-up one colored on white, faded
        : UIPalette.LightMode ? UIPalette.BestText(fill)
        : empty ? UIPalette.Layered(emptyBadgeTextColor, UIPalette.Current.emptyBadgeText) // used up: the faded white number on its faded dark badge
        : UIPalette.BestText(fill); // available: black or white on the white badge
    Color AvailableBadge => LightVersion ? UIPalette.Current.LightBadge : badgeColor; // white (light color version: the theme color)
    Color EmptyBadge => LightVersion ? UsedFade(Color.white) : UIPalette.Layered(emptyBadgeColor, UIPalette.Current.emptyBadge); // the dark theme badge, faded
    static bool LightVersion => UIPalette.LightVersion;
    [Tooltip("Light color version: how much of a used-up tile's color stays (the rest is the dock color); its 0 badge too")] [Range(0f, 1f)] public float lightUsedFade = 0.4f;
    // light color version: a color faded toward the dock (solid, so overlapping road pieces don't show through each other)
    Color UsedFade(Color c) => Color.Lerp(UIPalette.Current.panel, c, lightUsedFade);

    bool historyChanged;
    void Update()
    {
        if (!historyChanged) return;
        historyChanged = false;
        ShowScoreLog();
        if (lastLevel != null) RefreshInfo(lastLevel, lastLeft, lastUsed, lastScore);
        foreach (var kv in slots) if (kv.Value != null) kv.Value.SetTile(tilePrefab, kv.Key, UIPalette.ThemedTile(tileColor)); // a theme change: the dock's tiles too
        foreach (var lr in groupLines) if (lr != null && lr.TryGetComponent(out Image li)) li.color = GroupLine; // and the group dividers
        if (lastInventory != null && slots.Keys.All(lastInventory.ContainsKey)) RefreshInventory(lastInventory, lastSelected);
        foreach (var badge in badges.Values)
            if (badge.circle != null && badge.text != null) badge.text.color = BadgeText(badge.circle.color, badge.text.text == "0");
    }

    // the prefab's width, or less if that many slots plus the gaps would overflow the dock
    float SlotWidth(List<TileType> types)
    {
        float width = ((RectTransform)slotPrefab.transform).sizeDelta.x;
        float room = supplyDock == null ? slotsRoot.rect.width
            : (fitDockToTiles ? dockMaxWidth : supplyDock.rect.width) - 2 * dockPadding.x;
        float available = room - RowWidth(types, 0f);
        if (types.Count == 0 || available <= 0) return width;
        return Mathf.Clamp(available / types.Count, minSlotWidth, width);
    }

    // the row's width with slots this wide: the slots, the gaps between groups, the spacing and the layout's padding
    float RowWidth(List<TileType> types, float slotWidth)
    {
        var layout = slotsRoot.GetComponent<HorizontalLayoutGroup>();
        float spacing = layout != null ? layout.spacing : 0f;
        float padding = layout != null ? layout.padding.horizontal : 0f;
        int gaps = Mathf.Max(0, types.Select(Tiles.Category).Distinct().Count() - 1);
        int items = types.Count + gaps;
        return types.Count * slotWidth + gaps * groupGap + spacing * Mathf.Max(0, items - 1) + padding;
    }

    // during undo's rewind: the counts as they were before the undo (the returning tile hasn't landed yet). cards work
    // as always for what they show: an x0 card can't be hovered or clicked. a press anywhere on the supply bar, x0
    // cards included, finishes the rewind (see onSupplyBarPressed), and the counts catch up
    public void ShowSupplyDuringRewind(Dictionary<TileType, int> shown, TileType? selected = null) =>
        RefreshInventory(shown, selected is TileType s && shown.TryGetValue(s, out var n) && n > 0 ? selected : null); // the selection stays (if that tile shows any)

    // a press anywhere on the supply bar, cards or the space between them (GameManager finishes a rewind)
    public Action onSupplyBarPressed;

    void ListenToSupplyBar()
    {
        var bar = slotsRoot.GetComponentInParent<Image>();
        if (bar == null || bar.GetComponent<ClickRelay>() != null) return;
        bar.raycastTarget = true;
        bar.gameObject.AddComponent<ClickRelay>().onDown = () => onSupplyBarPressed?.Invoke();
    }

    // a raycast hit on the supply dock (bar or cards)
    public bool OnDock(GameObject go) =>
        go != null && go.transform.IsChildOf(supplyDock != null ? supplyDock : slotsRoot.parent);

    // for the tutorial (Target.Slot frames it): a tile type's whole card in the supply bar, its count included; null when
    // the bar has none for it
    public RectTransform SlotRect(TileType t) =>
        slots.TryGetValue(t, out var slot) && slot != null ? (RectTransform)slot.transform : null;

    // where a tile type's picture sits in the supply bar (undo's rewind sends tiles there and back)
    public RectTransform SlotIconRect(TileType t) =>
        slots.TryGetValue(t, out var slot) && slot != null ? (slot.iconRoot != null ? slot.iconRoot : (RectTransform)slot.transform) : null;

    // while objects move or wait for a direction, tiles can't be picked. the slots' CanvasGroup lets the mouse pass
    // straight through every card then: no hover, no press, no click (and a card under the mouse un-highlights).
    // the CanvasGroup is on Slots in the scene
    public void SetSupplyPaused(bool paused)
    {
        if (!slotsRoot.TryGetComponent(out CanvasGroup group)) return;
        group.blocksRaycasts = !paused;
        group.interactable = !paused;
    }

    public void RefreshInventory(Dictionary<TileType, int> inventory, TileType? selected)
    {
        lastInventory = inventory;
        lastSelected = selected;
        foreach (var t in slots.Keys)
        {
            if (inventory[t] > 0) hadTiles.Add(t);
            if (badges.TryGetValue(t, out var b) && b.badge != null) // 0 once used up; no badge for a type never had this level
            {
                b.badge.SetActive(hadTiles.Contains(t));
                if (b.text != null)
                {
                    b.text.text = inventory[t].ToString();
                    var fill = inventory[t] > 0 ? AvailableBadge : EmptyBadge;
                    b.text.color = BadgeText(fill, inventory[t] <= 0);
                }
                if (b.circle != null) b.circle.color = inventory[t] > 0 ? AvailableBadge : EmptyBadge; // a 0 is quieter
            }
            slots[t].SetAvailable(inventory[t] > 0);
            // used up: greyed with the theme in it (light color version: its own colors faded toward the dock)
            slots[t].ShowDimmed(inventory[t] <= 0,
                LightVersion ? UsedFade(UIPalette.Layered(Color.white, UIPalette.Current.squares)) : UIPalette.LightMode ? UIPalette.Current.button : UIPalette.UsedTileBack(emptyTileBackColor),
                LightVersion ? UsedFade(UIPalette.ThemedTile(tileColor)) : UIPalette.LightMode ? UIPalette.Current.mutedText : UIPalette.UsedTilePath(emptyTilePathColor));
            if (flashingSlots.Contains(t)) continue;
            slots[t].SetBackground(SlotColor(t));
        }
    }

    // yellow when selected; otherwise a clear white, so the hover lightens it
    Color SlotColor(TileType t) => lastSelected == t ? (Application.isPlaying ? SelectedGhost : selectedSlotColor) : new Color(1f, 1f, 1f, 0f); // the selected tile: a see-through contrast color (hover: TileCard)
    [Tooltip("The selected tile's background: the theme's contrast color at this opacity")] [Range(0f, 1f)] public float selectedGhost = 0.8f;
    Color SelectedGhost { get { var c = UIPalette.Current.contrastColor; c.a = UIPalette.LightVersion ? 1f : selectedGhost; return c; } } // (light color version: solid, so the dock's blue doesn't show through)

    // red by default (a tile lost), or another color, e.g. green for the + earned by delivering together
    public void FlashSlot(TileType t, Color? color = null)
    {
        var raw = color ?? flashColor;
        bool earned = raw == earnedFlashColor;
        float hold = earned ? earnedFlashHoldSeconds : flashHoldSeconds;
        if (slots.ContainsKey(t)) StartCoroutine(FlashSlotRoutine(t, raw, earned, hold));
    }

    // the flash in the current mode (light color version: strong, saturated flashes), read each frame so a mode change shows at once
    Color FlashShown(Color raw, bool earned) => !UIPalette.LightVersion ? raw : earned ? LightEarnedFlash : raw == flashColor ? LightLostFlash : raw;

    IEnumerator FlashSlotRoutine(TileType t, Color raw, bool earned, float hold)
    {
        var img = slots[t].background;
        flashingSlots.Add(t);
        img.color = FlashShown(raw, earned);
        for (float f = 0; f < hold + flashFadeSeconds; f += Time.deltaTime)
        {
            img.color = Color.Lerp(FlashShown(raw, earned), SlotColor(t), Mathf.Clamp01((f - hold) / flashFadeSeconds));
            yield return null;
        }
        flashingSlots.Remove(t);
        slots[t].SetBackground(SlotColor(t));
    }

    public void ResetSlotFlashes()
    {
        StopAllCoroutines();
        flashingSlots.Clear();
    }

    LevelData lastLevel;
    int lastLeft, lastUsed, lastScore;

    public void RefreshInfo(LevelData level, int tilesLeft, int tilesUsed, int score)
    {
        (lastLevel, lastLeft, lastUsed, lastScore) = (level, tilesLeft, tilesUsed, score);
        if (levelTitleText != null) levelTitleText.text = level.title;
        if (scoreText != null)
            scoreText.text = level.targetScore <= 0 ? $"Score {score}" // no target (Level 1): no "/ 0"
                : $"Score {score}\n<size={targetSize * 100f:0}%><color=#{ColorUtility.ToHtmlStringRGB(targetAccent ? UIPalette.Current.accent : targetColor)}>/ {level.targetScore}</color></size>";
        if (supplyLeftText != null)
            supplyLeftText.text = $"{tilesLeft} Left";
        if (supplyUsedText != null) supplyUsedText.text = $"Used {tilesUsed}";
        // Used and Left in the HUD text color (the theme's contrast), whatever the scene sets
        foreach (var t in new[] { supplyLeftText, supplyUsedText })
            if (t != null) { foreach (var pc in t.GetComponents<PaletteColor>()) pc.enabled = false; t.color = UIPalette.Current.hudText; }
    }

    // the stuck notice (nobody left can be delivered)
    public bool StuckNoticeShowing => stuckNotice != null && stuckNotice.Showing;

    public void ShowStuckNotice(Action onUndo, Action onRestart, Action onEnd)
    {
        if (stuckNotice == null) return;
        stuckNotice.Show(onUndo, onRestart, onEnd); // the Hierarchy keeps the score history after it, so it stays on top
    }

    public void HideStuckNotice()
    {
        if (stuckNotice != null) stuckNotice.Hide();
    }

    public void SetUndoAvailable(bool available)
    {
        if (undoButton != null) undoButton.interactable = available;
    }

    public void SetRedoAvailable(bool available)
    {
        if (redoButton != null) redoButton.interactable = available;
    }

    // ---- the score history (hover the score): one row per thing that scored, newest first

    readonly List<ScoreEntry> scoreLog = new List<ScoreEntry>();

    // an object delivered: its icon, a door if it used one, → its filled ring. sum: e.g. "100 + 50 =", or null
    public void LogDelivered(Color color, bool door, int points, string sum) =>
        Add(new ScoreEntry { objects = new[] { color }, door = door, ring = true, points = points, sum = sum });

    // delivered together: one icon per object, then e.g. "50×2 = +100"
    public void LogTogether(Color[] colors, int points, string sum) =>
        Add(new ScoreEntry { objects = colors, points = points, sum = sum, combo = true });

    // a text row, e.g. "3 unused"
    public void LogText(string label, int points, string sum) =>
        Add(new ScoreEntry { label = label, points = points, sum = sum });

    void Add(ScoreEntry e)
    {
        scoreLog.Insert(0, e);
        ShowScoreLog();
    }

    // a copy, for an undo snapshot (and for the tutorial's level-end steps, which frame its rows)
    public List<ScoreEntry> GetScoreLog() => new List<ScoreEntry>(scoreLog);

    // for the tutorial (its level-end steps): the score's history held open, as if pinned, or let go (closed). the
    // HoverReveal that opens it is found once, by its target
    HoverReveal scoreReveal;
    public void HoldScoreHistory(bool hold)
    {
        if (scoreHistory == null) return;
        if (scoreReveal == null)
            foreach (var r in FindObjectsByType<HoverReveal>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (r.target != null && scoreHistory.IsChildOf(r.target.transform)) { scoreReveal = r; break; }
        if (scoreReveal != null) scoreReveal.Hold(hold);
    }

    // for the tutorial (Target.ScoreRow frames it): the history's row `index` from the top (0 = the newest); null when
    // there's no such row. rows on their way out (ShowScoreLog) don't count
    public RectTransform ScoreRow(int index)
    {
        if (scoreHistory == null || index < 0) return null;
        foreach (Transform child in scoreHistory)
        {
            if (!child.gameObject.activeSelf) continue;
            if (index-- == 0) return (RectTransform)child;
        }
        return null;
    }

    // for the tutorial (Target.Settings frames it; TutorialStep.onShow holds its menu open): the Settings button in the
    // "..." menu, found once as the button inside a HoverReveal's target whose click opens Settings (MenuView.ShowSettings),
    // so the title screen's Settings button (in no HoverReveal) isn't it. null when there's none
    Button moreSettingsButton;
    HoverReveal moreReveal;
    public RectTransform SettingsButton()
    {
        if (moreSettingsButton == null)
            foreach (var r in FindObjectsByType<HoverReveal>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (r.target == null) continue;
                foreach (var b in r.target.GetComponentsInChildren<Button>(true))
                    for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++)
                        if (b.onClick.GetPersistentTarget(i) is MenuView && b.onClick.GetPersistentMethodName(i) == nameof(MenuView.ShowSettings))
                        { moreSettingsButton = b; moreReveal = r; break; }
                if (moreSettingsButton != null) break;
            }
        return moreSettingsButton != null ? (RectTransform)moreSettingsButton.transform : null;
    }

    // for the tutorial: the "..." menu (the one SettingsButton is in) held open, as if pinned, or let go (closed)
    public void HoldMoreMenu(bool hold)
    {
        SettingsButton(); // finds the menu
        if (moreReveal != null) moreReveal.Hold(hold);
    }

    public void SetScoreLog(List<ScoreEntry> entries)
    {
        scoreLog.Clear();
        if (entries != null) scoreLog.AddRange(entries);
        ShowScoreLog();
    }

    void ShowScoreLog()
    {
        if (scoreHistory == null) return;
        foreach (var pc in scoreHistory.GetComponents<PaletteColor>()) pc.Apply(); // its box in the palette color now (it may have missed a theme change while hidden)
        foreach (Transform child in scoreHistory)
        {
            child.gameObject.SetActive(false); // out of the layout now; destroyed at the end of the frame
            Destroy(child.gameObject);
        }
        if (scoreLog.Count == 0)
        {
            HistoryText(NewRow(), "No points yet.", HistoryMuted);
            return;
        }
        int shown = scoreLog.Count > historyMaxRows ? historyMaxRows - 1 : scoreLog.Count;
        for (int i = 0; i < shown; i++) BuildRow(scoreLog[i]);
        if (shown < scoreLog.Count)
        {
            int older = scoreLog.Count - shown;
            BuildRow(new ScoreEntry { label = $"{older} earlier", points = scoreLog.Skip(shown).Sum(e => e.points) });
        }
    }

    void BuildRow(ScoreEntry e)
    {
        var row = NewRow();
        // one color per row: combo rows in the earned + green, the rest in the contrast color (as the titles)
        var rowColor = !Application.isPlaying ? (e.combo ? comboPointsColor : pointsColor)
            : UIPalette.LightVersion ? (e.combo ? LightEarnedFlash : UIPalette.Current.accent) // light color version: theme-colored rows, combo rows the fresh green
            : e.combo ? earnedFlashColor : UIPalette.Current.hudText;
        if (e.objects != null)
            for (int i = 0; i < e.objects.Length; i++)
            {
                var c = ObjectColors.Current(e.objects[i]); // its color in the theme now (rows kept from before a theme change too)
                if (i > 0) HistoryText(row, "+", rowColor); // together: object + object
                var icon = Instantiate(objectPrefab, Holder(row, historyIconSize));
                icon.Setup(c, UIBuilder.FitIcon(icon.transform, objectPrefab.transform, historyIconSize));
                icon.Face(Dir.E);
            }
        if (e.door)
        {
            // like the board's door on a side edge: a bar with a square badge in its middle (same proportions)
            float length = historyIconSize * historyDoorSize;
            var spot = Holder(row, historyIconSize);
            var fit = spot.GetComponent<LayoutElement>();
            fit.minWidth = fit.preferredWidth = length * 0.43f;
            DoorPart(spot, new Vector2(length * 0.14f, length));
            DoorPart(spot, Vector2.one * length * 0.43f);
        }
        if (e.ring && e.objects != null && e.objects.Length > 0)
        {
            // centered on the glyph itself (Midline), in a box as tall as the icons, so it sits level with their middles
            var box = Holder(row, historyIconSize);
            var fit = box.GetComponent<LayoutElement>();
            fit.minWidth = fit.preferredWidth = historyArrowWidth;
            var arrow = HistoryText(box, "→", rowColor);
            arrow.fontSize = historyArrowSize;
            arrow.alignment = TextAlignmentOptions.Midline;
            var art = arrow.rectTransform;
            art.anchorMin = Vector2.zero; art.anchorMax = Vector2.one;
            art.offsetMin = art.offsetMax = Vector2.zero;
            art.anchoredPosition = new Vector2(0, historyArrowOffset);
            var ring = Instantiate(destinationPrefab, Holder(row, historyIconSize));
            ring.Setup(ObjectColors.Current(e.objects[0]), UIBuilder.FitIcon(ring.transform, destinationPrefab.transform, historyIconSize));
            ring.SetDelivered(true);
        }
        if (e.label != null) HistoryText(row, e.label, rowColor); // e.g. "2 unused"

        var space = new GameObject("Space", typeof(RectTransform), typeof(LayoutElement));
        space.transform.SetParent(row, false);
        var gap = space.GetComponent<LayoutElement>();
        gap.flexibleWidth = 1;
        gap.minWidth = gap.preferredWidth = historyGap;

        if (e.sum != null) HistoryText(row, e.sum, rowColor);
        var points = HistoryText(row, "+" + e.points, rowColor);
        points.fontStyle = FontStyles.Bold;
        points.alignment = TextAlignmentOptions.Right;
        points.gameObject.AddComponent<LayoutElement>().preferredWidth = pointsWidth;

        foreach (var g in row.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
    }

    RectTransform NewRow() => UIBuilder.NewRow("Row", scoreHistory, historySpacing);

    TMP_Text HistoryText(RectTransform row, string text, Color color) =>
        UIBuilder.NewText("Text", row, text, historyTextSize, color, scoreText != null ? scoreText.font : null);

    void DoorPart(RectTransform spot, Vector2 size)
    {
        var rt = UIBuilder.NewImage("Door", spot, doorIconColor).rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
    }

    // a square spot in a row; the icon goes inside it
    RectTransform Holder(RectTransform row, float size)
    {
        var go = new GameObject("Icon", typeof(RectTransform));
        go.transform.SetParent(row, false);
        UIBuilder.FixedSize(go, size);
        return (RectTransform)go.transform;
    }
}

// one row of the score history
public class ScoreEntry
{
    public Color[] objects; // the objects' colors: one when delivered, several when delivered together
    public bool door;       // it went through a door
    public bool ring;       // → and its filled ring
    public string label;    // a text row, e.g. "3 unused"
    public string sum;      // the working before the points, e.g. "100 + 50 =", or null
    public int points;
    public bool combo;      // the points in the combo color
}
