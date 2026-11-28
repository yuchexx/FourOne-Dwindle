using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// three stars, each with its goal written under it; the end screen brings the earned ones in one by one, each with a sound
public class StarRow : MonoBehaviour
{
    public Graphic[] stars;     // left to right
    public TMP_Text[] captions; // under each star

    [Header("End screen timing (seconds)")]
    [Tooltip("Wait after the window opens before the first star")] [Min(0f)] public float startDelay = 0.35f;
    [Tooltip("Pause after the Level Complete sound ends before the first star (the first star waits for whichever is later)")] [Min(0f)] public float afterLevelComplete = 0.1f;
    [Tooltip("One star filling")] [Min(0.01f)] public float fillSeconds = 0.25f;
    [Tooltip("Pause after a star fills before the next one starts")] [Min(0f)] public float gap = 0.45f;
    [Tooltip("Extra pause before the gold turns into theme stars")] [Min(0f)] public float themeDelay = 0.3f;
    [Header("Theme stars: white flash")]
    [Tooltip("Between one star's flash and the next")] [Min(0f)] public float flashStagger = 0.12f;
    [Tooltip("Gold to white, growing")] [Min(0.01f)] public float flashUp = 0.10f;
    [Tooltip("White to the theme color, back to size")] [Min(0.01f)] public float flashDown = 0.18f;
    [Tooltip("How big the star grows at the flash")] [Min(1f)] public float flashGrow = 1.2f;

    // animate: the earned stars fill their slots one at a time with the Star sound, each a note higher (the end screen); else all at once
    public void Show(bool[] earned, bool purple, string[] goals, bool animate = false)
    {
        StopAllCoroutines();
        for (int i = 0; i < stars.Length; i++)
        {
            if (stars[i] is StarGraphic sg) sg.outlineColor = Color.clear;
            if (captions != null && i < captions.Length && captions[i] != null)
                captions[i].text = i < goals.Length ? goals[i] : "";
            bool on = Earned(earned, i);
            Paint(i, on && !animate, purple);
            stars[i].rectTransform.localScale = Vector3.one;
        }
        if (animate && isActiveAndEnabled) StartCoroutine(PopIn(earned, purple));
        else if (animate) for (int i = 0; i < stars.Length; i++) Paint(i, Earned(earned, i), purple); // not showing: no animation
    }

    static bool Earned(bool[] earned, int i) => i < earned.Length && earned[i];

    // earned: gold, or the theme color with its glitter for theme stars; else empty
    void Paint(int i, bool on, bool purple)
    {
        var palette = UIPalette.Current;
        stars[i].color = on ? (purple ? palette.purpleStar : palette.star) : palette.starEmpty;
        StarSparkle.Set(stars[i], on && purple);
    }

    IEnumerator PopIn(bool[] earned, bool purple)
    {
        // the later of: Start Delay, or the Level Complete sound plus a short pause
        float left = AudioManager.LevelCompleteLeft;
        yield return new WaitForSecondsRealtime(Mathf.Max(startDelay, left > 0f ? left + afterLevelComplete : 0f));
        int note = 0;
        for (int i = 0; i < stars.Length; i++)
        {
            if (!Earned(earned, i)) continue;
            AudioManager.Play(AudioManager.Sfx.Star, AudioManager.Note(note * 2)); // a step up the scale each star
            note++;
            // the empty slot fills gold, same size
            yield return Fade(i, UIPalette.Current.starEmpty, UIPalette.Current.star);
            Paint(i, true, false);
            yield return new WaitForSecondsRealtime(gap);
        }
        if (!purple || note == 0) yield break;
        // theme stars: left to right, each gold star flashes white while growing, then settles into the theme color glittering
        yield return new WaitForSecondsRealtime(themeDelay);
        AudioManager.Play(AudioManager.Sfx.Star, AudioManager.Note(note * 2)); // one more step up
        var lit = new bool[stars.Length];
        float end = (note - 1) * flashStagger + flashUp + flashDown;
        for (float t = 0f; t < end; t += Time.unscaledDeltaTime)
        {
            var p = UIPalette.Current;
            for (int i = 0, n = 0; i < stars.Length; i++)
            {
                if (!Earned(earned, i)) continue;
                float v = t - flashStagger * n++;
                if (v < 0f) continue;
                if (v < flashUp) Flash(i, Color.Lerp(p.star, Color.white, Smooth(v / flashUp)), Mathf.Lerp(1f, flashGrow, Smooth(v / flashUp)));
                else
                {
                    if (!lit[i]) { StarSparkle.Set(stars[i], true); lit[i] = true; } // the glitter starts as it settles
                    float k = Smooth((v - flashUp) / flashDown);
                    Flash(i, Color.Lerp(Color.white, p.purpleStar, k), Mathf.Lerp(flashGrow, 1f, k));
                }
            }
            yield return null;
        }
        for (int i = 0; i < stars.Length; i++) if (Earned(earned, i)) { Paint(i, true, true); stars[i].rectTransform.localScale = Vector3.one; }
    }

    static float Smooth(float k) => Mathf.SmoothStep(0f, 1f, k);
    void Flash(int i, Color c, float scale) { stars[i].color = c; stars[i].rectTransform.localScale = Vector3.one * scale; }

    IEnumerator Fade(int i, Color from, Color to)
    {
        for (float t = 0f; t < fillSeconds; t += Time.unscaledDeltaTime)
        {
            stars[i].color = Color.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / fillSeconds));
            yield return null;
        }
    }
}
