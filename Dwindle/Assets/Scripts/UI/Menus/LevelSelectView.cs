using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// the Levels page: every level's card in rows, in pages (< and >), each color group's cards in its own shade of the theme
// color, then a card past the last level that opens the ending: a regular card while
// locked, a whole row once open
public class LevelSelectView : MonoBehaviour
{
    [Tooltip("Back goes to the title screen")]
    public MenuView menu;

    [Header("Cards")]
    public LevelCard cardTemplate;
    [Min(1)] public int cardsPerRow = 4;
    [Tooltip("A short row (fewer than Cards Per Row) starts at the left, under the full rows; off: centered")]
    public bool leftAlignRows = true;
    [Tooltip("Rows of cards on one page; more go on the next page")]
    [Min(1)] public int rowsPerPage = 4;
    [Tooltip("Space between cards side by side")]
    public float cardSpacing = 24f;
    [Tooltip("Space between rows")]
    public float rowSpacing = 24f;
    [Tooltip("A card's text; {n} is the level's number")]
    public string cardText = "Level {n}";
    public string lockedText = "Locked";

    [Header("Pages")]
    public Button prevButton; // <
    public Button nextButton; // >
    public TMP_Text pageLabel;
    [Tooltip("{p} is the page's number, {total} the number of pages")]
    public string pageText = "{p}/{total}";

    // the card past the last level, once it's passed: opens the ending screen
    const string EndCardText = "The End";
    // each color group's own color (the ending's confetti uses them)
    [NonSerialized] public Color[] groupColors = { new Color32(0x6B, 0x70, 0xF0, 0xFF), new Color32(0xE0, 0x52, 0x4F, 0xFF), new Color32(0x3F, 0xAE, 0x6A, 0xFF), new Color32(0xEF, 0x8A, 0x2C, 0xFF), new Color32(0xC2, 0x56, 0x9B, 0xFF), new Color32(0x4A, 0x7F, 0xE0, 0xFF) };
    // section shades: the theme color darkened toward this, sections taking turns between a lighter and
    // a darker deep shade; every card of a section the same
    static readonly Color ShadeToward = new Color32(0x0E, 0x0F, 0x12, 0xFF);
    const float LightDarken = 0.45f, DarkDarken = 0.69f; // purple: #4B4F90, #303359

    readonly List<LevelCard> cards = new List<LevelCard>();
    readonly List<string> names = new List<string>();   // each card's text: "Level 1"
    readonly List<int> colorOf = new List<int>();      // each card's color group (LevelData.colorGroup)
    readonly List<int> pageOf = new List<int>();        // each card's page
    int levelCount;                                      // the levels' cards (the end card comes after them)
    bool EndOpen => levelCount > 0 && Session.FinaleOpen; // every level starred, or Unlock all (editor)
    bool laidOutOpen; // EndOpen when the cards were last laid out
    Vector2 labelAnchorMin, labelAnchorMax, labelPosition, labelSize;
    TextAlignmentOptions labelAlignment;
    Vector2 cardSize, firstCard; // the template's size and spot (the top row of a page)
    int page, pageCount = 1;

    void OnValidate()
    {
        if (Application.isPlaying && cards.Count > 0) { Layout(); Refresh(); }
    }

    // a theme, light mode or contrast change repaints the cards (once, at the frame's end)
    bool paletteDirty;
    void OnEnable() => UIPalette.Changed += RefreshLater;
    void OnDisable() => UIPalette.Changed -= RefreshLater;
    void RefreshLater() => paletteDirty = true;
    void LateUpdate() { if (paletteDirty) { paletteDirty = false; Refresh(); } }

