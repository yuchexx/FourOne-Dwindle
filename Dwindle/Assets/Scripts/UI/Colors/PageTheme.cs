using UnityEngine;

// web builds: sends the palette to the page around the game (FitWindow template) at start and on every change
public static class PageTheme
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void DwindlePageTheme(string json);
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        UIPalette.Changed -= Send; // no domain reload: never twice
        UIPalette.Changed += Send;
        Send();
    }

    static void Send()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        var p = UIPalette.Current;
        if (p == null) return;
        string Hex(Color c) => "\"#" + ColorUtility.ToHtmlStringRGB(c) + "\"";
        DwindlePageTheme("{\"light\":" + (UIPalette.LightMode ? "true" : "false")
            + ",\"background\":" + Hex(p.background) + ",\"accent\":" + Hex(p.purpleStar)
            + ",\"title\":" + Hex(p.Get(UIPalette.Role.HomeTitle))
            + ",\"start\":" + Hex(p.Get(UIPalette.Role.HomeStart)) + ",\"startText\":" + Hex(p.Get(UIPalette.Role.HomeStartText))
            + ",\"button\":" + Hex(p.Get(UIPalette.Role.HomeButton)) + ",\"buttonText\":" + Hex(p.Get(UIPalette.Role.HomeButtonText))
            + ",\"panel\":" + Hex(p.panel) + "}");
#endif
    }
}
