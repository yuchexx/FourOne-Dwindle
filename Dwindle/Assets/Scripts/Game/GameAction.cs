using UnityEngine;

// what the player did
public enum GameActionKind { SelectTile, PlaceTile, TakeBack, ChooseDirection, Undo, ClickDoor, Restart, LevelEnd, Delivered, Hint, Redo }

// a player action, reported by GameManager.ActionDone once it has taken effect in the game.
// for the tutorial: TutorialController waits on these, so a click that missed (and changed nothing) never counts.
// for analytics: Restart, LevelEnd, Delivered, Hint and what each Undo took back
public struct GameAction
{
    public GameActionKind kind;
    public TileType? tile;    // SelectTile: the selection after the click (null = deselected); PlaceTile, TakeBack: the tile
    public int board;         // PlaceTile, TakeBack: the board, and the square in that board's own coordinates
    public Vector2Int square; //   (the same coordinates as Levels.cs)
    public string objectName; // ChooseDirection: who chose, e.g. "Red"
    public Dir direction;     // ChooseDirection: the way it faces now
    public string door;       // ClickDoor: the door's letter
    public GameActionKind undid; // Undo: what it took back (PlaceTile or TakeBack, or ChooseDirection: back to an arrow question, the tile stays), with its tile, board and square above. Redo: what it put back
    public int score;         // Restart, LevelEnd, Delivered: the score at that point
    public int stars;         // LevelEnd: 0 to 3
    public int tilesUsed;     // Restart, LevelEnd: tiles placed and kept so far (placements minus take-backs and undos)
    public int delivered;     // Restart, LevelEnd: objects delivered
    public string reason;     // LevelEnd: why it ended, e.g. "Every object was delivered!" or "You ended the level."
    public Arrival[] arrivals; // Delivered: everyone the last placement delivered (2 or more = together, which earns a +)
    public int hintStage;     // Hint: the stage now shown (1-3); LevelEnd: the highest stage used (0 = no hints)
    public int answerStep;    // Hint: on the answer, how many of its presses have played a step
    public bool purple;       // LevelEnd: 3 stars without the answer hint
}

// one object delivered, and the tile its delivery broke
public struct Arrival
{
    public string objectName;
    public int doors;         // doors it went through on the way
    public DoorPass[] doorsUsed; // each of them, in order
    public bool broke;        // a tile broke (false when none of its path was left)
    public int board;         // the broken tile's board and square
    public Vector2Int square;
    public TileType brokenTile;
    public string neededBy;   // an object still waiting that needed that tile, e.g. "Green"; null when nobody did
}

// one trip through a door: in at one end, out at its partner (both ends share the letter). an end is a square and the
// edge of it the door sits on, in that board's own coordinates (as in Levels.cs: Door(l, "A", board, x, y, Dir.side))
public struct DoorPass
{
    public string door;       // its letter, e.g. "A"
    public int inBoard;       // the end it went in
    public Vector2Int inSquare;
    public Dir inSide;
    public int outBoard;      // the end it came out
    public Vector2Int outSquare;
    public Dir outSide;
}
