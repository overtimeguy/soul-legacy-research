using System;

static void Require(bool test, string message)
{
    if (!test) throw new InvalidOperationException(message);
}

// Lexicographic order: fewest omissions, shortest longest path, smallest sum.
static (int Missing, float Longest, float Total) Score(float[,] d, int a, int b)
{
    float x = a < 0 ? 0 : d[0, a];
    float y = b < 0 ? 0 : d[1, b];
    return ((a < 0 ? 1 : 0) + (b < 0 ? 1 : 0), Math.Max(x, y), x + y);
}

static bool Valid(float[,] d, int a, int b) =>
    a >= -1 && a < 2 && b >= -1 && b < 2 &&
    (a < 0 || float.IsFinite(d[0, a])) &&
    (b < 0 || float.IsFinite(d[1, b])) &&
    (a < 0 || a != b);

static void Check(float[,] d)
{
    var best = Score(d, -1, -1);
    // Exhaustively enumerate every feasible allocation including no assignment.
    for (int a = -1; a < 2; a++)
    for (int b = -1; b < 2; b++)
    {
        if (!Valid(d, a, b)) continue;
        var candidate = Score(d, a, b);
        if (candidate.CompareTo(best) < 0) best = candidate;
    }
    var r = MonsterFormationAssignment.Solve(d);
    Require(r.Length == 2 && Valid(d, r[0], r[1]) && Score(d, r[0], r[1]) == best,
        $"Incorrect result for [{d[0,0]}, {d[0,1]} / {d[1,0]}, {d[1,1]}]");
}

var example = MonsterFormationAssignment.Solve(new float[,] { {1, 4}, {4, 6} });
Require(example[0] == 1 && example[1] == 0, "Table 2");
Console.WriteLine("Table 2: A -> slot 2, B -> slot 1. Longest = 4, total = 8.");

const float inf = float.PositiveInfinity;
float[] values = { 1, 4, 6, inf };
int cases = 0;
foreach (float a in values)
foreach (float b in values)
foreach (float c in values)
foreach (float d in values)
{
    Check(new float[,] { {a, b}, {c, d} });
    cases++;
}
Require(cases == 256, "Input count");
Console.WriteLine($"Assignment: {cases}/256 passed.");

Require(AttackOrder.Select(new float[] {4, 5}, 0, 2) == 1, "Alternate");
Require(AttackOrder.Select(new float[] {1, 5}, 0, 2) == 0, "Repeat if closer");
Require(AttackOrder.Select(new float[] {3, 3}, -1, 2) == 0, "Stable tie");
Require(AttackOrder.Select(new float[] {inf, inf}, -1, 2) == -1, "Unreachable");
Console.WriteLine("Attack order: 4/4 passed.");
