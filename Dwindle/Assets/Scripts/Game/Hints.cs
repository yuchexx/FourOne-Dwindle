using System.Linq;

// the level's hints: each press plays the answer's next step; purple stars stay under a quarter of its steps (Stage 2 = the answer)
public class Hints
{
    public const int Stages = 2;
    public int Stage { get; set; }    // 0 = none used yet
    public int Presses { get; set; }  // the answer's presses that did a step (not counting ones that only showed it again)
    public int Limit { get; set; }    // the most presses that keep the purple stars
    public bool PurpleLost => Stage >= Stages && Presses > Limit;

    public void Clear() { Stage = 0; Presses = 0; }

    // under a quarter of the answer's steps (its tiles and the arrows it picks): 4 steps -> 0, 8 -> 1, 13 -> 3
    public static int LimitFor(LevelData l)
    {
        var s = l.solution;
        if (s == null) return 0;
        int steps = l.bestTiles + s.families[s.answerFamily].roads.Sum(r => r.choices?.Length ?? 0);
        return System.Math.Max(0, (steps - 1) / 4);
    }
}
