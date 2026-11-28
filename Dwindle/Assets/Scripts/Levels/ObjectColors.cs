using System.Collections.Generic;
using UnityEngine;

// the six object colors (Neon), turned with the theme by perceived color (OKLCH: same brightness and strength,
// only the hue moves). Levels.cs names the objects by their original colors; Apply repaints every level's objects
public static class ObjectColors
{
    // slots as named in Levels.cs: Red, Orange, Green, Cyan, Blue, Purple
    static readonly Color[] original = { new(0.92f, 0.30f, 0.30f), new(1.00f, 0.60f, 0.15f), new(0.25f, 0.62f, 0.35f), new(0.25f, 0.80f, 0.85f), new(0.30f, 0.50f, 1.00f), new(0.62f, 0.42f, 0.90f) };
    static readonly string[] neon = { "#FF4D6D", "#FFB21E", "#2FD67B", "#14C8EA", "#3D7BFF", "#B54CFF" }; // as designed for Purple

    static Color Get(int i)
    {
        ColorUtility.TryParseHtmlString(neon[i], out var c);
        float by = UIPalette.ChosenTheme is Color theme ? OkColor.Hue(theme) - OkColor.Hue(UIPalette.Current.defaultAccent) : 0f;
        var (lightness, chroma, hue) = OkColor.Lch(c);
        hue += by;
        if (UIPalette.LightMode) // the light version: a little lighter and softer, the hue nudged toward the theme
        {
            float themeHue = OkColor.Hue(UIPalette.ChosenTheme ?? UIPalette.Current.defaultAccent);
            float toTheme = Mathf.DeltaAngle(hue * Mathf.Rad2Deg, themeHue * Mathf.Rad2Deg);
            hue += Mathf.Sign(toTheme) * Mathf.Min(Mathf.Abs(toTheme), LightHueNudge) * Mathf.Deg2Rad;
            lightness = Mathf.Min(0.9f, lightness + LightLighter);
            chroma *= UIPalette.HighContrast ? HighContrastStronger : LightSofter; // (High contrast: stronger instead)
            float deg = Mathf.Repeat(hue * Mathf.Rad2Deg, 360f);
            if (Session.themeColor == Session.ThemeColor.Rose && deg > 70f && deg < 135f) { hue = RoseOrangeHue * Mathf.Deg2Rad; lightness = RoseOrangeLightness; chroma = Mathf.Max(chroma, 0.16f); } // Rose: its yellow object (Purple's red, turned) looks muddy: an orange instead
        }
        else if (UIPalette.HighContrast) { lightness += HighContrastLighter; chroma *= HighContrastStronger; } // High contrast: a little brighter and stronger
        return UIPalette.Spread(OkColor.Make(lightness, chroma, hue)); // (Light + High contrast: lightness spread)
    }

    public static Color Red => Get(0);
    public static Color Orange => Get(1);
    public static Color Green => Get(2);
    public static Color Cyan => Get(3);
    public static Color Blue => Get(4);
    public static Color Purple => Get(5);

    // an original color (Levels.cs) in Neon; any other color as it is
    public static Color Of(Color c)
    {
        for (int i = 0; i < original.Length; i++)
            if (Mathf.Abs(original[i].r - c.r) < 0.01f && Mathf.Abs(original[i].g - c.g) < 0.01f && Mathf.Abs(original[i].b - c.b) < 0.01f) return Get(i);
        return c;
    }

    // every level's objects in Neon for the theme now (originals kept, so a new theme turns them again)
    static readonly Dictionary<ObjectSpec, Color> originals = new();
    static readonly Dictionary<Color, int> slotOf = new(); // every color given out so far -> its slot
    public static void Apply()
    {
        for (int i = 0; i < original.Length; i++) slotOf[Get(i)] = i;
        foreach (var level in Levels.All)
            foreach (var spec in level.objects)
            {
                if (!originals.TryGetValue(spec, out var o)) originals[spec] = o = spec.color;
                spec.color = Of(o);
            }
    }

    // a color given out under any theme, as its slot's color now (e.g. score rows kept from before a theme change)
    public static Color Current(Color c) => slotOf.TryGetValue(c, out var i) ? Get(i) : c;

    // a color's name as a player would say it (by its perceived hue), e.g. for the guides' "Bring Red to its ring"
    public static string Name(Color c)
    {
        if (OkColor.Chroma(c) < 0.04f) return "Grey";
        float h = Mathf.Repeat(OkColor.Hue(c) * Mathf.Rad2Deg, 360f);
        return h < 8f ? "Pink" : h < 40f ? "Red" : h < 80f ? "Orange" : h < 115f ? "Yellow" : h < 165f ? "Green"
             : h < 195f ? "Teal" : h < 235f ? "Cyan" : h < 275f ? "Blue" : h < 320f ? "Purple" : "Pink";
    }

    // first in line for a theme change, so everything that repaints after it already sees the new colors
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Listen() { UIPalette.Changed -= Apply; UIPalette.Changed += Apply; Apply(); }

    public static float HighContrastLighter = 0.05f, HighContrastStronger = 1.15f; // High contrast: brightness added, color strength scaled
    public static float LightLighter = 0.06f, LightSofter = 0.8f, LightHueNudge = 8f; // light version: brightness added, strength scaled, degrees toward the theme
    public static float RoseOrangeHue = 55f, RoseOrangeLightness = 0.78f; // Rose, light version: the orange that replaces its yellow object
}
