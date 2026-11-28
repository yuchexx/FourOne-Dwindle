using UnityEngine;

// colors by perceived lightness, strength and hue (OKLab / OKLCH), for turning and building palette colors
public static class OkColor
{
    // a color as (L lightness 0-1, a, b)
    public static Vector3 ToOk(Color c)
    {
        float r = Lin(c.r), g = Lin(c.g), b = Lin(c.b);
        float l = Cbrt(0.4122214708f * r + 0.5363325363f * g + 0.0514459929f * b);
        float m = Cbrt(0.2119034982f * r + 0.6806995451f * g + 0.1073969566f * b);
        float s = Cbrt(0.0883024619f * r + 0.2817188376f * g + 0.6299787005f * b);
        return new Vector3(0.2104542553f * l + 0.7936177850f * m - 0.0040720468f * s,
                           1.9779984951f * l - 2.4285922050f * m + 0.4505937099f * s,
                           0.0259040371f * l + 0.7827717662f * m - 0.8086757660f * s);
    }

    public static float Hue(Color c) { var o = ToOk(c); return Mathf.Atan2(o.z, o.y); } // radians
    public static float Chroma(Color c) { var o = ToOk(c); return Mathf.Sqrt(o.y * o.y + o.z * o.z); }
    public static (float l, float c, float h) Lch(Color c) { var o = ToOk(c); return (o.x, Mathf.Sqrt(o.y * o.y + o.z * o.z), Mathf.Atan2(o.z, o.y)); } // lightness, chroma, hue (radians)

    // lightness, strength and hue (radians) as a color; strength eased off until the color can be shown
    public static Color Make(float lightness, float chroma, float hue, float alpha = 1f)
    {
        lightness = Mathf.Clamp01(lightness);
        for (int i = 0; i < 40; i++, chroma *= 0.95f)
        {
            var rgb = FromOk(new Vector3(lightness, chroma * Mathf.Cos(hue), chroma * Mathf.Sin(hue)));
            if (rgb.r >= -0.001f && rgb.r <= 1.001f && rgb.g >= -0.001f && rgb.g <= 1.001f && rgb.b >= -0.001f && rgb.b <= 1.001f)
                return new Color(Mathf.Clamp01(rgb.r), Mathf.Clamp01(rgb.g), Mathf.Clamp01(rgb.b), alpha);
        }
        return new Color(lightness, lightness, lightness, alpha);
    }

    static Color FromOk(Vector3 o)
    {
        float l = o.x + 0.3963377774f * o.y + 0.2158037573f * o.z, m = o.x - 0.1055613458f * o.y - 0.0638541728f * o.z, s = o.x - 0.0894841775f * o.y - 1.2914855480f * o.z;
        l = l * l * l; m = m * m * m; s = s * s * s;
        return new Color(Gam(4.0767416621f * l - 3.3077115913f * m + 0.2309699292f * s),
                         Gam(-1.2684380046f * l + 2.6097574011f * m - 0.3413193965f * s),
                         Gam(-0.0041960863f * l - 0.7034186147f * m + 1.7076147010f * s));
    }

    static float Lin(float v) => v <= 0.04045f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);
    static float Gam(float v) => v <= 0.0031308f ? 12.92f * v : 1.055f * Mathf.Pow(Mathf.Max(0f, v), 1f / 2.4f) - 0.055f;
    static float Cbrt(float v) => v < 0f ? -Mathf.Pow(-v, 1f / 3f) : Mathf.Pow(v, 1f / 3f);
}
