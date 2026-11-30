using System.Collections.Generic;
using UnityEngine;

// the menus' walls under the mouse (Settings > Visual > Mosaic hover; the title screen's wall has its own): a square the
// pointer passes over breaks off and tumbles down, then a few seconds later grows back in its spot (no click). each wall
// keeps one, registers its squares after building, and calls Update last in its own Update so these moves win
public sealed class WallTouch
{
    public static bool On = true; // Settings > Visual > Mosaic hover (Session.wallHover sets it)
    const float FallSeconds = 1.2f;

    sealed class Sq { public RectTransform rt; public Vector3 home; public float angle, broke = -99f, born = -99f, vx, vy, vr; }
    readonly List<Sq> squares = new();
    Vector2 lastPointer;

    public void Clear() => squares.Clear();
    public void Add(RectTransform rt) => squares.Add(new Sq { rt = rt, home = rt.localPosition, angle = rt.localEulerAngles.z });

    // space: the wall's own RectTransform (the squares' parent); reach: how near the pointer breaks a square, local units
    public void Update(RectTransform space, float reach)
    {
        if (squares.Count == 0) return;
        float now = Time.unscaledTime;
        var pointer = UnityEngine.InputSystem.Pointer.current;
        if (On && pointer != null)
        {
            Vector2 screen = pointer.position.ReadValue();
            if ((screen - lastPointer).sqrMagnitude > 1f && RectTransformUtility.ScreenPointToLocalPointInRectangle(space, screen, null, out var local))
                foreach (var s in squares)
                {
                    if (s.broke > s.born || s.rt == null || !s.rt.gameObject.activeInHierarchy || s.rt.localScale.x < 0.5f || (s.rt.localPosition - s.home).sqrMagnitude > 4f) continue; // down already, not shown yet, or on the move (rising, dropping)
                    var d = (Vector2)s.home - local;
                    if (d.magnitude > reach) continue;
                    s.broke = now; float len = Mathf.Max(1f, d.magnitude);
                    s.vx = d.x / len * 240f + Random.Range(-50f, 50f); s.vy = Random.Range(60f, 260f); s.vr = Random.Range(-340f, 340f);
                    s.born = -99f;
                }
            lastPointer = screen;
        }
        foreach (var s in squares)
        {
            if (s.rt == null || s.broke < 0f) continue;
            float k = now - s.broke;
            if (s.born < s.broke) // falling, then waiting to grow back
            {
                if (k < FallSeconds)
                {
                    s.rt.localPosition = s.home + new Vector3(s.vx * k, s.vy * k - 550f * k * k, 0f);
                    s.rt.localEulerAngles = new Vector3(0f, 0f, s.angle + s.vr * k);
                    s.rt.localScale = Vector3.one * (1f - Wall.Ease(k / FallSeconds));
                }
                else if (s.rt.localScale.x != 0f) s.rt.localScale = Vector3.zero; // once, not every frame (each change redraws the canvas)
                if (k > 4f + (s.home.x * 7.31f % 1f + 1f) % 1f * 2f) { s.born = now; s.rt.localPosition = s.home; s.rt.localEulerAngles = new Vector3(0f, 0f, s.angle); } // grows back after 4-6 s
            }
            if (s.born > s.broke) // growing back in its spot
            {
                float g = Wall.Ease((now - s.born) * 2.4f);
                s.rt.localScale = Vector3.one * g;
                if (g >= 1f) s.broke = -99f; // whole again: the wall's own look from here
            }
        }
    }
}