    // one card per level, then the end card; onPick gets the level's index (the end card: the level count)
    public void Build(IList<LevelData> levels, Action<int> onPick)
    {
        foreach (var c in cards) Destroy(c.gameObject);
        cards.Clear(); names.Clear(); colorOf.Clear();
        levelCount = levels.Count;
        cardTemplate.gameObject.SetActive(false);
        var label = cardTemplate.label.rectTransform;
        labelAnchorMin = label.anchorMin; labelAnchorMax = label.anchorMax;
        labelPosition = label.anchoredPosition; labelSize = label.sizeDelta;
        labelAlignment = cardTemplate.label.alignment;
        var templateRect = (RectTransform)cardTemplate.transform;
        cardSize = templateRect.sizeDelta; firstCard = templateRect.anchoredPosition;
        for (int i = 0; i <= levels.Count; i++)
        {
            bool end = i == levels.Count;
            var card = Instantiate(cardTemplate, cardTemplate.transform.parent);
            card.name = end ? "EndCard" : $"Level{i + 1}Card";
            card.button.onClick = new Button.ButtonClickedEvent(); // drops anything set on the template in the Inspector
            int index = i; // copy for the click handler
            card.button.onClick.AddListener(() => onPick(index));
            foreach (var edge in card.tutorialFrame) edge.gameObject.SetActive(false); // (the old locked-tutorial frame)
            cards.Add(card);
            names.Add(end ? EndCardText : cardText.Replace("{n}", levels[i].label ?? (i + 1).ToString()));
            colorOf.Add(end ? -1 : levels[i].colorGroup);
        }
        if (prevButton != null) { prevButton.onClick.RemoveListener(PrevPage); prevButton.onClick.AddListener(PrevPage); }
        if (nextButton != null) { nextButton.onClick.RemoveListener(NextPage); nextButton.onClick.AddListener(NextPage); }
        Layout();
        Refresh();
    }

    // a card's grey: its group's shade, a group's first level tinted toward the accent; locked: faded toward the page
    Color CardShade(int i, bool open)
    {
        var c = SectionShade(Mathf.Max(0, colorOf[i]));
        return open ? c : Color.Lerp(c, UIPalette.Current.background, 0.4f);
    }

    // a section's shade of the theme color: the lighter one for sections 1, 3, 5, the darker for 2, 4, 6
    static Color SectionShade(int group) => UIPalette.LightVersion
        ? (Session.themeColor == Session.ThemeColor.Teal // Teal: a step darker, its light shades are hard to see
            ? (group % 2 == 0 ? UIPalette.LightShade(0.74f, 0.08f, 0f) : UIPalette.LightShade(0.67f, 0.09f, -12f))
            : (group % 2 == 0 ? UIPalette.LightShade(0.84f, 0.065f, 0f) : UIPalette.LightShade(0.78f, 0.075f, -12f))) // light color version: two light shades
        : Color.Lerp(UIPalette.ShadeTheme, ShadeToward, group % 2 == 0 ? LightDarken : DarkDarken);

    // each section's shade as the cards show it: the ending screen's swatches
    public Color[] SectionColors()
    {
        var res = new Color[Levels.GroupNames.Length];
        for (int g = 0; g < res.Length; g++) res[g] = SectionShade(g);
        return res;
    }

    // rows of cardsPerRow, rowsPerPage rows a page; the end card: once open, a row of its own as wide as a row
    void Layout()
    {
        pageOf.Clear();
        laidOutOpen = EndOpen;
        int row = 0, inRow = 0;
        float RowY(int r) => firstCard.y - (r % rowsPerPage) * (cardSize.y + rowSpacing);
        for (int i = 0; i < cards.Count; i++)
        {
            var rt = (RectTransform)cards[i].transform;
            if (i == levelCount && laidOutOpen) // the open end card
            {
                if (inRow > 0) { row++; inRow = 0; }
                rt.sizeDelta = new Vector2(cardsPerRow * cardSize.x + (cardsPerRow - 1) * cardSpacing, cardSize.y);
                rt.anchoredPosition = new Vector2(firstCard.x, RowY(row));
            }
            else
            {
                rt.sizeDelta = cardSize;
                int across = leftAlignRows ? cardsPerRow : Mathf.Min(cardsPerRow, cards.Count - (i - inRow));
                rt.anchoredPosition = new Vector2(firstCard.x + (inRow - (across - 1) / 2f) * (cardSize.x + cardSpacing), RowY(row));
            }
            pageOf.Add(row / rowsPerPage);
            if (++inRow == cardsPerRow || (i == levelCount && laidOutOpen)) { row++; inRow = 0; }
        }
        pageCount = Mathf.Max(1, (row + (inRow > 0 ? 1 : 0) + rowsPerPage - 1) / rowsPerPage);
        ShowPage(page);
    }

    // the Levels page's Back: to the title screen
    public void Back() { if (menu != null) menu.HideLevels(); }

