using System;
using System.Collections.Generic;

//도달 가능한 배정을 최대한 채운 뒤, 최장 거리와 전체 거리 합 순으로 최소화한다.
public static class MonsterFormationAssignment
{
    public static int[] Solve(float[,] distances)
    {
        int rows = distances.GetLength(0);
        int columns = distances.GetLength(1);
        List<float> limits = new List<float>();
        for (int i = 0; i < rows; i++)
            for (int j = 0; j < columns; j++)
                if (!float.IsInfinity(distances[i, j])) limits.Add(distances[i, j]);
        limits.Sort();
        int[] empty = new int[rows];
        Array.Fill(empty, -1);
        if (limits.Count == 0) return empty;

        int required = MatchCount(distances, limits[limits.Count - 1]);
        int low = 0, high = limits.Count - 1;
        while (low < high)
        {
            int middle = low + (high - low) / 2;
            if (MatchCount(distances, limits[middle]) == required) high = middle;
            else low = middle + 1;
        }
        return MinimizeTotal(distances, limits[low]);
    }

    private static int MatchCount(float[,] distances, float limit)
    {
        int[] owners = new int[distances.GetLength(1)];
        Array.Fill(owners, -1);
        bool[] visited = new bool[owners.Length];
        int count = 0;
        for (int i = 0; i < distances.GetLength(0); i++)
        {
            Array.Clear(visited, 0, visited.Length);
            if (Augment(i, distances, limit, owners, visited)) count++;
        }
        return count;
    }

    private static bool Augment(int row, float[,] distances, float limit, int[] owners, bool[] visited)
    {
        for (int column = 0; column < owners.Length; column++)
        {
            if (visited[column] || distances[row, column] > limit) continue;
            visited[column] = true;
            if (owners[column] >= 0 && !Augment(owners[column], distances, limit, owners, visited)) continue;
            owners[column] = row;
            return true;
        }
        return false;
    }

    //Hungarian 알고리즘. 미배정용 열을 더하고 배정 인원을 거리 합보다 우선한다.
    private static int[] MinimizeTotal(float[,] distances, float limit)
    {
        int rows = distances.GetLength(0), realColumns = distances.GetLength(1);
        int columns = realColumns + rows;
        double unmatched = (rows + 1d) * (limit + 1d);
        double[] rowPotential = new double[rows + 1], columnPotential = new double[columns + 1];
        int[] owners = new int[columns + 1], previous = new int[columns + 1];
        double[] minimum = new double[columns + 1];
        bool[] used = new bool[columns + 1];
        for (int row = 1; row <= rows; row++)
        {
            owners[0] = row;
            Array.Fill(minimum, double.PositiveInfinity);
            Array.Clear(used, 0, used.Length);
            int column = 0;
            do
            {
                used[column] = true;
                int currentRow = owners[column], next = 0;
                double delta = double.PositiveInfinity;
                for (int j = 1; j <= columns; j++)
                {
                    if (used[j]) continue;
                    double cost = unmatched;
                    if (j <= realColumns)
                        cost = distances[currentRow - 1, j - 1] <= limit
                            ? distances[currentRow - 1, j - 1] : unmatched * 2d;
                    double reduced = cost - rowPotential[currentRow] - columnPotential[j];
                    if (reduced < minimum[j]) { minimum[j] = reduced; previous[j] = column; }
                    if (minimum[j] < delta) { delta = minimum[j]; next = j; }
                }
                for (int j = 0; j <= columns; j++)
                {
                    if (used[j]) { rowPotential[owners[j]] += delta; columnPotential[j] -= delta; }
                    else minimum[j] -= delta;
                }
                column = next;
            }
            while (owners[column] != 0);
            do
            {
                int next = previous[column];
                owners[column] = owners[next];
                column = next;
            }
            while (column != 0);
        }
        int[] result = new int[rows];
        Array.Fill(result, -1);
        for (int j = 1; j <= realColumns; j++)
            if (owners[j] > 0 && distances[owners[j] - 1, j - 1] <= limit)
                result[owners[j] - 1] = j - 1;
        return result;
    }
}
