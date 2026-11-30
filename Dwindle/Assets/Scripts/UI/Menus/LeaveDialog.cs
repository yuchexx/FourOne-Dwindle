using TMPro;
using UnityEngine;

// the "<" pop-up in a level: the stars so far, then Keep playing, End level, Leave
public class LeaveDialog : MonoBehaviour
{
    public GameObject panel;
    public TMP_Text title;
    public StarRow stars;
    public TMP_Text status; // delivered and score so far

    public void Show(string titleText, bool[] earned, string[] goals, string statusText)
    {
        title.text = titleText;
        stars.Show(earned, false, goals);
        if (status != null) status.text = statusText;
        LayOutContinue();
        MarkMain();
        panel.SetActive(true);
    }

    // Continue (the resume icon) in the row with Quit and End level, at their left and looking like them (its name
    // under the icon); the three centered where the two were
    bool laidOut;
    void LayOutContinue()
    {
        if (laidOut) return;
        laidOut = true;
        var resume = panel.transform.Find("ResumeButton") as RectTransform;
        var quit = panel.transform.Find("QuitButton") as RectTransform;
        var end = panel.transform.Find("EndLevelButton") as RectTransform;
        if (resume == null || quit == null) return;
        float y = quit.anchoredPosition.y, step = end != null ? end.anchoredPosition.x - quit.anchoredPosition.x : 120f;
        float mid = end != null ? (quit.anchoredPosition.x + end.anchoredPosition.x) / 2f : quit.anchoredPosition.x + step / 2f;
        resume.anchorMin = quit.anchorMin; resume.anchorMax = quit.anchorMax; resume.pivot = quit.pivot; resume.sizeDelta = quit.sizeDelta;
        resume.anchoredPosition = new Vector2(mid - step, y);
        quit.anchoredPosition = new Vector2(mid, y);
        if (end != null) end.anchoredPosition = new Vector2(mid + step, y);
        var qIcon = quit.Find("Image") as RectTransform; var rIcon = resume.Find("Image") as RectTransform;
        if (qIcon != null && rIcon != null) { rIcon.anchorMin = qIcon.anchorMin; rIcon.anchorMax = qIcon.anchorMax; rIcon.pivot = qIcon.pivot; rIcon.sizeDelta = qIcon.sizeDelta; rIcon.anchoredPosition = qIcon.anchoredPosition; }
        var qText = quit.GetComponentInChildren<TMP_Text>(true);
        if (qText != null && resume.GetComponentInChildren<TMP_Text>(true) == null)
        {
            var t = Instantiate(qText.gameObject, resume, false).GetComponent<TMP_Text>();
            t.name = qText.name; t.text = "Continue";
        }
    }

    public void Close() => panel.SetActive(false);

    // Continue (the resume icon), the main action, rests in the game screen's button color (as Next level); the other
    // buttons in the accent
    void MarkMain()
    {
        foreach (var h in panel.GetComponentsInChildren<IconHover>(true))
        {
            bool resume = false;
            foreach (var img in h.GetComponentsInChildren<UnityEngine.UI.Image>(true))
                if (img.sprite != null && img.sprite.name.StartsWith("resume")) resume = true;
            h.accentRest = !resume;
        }
    }
}
