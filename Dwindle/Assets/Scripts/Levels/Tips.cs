// the end window's tips (shown after "Tip: "), one per trick. Levels.cs and the Level Maker both use these
public static class Tips
{
    public const string EarnedPlus = "Deliver two together to earn a + tile.";
    public const string MorePairsForPlus = "Deliver more pairs together to earn more + tiles."; // an earned + needed for the target, not to finish
    public const string TogetherToFinish = "Some objects have to arrive together.";
    public const string TogetherForScore = "Bring objects in together to score more.";
    public const string Bridge = "The bridge lets two roads cross.";
    public const string DetourToFinish = "Take a detour. Go through a door and come back."; // (one board or several)
    public const string DetourForScore = "Going through a door scores +50, even if your ring is on the same board.";
    public const string OneRoute = "Start one route early, before anyone reaches it.";
    public const string TwoRoutes = "Start two routes early, before anyone reaches them.";
    public const string Pairs = "Pairs break a junction. Bring more in together.";
    public const string PairsAndDetour = Pairs + "\n" + DetourForScore; // a pair trap and a detour, both for the target
    public const string Routing = "Plan each road so it leaves the tiles the others need.";
    public const string Order = "A delivery breaks a tile on its road. Plan who goes first."; // no trick needed to finish
    public const string DoorSymbols = "Each door leads to the door with the same symbol.";
    public const string FewerTiles = "Every unused tile scores. Try using fewer.";
    public const string BridgeAndDetour = "The bridge lets two roads cross.\nTake a detour. Go through a door and come back.";

    // the constant's name for a tip, so the Level Maker writes Tips.Bridge and not the sentence (null: not one of these)
    public static string NameOf(string tip)
    {
        foreach (var f in typeof(Tips).GetFields())
            if (f.IsLiteral && (string)f.GetRawConstantValue() == tip) return f.Name;
        return null;
    }
}
