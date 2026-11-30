using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class RulesRoutesDemo : MonoBehaviour
{
    public enum RouteKind { Junction, Bridge, Doors }

    public TMP_FontAsset font;
    [Tooltip("How fast the demo plays: 1 = the original pace, higher is faster (moves and pauses alike)")] [Min(0.1f)] public float speed = 2f;
    public RouteKind kind;

    const float CellSize = 92f;
    const float DoorCellSize = 82f;
    static readonly float Outside = CellSize * (1.5f + RulesDemoUI.OutsideOffset);
    static readonly float DoorOutside = 230f + DoorCellSize * (1.5f + RulesDemoUI.OutsideOffset);

    static Color Green => ObjectColors.Green;
    static Color ChoiceFill => UIPalette.LightVersion ? UIPalette.Current.LightTurn(UIPalette.Current.rulesJunctionLight) : UIPalette.Current.contrastLight; // the junction while its arrows ask: the theme's contrast
    RectTransform actor;
    RectTransform secondActor;
    RectTransform cursor;
    RectTransform choices;
    RectTransform selection;
    Image junctionFill;
    CanvasGroup actorVisibility;
    CanvasGroup secondVisibility;
    float startedAt;

    void Awake()
    {
        var root = RulesDemoUI.Group("Route demonstration", transform,
            new Vector2(0, -50), new Vector2(900, 432));
        if (kind != RouteKind.Doors)
            RulesDemoUI.Box("Background", root, Vector2.zero,
                kind == RouteKind.Junction ? new Vector2(430, 420) : new Vector2(480, 432), RulesDemoUI.Panel);
        switch (kind)
        {
            case RouteKind.Junction:
                BuildJunction(root);
                break;
            case RouteKind.Bridge:
                BuildBridge(root);
                break;
            case RouteKind.Doors:
                BuildDoors(root);
                break;
        }
        string caption = kind == RouteKind.Junction ? "Choose a direction: click an arrow, or use the keys."
            : kind == RouteKind.Bridge ? "Cross straight through without connecting paths."
            : "Teleport through a matching door,<br>then click an arrow or use the keys.";
        // Center the text block between the mini-tabs (bottom: 246) and each board panel.
        float boardTop = kind == RouteKind.Junction ? 160f : kind == RouteKind.Bridge ? 166f : 141f;
        float captionY = (246f + boardTop) * .5f;
        RulesDemoUI.Label("Route caption", transform,
            new Vector2(0, captionY),
            new Vector2(930, 60), caption, 24, font, TextAlignmentOptions.Center);
        if (kind == RouteKind.Doors) // the keys either side of the caption, W A S D left (the boards fill the width below)
        {
            const float key = 30f, side = 290f;
            arrowKeys = KeysPicture.Make(transform, new Vector2(side, captionY), true, key, RulesDemoUI.TileFill, RulesDemoUI.Path, RulesDemoUI.Red, font);
            letterKeys = KeysPicture.Make(transform, new Vector2(-side, captionY), false, key, RulesDemoUI.TileFill, RulesDemoUI.Path, RulesDemoUI.Red, font);
        }
    }

    void OnEnable()
    {
        startedAt = Time.unscaledTime;
        Render(0f);
    }

    void Update() => Render((Time.unscaledTime - startedAt) * speed);

    void Grid(RectTransform root, string name, Vector2 center, float step)
    {
        for (int row = -1; row <= 1; row++)
            for (int column = -1; column <= 1; column++)
                RulesDemoUI.Box(name + " cell", root, center + new Vector2(column * step, row * step),
                    Vector2.one * (step - 2), RulesDemoUI.TileFill);
    }

    void BuildJunction(RectTransform root)
    {
        RulesDemoUI.EndLine("Start line", root, new Vector2(0, CellSize * 1.5f), new Vector2(0, Outside),
            Green, CellSize, RulesDemoUI.ObjectRatio);
        RulesDemoUI.EndLine("Goal line", root, new Vector2(0, -CellSize * 1.5f), new Vector2(0, -Outside),
            Green, CellSize, RulesDemoUI.RingRatio);
        Grid(root, "Junction board", Vector2.zero, CellSize);
        var junction = RulesDemoUI.Tile("Junction tile", root, new Vector2(0, CellSize), TileType.Cross, CellSize - 2);
        junctionFill = junction.GetComponent<Image>();
        RulesDemoUI.Tile("Left route", root, new Vector2(-CellSize, CellSize), TileType.StraightH, CellSize - 2);
        RulesDemoUI.Tile("Right route", root, new Vector2(CellSize, CellSize), TileType.StraightH, CellSize - 2);
        RulesDemoUI.Tile("Lower route", root, Vector2.zero, TileType.StraightV, CellSize - 2);
        RulesDemoUI.Tile("Lower continuation", root, new Vector2(0, -CellSize), TileType.StraightV, CellSize - 2);
        RulesDemoUI.Ring("Green destination", root, new Vector2(0, -Outside), Green, CellSize * RulesDemoUI.RingRatio);
        actor = RulesDemoUI.Actor("Junction object", root, new Vector2(0, Outside), Green, CellSize * RulesDemoUI.ObjectRatio, Dir.S);
        actorVisibility = actor.gameObject.AddComponent<CanvasGroup>();
        choices = RulesDemoUI.Group("Direction choices", root, new Vector2(0, CellSize), Vector2.one * CellSize);
        float offset = CellSize * RulesDemoUI.ChoiceOffset;
        float size = CellSize * RulesDemoUI.ChoiceRatio;
        RulesDemoUI.Actor("Left choice", choices, new Vector2(-offset, 0), Green, size, Dir.W);
        RulesDemoUI.Actor("Right choice", choices, new Vector2(offset, 0), Green, size, Dir.E);
        RulesDemoUI.Actor("Down choice", choices, new Vector2(0, -offset), Green, size, Dir.S);
        selection = RulesDemoUI.Ring("Selected direction", choices, new Vector2(0, -offset), RulesDemoUI.Gold, size * 1.25f).rectTransform;
        cursor = RulesDemoUI.Cursor("Direction cursor", root, new Vector2(170, -70));
        // the keys: W A S D left of the board, the arrow keys right of it; down lights up as the demo picks down
        const float key = 44f, side = 215f + (450f - 215f) / 2f; // halfway between the board's edge and the demo's
        arrowKeys = KeysPicture.Make(root, new Vector2(side, 0), true, key, RulesDemoUI.TileFill, RulesDemoUI.Path, Green, font);
        letterKeys = KeysPicture.Make(root, new Vector2(-side, 0), false, key, RulesDemoUI.TileFill, RulesDemoUI.Path, Green, font);
    }
    KeysPicture.Cluster arrowKeys, letterKeys;

    // the picked way's keys while the demo picks it (the yellow of the selection ring), the rest as squares; every frame,
    // so the keys follow a theme change too
    void LightKeys(Dir? way)
    {
        foreach (var c in new[] { arrowKeys, letterKeys })
        {
            if (c == null) continue;
            foreach (var kv in c.keys) kv.Value.color = kv.Key == way ? RulesDemoUI.Gold : RulesDemoUI.TileFill;
            foreach (var g in c.marks.Values) g.color = RulesDemoUI.Path;
            c.body.color = kind == RouteKind.Doors ? RulesDemoUI.Red : Green; // the demo's object
        }
    }

    void BuildBridge(RectTransform root)
    {
        RulesDemoUI.EndLine("Red start line", root, new Vector2(-CellSize * 1.5f, 0), new Vector2(-Outside, 0),
            RulesDemoUI.Red, CellSize, RulesDemoUI.ObjectRatio);
        RulesDemoUI.EndLine("Red goal line", root, new Vector2(CellSize * 1.5f, 0), new Vector2(Outside, 0),
            RulesDemoUI.Red, CellSize, RulesDemoUI.RingRatio);
        RulesDemoUI.EndLine("Blue start line", root, new Vector2(0, -CellSize * 1.5f), new Vector2(0, -Outside),
            RulesDemoUI.Blue, CellSize, RulesDemoUI.ObjectRatio);
        RulesDemoUI.EndLine("Blue goal line", root, new Vector2(0, CellSize * 1.5f), new Vector2(0, Outside),
            RulesDemoUI.Blue, CellSize, RulesDemoUI.RingRatio);
        Grid(root, "Bridge board", Vector2.zero, CellSize);
        RulesDemoUI.Tile("Bridge", root, Vector2.zero, TileType.Bridge, CellSize - 2);
        RulesDemoUI.Tile("Left path", root, new Vector2(-CellSize, 0), TileType.StraightH, CellSize - 2);
        RulesDemoUI.Tile("Right path", root, new Vector2(CellSize, 0), TileType.StraightH, CellSize - 2);
        RulesDemoUI.Tile("Lower path", root, new Vector2(0, -CellSize), TileType.StraightV, CellSize - 2);
        RulesDemoUI.Tile("Upper path", root, new Vector2(0, CellSize), TileType.StraightV, CellSize - 2);
        RulesDemoUI.Ring("Red destination", root, new Vector2(Outside, 0), RulesDemoUI.Red, CellSize * RulesDemoUI.RingRatio);
        RulesDemoUI.Ring("Blue destination", root, new Vector2(0, Outside), RulesDemoUI.Blue, CellSize * RulesDemoUI.RingRatio);
        actor = RulesDemoUI.Actor("Horizontal object", root, new Vector2(-Outside, 0), RulesDemoUI.Red, CellSize * RulesDemoUI.ObjectRatio, Dir.E);
        secondActor = RulesDemoUI.Actor("Vertical object", root, new Vector2(0, -Outside), RulesDemoUI.Blue, CellSize * RulesDemoUI.ObjectRatio, Dir.N);
        actorVisibility = actor.gameObject.AddComponent<CanvasGroup>();
        secondVisibility = secondActor.gameObject.AddComponent<CanvasGroup>();
    }

    void BuildDoors(RectTransform root)
    {
        RulesDemoUI.Box("Entry board panel", root, new Vector2(-230, 0), new Vector2(420, 382), RulesDemoUI.Panel);
        RulesDemoUI.Box("Exit board panel", root, new Vector2(230, 0), new Vector2(420, 382), RulesDemoUI.Panel);
        RulesDemoUI.EndLine("Start line", root, new Vector2(-230 - DoorCellSize * 1.5f, 0), new Vector2(-DoorOutside, 0),
            RulesDemoUI.Red, DoorCellSize, RulesDemoUI.ObjectRatio);
        RulesDemoUI.EndLine("Goal line", root, new Vector2(230 + DoorCellSize * 1.5f, 0), new Vector2(DoorOutside, 0),
            RulesDemoUI.Red, DoorCellSize, RulesDemoUI.RingRatio);
        Grid(root, "Entry board", new Vector2(-230, 0), DoorCellSize);
        Grid(root, "Exit board", new Vector2(230, 0), DoorCellSize);
        for (int column = -1; column <= 1; column++)
        {
            RulesDemoUI.Tile("Entry route", root, new Vector2(-230 + column * DoorCellSize, 0), TileType.StraightH, DoorCellSize - 2);
            RulesDemoUI.Tile("Exit route", root, new Vector2(230 + column * DoorCellSize, 0), TileType.StraightH, DoorCellSize - 2);
        }
        BuildDoor(root, new Vector2(-189, 0), "Entry door");
        BuildDoor(root, new Vector2(189, 0), "Exit door");
        RulesDemoUI.Ring("Destination", root, new Vector2(DoorOutside, 0), RulesDemoUI.Red, DoorCellSize * RulesDemoUI.RingRatio);
        actor = RulesDemoUI.Actor("Teleporting object", root, new Vector2(-DoorOutside, 0), RulesDemoUI.Red, DoorCellSize * RulesDemoUI.ObjectRatio, Dir.E);
        actorVisibility = actor.gameObject.AddComponent<CanvasGroup>();
        choices = RulesDemoUI.Group("Door direction choices", root, new Vector2(189, 0), new Vector2(120, 50));
        float offset = DoorCellSize * RulesDemoUI.ChoiceOffset;
        float size = DoorCellSize * RulesDemoUI.ChoiceRatio;
        RulesDemoUI.Actor("Left choice", choices, new Vector2(-offset, 0), RulesDemoUI.Red, size, Dir.W);
        RulesDemoUI.Actor("Right choice", choices, new Vector2(offset, 0), RulesDemoUI.Red, size, Dir.E);
        selection = RulesDemoUI.Ring("Chosen door direction", choices, new Vector2(offset, 0), RulesDemoUI.Gold, size * 1.25f).rectTransform;
        cursor = RulesDemoUI.Cursor("Door choice cursor", root, new Vector2(320, -100));
    }

    void BuildDoor(RectTransform root, Vector2 position, string name)
    {
        RulesDemoUI.Box(name + " edge", root, position, new Vector2(DoorCellSize * .1f, DoorCellSize * .7f), RulesDemoUI.DoorFill);
        var badge = RulesDemoUI.Box(name + " badge", root, position, Vector2.one * DoorCellSize * .3f, RulesDemoUI.DoorFill);
        DoorSymbols.Add(badge.rectTransform, "A", UIPalette.Current.DoorSymbol); // the door pair's symbol, as on the board
    }

    void Render(float elapsed)
    {
        if (actor == null) return;
        switch (kind)
        {
            case RouteKind.Junction:
                RenderJunction(elapsed);
                break;
            case RouteKind.Bridge:
                RenderBridge(elapsed);
                break;
            case RouteKind.Doors:
                RenderDoors(elapsed);
                break;
        }
    }

    void RenderJunction(float elapsed)
    {
        // the pick (the ring, the pressed cursor, the lit keys) holds 1.6 s, so it reads
        float time = Mathf.Repeat(elapsed, 8.9f);
        bool choosing = time >= 2.5f && time < 5.7f;
        bool selected = time >= 4.1f && time < 5.7f;
        choices.gameObject.SetActive(choosing);
        selection.gameObject.SetActive(selected);
        junctionFill.color = choosing ? ChoiceFill : time >= 5.7f ? RulesDemoUI.UsedFill : RulesDemoUI.TileFill;
        cursor.gameObject.SetActive(choosing);
        cursor.anchoredPosition = Vector2.Lerp(new Vector2(170, -70),
            new Vector2(12, CellSize * (1f - RulesDemoUI.ChoiceOffset) - 14), Step(time, 2.8f, 4.1f));
        RulesDemoUI.Press(cursor, selected);
        LightKeys(selected ? Dir.S : null);
        actorVisibility.alpha = time < 7.8f ? 1f : 0f;
        RulesDemoUI.Face(actor, Dir.S);
        actor.anchoredPosition = time < 5.7f
            ? Vector2.Lerp(new Vector2(0, Outside), new Vector2(0, CellSize), Step(time, .8f, 2.5f))
            : Vector2.Lerp(new Vector2(0, CellSize), new Vector2(0, -Outside), Step(time, 5.7f, 7.7f));
    }

    void RenderBridge(float elapsed)
    {
        float time = Mathf.Repeat(elapsed, 7f);
        actor.anchoredPosition = Vector2.Lerp(new Vector2(-Outside, 0), new Vector2(Outside, 0), Step(time, .8f, 4.1f));
        secondActor.anchoredPosition = Vector2.Lerp(new Vector2(0, -Outside), new Vector2(0, Outside), Step(time, 1.8f, 5.1f));
        actorVisibility.alpha = time < 4.4f ? 1f : 0f;
        secondVisibility.alpha = time < 5.4f ? 1f : 0f;
    }

    void RenderDoors(float elapsed)
    {
        // the pick holds 1.6 s, as the junction demo's
        float time = Mathf.Repeat(elapsed, 10.9f);
        bool choosing = time >= 4.2f && time < 7.4f;
        bool selected = time >= 5.8f && time < 7.4f;
        choices.gameObject.SetActive(choosing);
        selection.gameObject.SetActive(selected);
        cursor.gameObject.SetActive(choosing);
        cursor.anchoredPosition = Vector2.Lerp(new Vector2(320, -100),
            new Vector2(189 + DoorCellSize * RulesDemoUI.ChoiceOffset + 12, -12), Step(time, 4.4f, 5.8f));
        RulesDemoUI.Press(cursor, selected);
        LightKeys(selected ? Dir.E : null);
        actorVisibility.alpha = time < 3.1f || time >= 4.2f && time < 9.5f ? 1f : 0f;
        actor.anchoredPosition = time < 4.2f
            ? Vector2.Lerp(new Vector2(-DoorOutside, 0), new Vector2(-189, 0), Step(time, .8f, 3.1f))
            : Vector2.Lerp(new Vector2(189, 0), new Vector2(DoorOutside, 0), Step(time, 7.4f, 9.3f));
        RulesDemoUI.Face(actor, time >= 4.2f && time < 7.4f ? Dir.N : Dir.E);
    }

    static float Step(float time, float from, float to)
    {
        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, time));
    }
}
