using UnityEditor;

// Tools > Dwindle > Fresh Save Each Play (checked by default): each Play in the editor shows every pop-up and guide again,
// as for a new player; stars and settings stay (Unlock all is on in the editor unless turned off in Settings). uncheck it
// to keep the seen tutorials too. only the editor: builds keep their saves (each web build has its own)
static class FreshSaveMenu
{
    const string Item = "Tools/Dwindle/Fresh Save Each Play";

    [MenuItem(Item)]
    static void Toggle() => EditorPrefs.SetBool(Session.FreshSaveKey, !EditorPrefs.GetBool(Session.FreshSaveKey, true));

    [MenuItem(Item, true)]
    static bool Check() { Menu.SetChecked(Item, EditorPrefs.GetBool(Session.FreshSaveKey, true)); return true; }
}