    // the Levels button: on the page left last time if only browsed since; else the last opened level's page (before
    // any, the level to play next)
    public void Open()
    {
        Layout(); // the end card may have just opened
        Refresh();
        if (browsedPage >= 0) { ShowPage(browsedPage); return; }
        int level = Session.lastOpened >= 0 ? Session.lastOpened : Session.StartLevel(levelCount);
        ShowPage(level >= 0 && level < pageOf.Count ? pageOf[level] : 0);
    }

    // the page the player paged to (< or >), kept till a level is opened (this session only)
    int browsedPage = -1;
    public void ForgetBrowsing() => browsedPage = -1;
    public void PrevPage() { ShowPage(page - 1); browsedPage = page; }
    public void NextPage() { ShowPage(page + 1); browsedPage = page; }

    // only that page's cards; < and > greyed at the ends, hidden with one page
    public void ShowPage(int p)
    {
        page = Mathf.Clamp(p, 0, pageCount - 1);
        for (int i = 0; i < cards.Count; i++) cards[i].gameObject.SetActive(pageOf[i] == page);
        bool several = pageCount > 1;
        if (prevButton != null) { prevButton.gameObject.SetActive(several); prevButton.interactable = page > 0; }
        if (nextButton != null) { nextButton.gameObject.SetActive(several); nextButton.interactable = page < pageCount - 1; }
        if (pageLabel != null)
        {
            pageLabel.gameObject.SetActive(several);
            pageLabel.text = pageText.Replace("{p}", (page + 1).ToString()).Replace("{total}", pageCount.ToString());
        }
    }

    // locks and stars, from this session's results
    public void Refresh()
    {
        if (cards.Count == 0) return;
        if (laidOutOpen != EndOpen) Layout(); // the end card opened or closed (Unlock all)
        var palette = UIPalette.Current;
        for (int i = 0; i < cards.Count; i++)
        {
            var card = cards[i];
            if (i >= levelCount) // the end card: the accent, its name, no stars; locked (faded) till the ending opens
            {
                card.button.interactable = EndOpen;
                var endFill = EndOpen ? palette.accent : Color.Lerp(palette.button, UIPalette.ShadeTheme, 0.35f);
                if (card.button.targetGraphic != null) card.button.targetGraphic.color = endFill;
                card.label.color = UIPalette.LightVersion ? UIPalette.WhiteOn(endFill) : UIPalette.BestText(endFill); // (light color version: white) // black or white, whichever reads better (light color version: white)
                card.label.text = EndOpen ? names[i] : lockedText;
                card.label.fontStyle |= TMPro.FontStyles.UpperCase | TMPro.FontStyles.Bold; // THE END in bold capitals
                PlaceLabel(card.label, false); // centred on the card
                foreach (var st in card.stars) st.gameObject.SetActive(false);
                continue;
            }
            var record = Session.Get(i);
            bool open = Session.IsUnlocked(i);
            card.button.interactable = open;
            var fill = CardShade(i, open);
            if (card.button.targetGraphic != null) card.button.targetGraphic.color = fill;
            card.label.color = !UIPalette.LightMode ? palette.contrastColor : UIPalette.WhiteOn(fill); // light color version: white // the level names in the theme's contrast (Light mode: black or white, whichever reads)
            card.label.text = open ? names[i] : lockedText;
            card.label.fontStyle &= ~TMPro.FontStyles.UpperCase; // level names as written
            PlaceLabel(card.label, open);
            for (int s = 0; s < card.stars.Length; s++)
            {
                bool earned = s < record.stars;
                card.stars[s].gameObject.SetActive(open);
                card.stars[s].color = earned ? (record.purple ? palette.purpleStar : palette.star) : palette.starEmpty;
                StarSparkle.Set(card.stars[s], open && earned && record.purple); // purple stars sparkle
            }
        }
    }

    // open: where the template's Label is. locked (and the end card): the whole card, centered
    void PlaceLabel(TMP_Text label, bool open)
    {
        var rt = label.rectTransform;
        label.margin = Vector4.zero;
        if (open)
        {
            rt.anchorMin = labelAnchorMin; rt.anchorMax = labelAnchorMax;
            rt.sizeDelta = labelSize;
            rt.anchoredPosition = labelPosition;
            label.alignment = labelAlignment;
        }
        else
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;
            rt.anchoredPosition = Vector2.zero;
            label.alignment = TextAlignmentOptions.Center;
        }
    }
}
