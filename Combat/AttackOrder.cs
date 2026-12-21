using System;

// Scoring step extracted from MonsterFormation.GrantPermit.
// Only pass candidates that are eligible to start a main attack.
// The array index identifies the same actor throughout the decision.
public static class AttackOrder
{
    public static int Select(float[] approachDistances, int previousAttacker, float spacing)
    {
        if (spacing < 0 || float.IsNaN(spacing) || float.IsInfinity(spacing))
            throw new ArgumentOutOfRangeException(nameof(spacing));

        int winner = -1;
        float best = float.PositiveInfinity;
        for (int i = 0; i < approachDistances.Length; i++)
        {
            float length = approachDistances[i];
            if (length < 0 || float.IsNaN(length) || float.IsInfinity(length))
                continue;
            float recovery = i == previousAttacker ? spacing : 0f;
            float cost = length + recovery;
            if (cost >= best) continue;
            best = cost;
            winner = i;
        }
        return winner;
    }
}
