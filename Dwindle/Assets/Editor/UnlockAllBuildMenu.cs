using System.Linq;
using UnityEditor;
using UnityEditor.Build;

// Tools > Dwindle > Allow Unlock All In Builds: checked, the next Web build opens every level and shows the Unlock all switch in Settings (adds DWINDLE_UNLOCK_ALL)
static class UnlockAllBuildMenu
{
    const string Item = "Tools/Dwindle/Allow Unlock All In Builds", Define = "DWINDLE_UNLOCK_ALL";
    static readonly NamedBuildTarget Target = NamedBuildTarget.WebGL;

    static string[] Defines() { PlayerSettings.GetScriptingDefineSymbols(Target, out var d); return d; }
    static bool On => Defines().Contains(Define);

    [MenuItem(Item)]
    static void Toggle()
    {
        var d = Defines().Where(x => x != Define).ToList();
        if (!On) d.Add(Define);
        PlayerSettings.SetScriptingDefineSymbols(Target, d.ToArray()); // Unity recompiles
    }

    [MenuItem(Item, true)]
    static bool Check() { Menu.SetChecked(Item, On); return true; }
}
