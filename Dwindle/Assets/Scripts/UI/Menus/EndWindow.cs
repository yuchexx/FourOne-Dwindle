using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// the window when a level ends: stars, score, a short line, and the buttons that can be used, centered
public class EndWindow : MonoBehaviour
{
    public GameObject panel;
    public TMP_Text title;
    public StarRow stars;
    public TMP_Text score;
    public TMP_Text note; // a tip or a cheer; hidden when there's none
    public Button undoButton;
    public Button replayButton;
    public Button homeButton;
    public Button nextButton;
    [Tooltip("Space between the buttons")]
    public float buttonSpacing = 24f;
    [Header("The HUD's score corner, kept showing above this window with its history open")]
    [Tooltip("Optional: a Canvas on the score corner (TopRight), Override Sorting off; lifted above while this is open")]
    public Canvas keepOnTop;
    public HudView hud; // opens the score history while this is open
    bool raised; // only puts back what it lifted

    public void Show(string titleText, bool[] earned, bool purple, string[] goals, string scoreText, string noteText,
                     bool canUndo, bool canNext)
    {
        title.text = titleText;
        score.text = scoreText;
        if (note != null)
        {
            note.text = noteText ?? "";
            note.gameObject.SetActive(!string.IsNullOrEmpty(noteText));
        }
        undoButton.gameObject.SetActive(canUndo);
        nextButton.gameObject.SetActive(canNext);
        if (wall == null) wall = PileWall.Make(panel.transform); // the pile on the floor, behind everything
        panel.SetActive(true);
        stars.Show(earned, purple, goals, animate: true); // after the window shows: the earned stars pop in one by one
        MarkNext();
        PlaceContent();
        LayOutButtons();
        if (keepOnTop != null) { keepOnTop.overrideSorting = true; keepOnTop.sortingOrder = 10; }
        if (hud != null) hud.HoldScoreHistory(true);
        raised = true;
        StartCoroutine(EnterPile());
    }

    // the content (title, stars, score, tip, buttons) moved up a little over the pile; Home and the pile stay
    static readonly Vector2 ContentOffset = new Vector2(0f, 10f);
    PileWall wall;
    readonly System.Collections.Generic.Dictionary<RectTransform, Vector2> placed = new();
    void PlaceContent()
    {
        foreach (Transform t in panel.transform)
        {
            if (!(t is RectTransform r) || (homeButton != null && t == homeButton.transform) || t.GetComponent<PileWall>()) continue;
            if (!placed.ContainsKey(r)) placed[r] = r.anchoredPosition; // where the scene has it
            r.anchoredPosition = placed[r] + ContentOffset;
        }
    }

    // how it arrives: the dim and the rising pile fade in at once, the content (all but the pile) a second
    // later, once the pile is mostly up
    readonly System.Collections.Generic.List<CanvasGroup> contentGroups = new();
    [System.NonSerialized] public System.Action covered; // the window fully in (MenuView closes the Leave screen under it)
    System.Collections.IEnumerator EnterPile()
    {
        var group = panel.GetComponent<CanvasGroup>(); if (group == null) group = panel.AddComponent<CanvasGroup>();
        contentGroups.Clear();
        foreach (Transform t in panel.transform)
        {
            if (t.GetComponent<PileWall>()) continue;
            var g = t.GetComponent<CanvasGroup>(); if (g == null) g = t.gameObject.AddComponent<CanvasGroup>();
            g.alpha = 0f; contentGroups.Add(g);
        }
        bool told = false;
        for (float t = 0f; t < 1.5f; t += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f))
        {
            group.alpha = Wall.Ease(t / 0.4f);
            if (!told && t >= 0.4f) { told = true; covered?.Invoke(); }
            float c = Wall.Ease((t - 1f) / 0.5f);
            foreach (var g in contentGroups) g.alpha = c;
            yield return null;
        }
        if (!told) covered?.Invoke();
        group.alpha = 1f; foreach (var g in contentGroups) g.alpha = 1f;
    }

    public void Close()
    {
        panel.SetActive(false);
        StopAllCoroutines(); // a fade cut short: whole again next time
        if (panel.TryGetComponent(out CanvasGroup g)) g.alpha = 1f;
        foreach (var cg in contentGroups) if (cg != null) cg.alpha = 1f; // (cut short)
        if (!raised) return;
        raised = false;
        if (keepOnTop != null) keepOnTop.overrideSorting = false;
        if (hud != null) hud.HoldScoreHistory(false);
    }

    // Next, the main action, rests in the usual color; the other buttons in the light purple (IconHover.accentRest)
    void MarkNext()
    {
        foreach (var h in panel.GetComponentsInChildren<IconHover>(true)) h.accentRest = nextButton == null || h.gameObject != nextButton.gameObject;
    }

    // the shown buttons side by side, centered; Home stays where it's placed
    void LayOutButtons()
    {
        var shown = new[] { undoButton, replayButton, nextButton }
            .Where(b => b != null && b.gameObject.activeSelf).Select(b => (RectTransform)b.transform).ToList();
        float x = -(shown.Sum(r => r.rect.width) + buttonSpacing * (shown.Count - 1)) / 2f;
        foreach (var r in shown)
        {
            float w = r.rect.width;
            r.anchoredPosition = new Vector2(x + w * r.pivot.x + ContentOffset.x, r.anchoredPosition.y);
            x += w + buttonSpacing;
        }
    }
}
