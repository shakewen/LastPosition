/*
 * 在正式静态网格上计算四方向路径，不读取 Unity 场景或动态实体。
 */
using System.Collections.Generic;
using UnityEngine;

public static class StaticAStarSolver
{
    private static readonly Vector2Int[] Directions =
    {
        Vector2Int.right,
        Vector2Int.up,
        Vector2Int.left,
        Vector2Int.down
    };

    public static IReadOnlyList<Vector2Int> FindPath(
        StaticNavigationGrid grid,
        Vector2Int start,
        Vector2Int destination)
    {
        return FindPath(grid, start, destination, 0f);
    }

    public static bool TryGetNextWaypoint(
        StaticNavigationGrid grid,
        Vector2 currentPosition,
        Vector2 destination,
        float clearanceRadius,
        out Vector2 waypoint)
    {
        waypoint = Vector2.zero;
        if (grid == null || clearanceRadius < 0f)
        {
            return false;
        }

        Vector2Int start = grid.WorldToCell(currentPosition);
        Vector2Int destinationCell = grid.WorldToCell(destination);
        IReadOnlyList<Vector2Int> path = FindPath(grid, start, destinationCell, clearanceRadius);
        if (path.Count == 0)
        {
            return false;
        }

        waypoint = path.Count == 1 ? destination : grid.CellToWorldCenter(path[1]);
        return true;
    }

    private static IReadOnlyList<Vector2Int> FindPath(
        StaticNavigationGrid grid,
        Vector2Int start,
        Vector2Int destination,
        float clearanceRadius)
    {
        if (grid == null || grid.IsCellBlocked(start, clearanceRadius) || grid.IsCellBlocked(destination, clearanceRadius))
        {
            return new Vector2Int[0];
        }

        List<Vector2Int> openCells = new List<Vector2Int> { start };
        HashSet<Vector2Int> closedCells = new HashSet<Vector2Int>();
        Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>();
        Dictionary<Vector2Int, int> costs = new Dictionary<Vector2Int, int> { { start, 0 } };

        while (openCells.Count > 0)
        {
            Vector2Int current = RemoveBestCell(openCells, costs, destination);
            if (current == destination)
            {
                return BuildPath(cameFrom, current);
            }

            closedCells.Add(current);
            int nextCost = costs[current] + 1;
            for (int index = 0; index < Directions.Length; index++)
            {
                Vector2Int neighbor = current + Directions[index];
                if (grid.IsCellBlocked(neighbor, clearanceRadius) || closedCells.Contains(neighbor))
                {
                    continue;
                }

                if (costs.TryGetValue(neighbor, out int knownCost) && knownCost <= nextCost)
                {
                    continue;
                }

                cameFrom[neighbor] = current;
                costs[neighbor] = nextCost;
                if (!openCells.Contains(neighbor))
                {
                    openCells.Add(neighbor);
                }
            }
        }

        return new Vector2Int[0];
    }

    private static Vector2Int RemoveBestCell(
        List<Vector2Int> openCells,
        Dictionary<Vector2Int, int> costs,
        Vector2Int destination)
    {
        int bestIndex = 0;
        int bestScore = GetScore(openCells[0], costs, destination);
        for (int index = 1; index < openCells.Count; index++)
        {
            int score = GetScore(openCells[index], costs, destination);
            if (score < bestScore)
            {
                bestIndex = index;
                bestScore = score;
            }
        }

        Vector2Int bestCell = openCells[bestIndex];
        openCells.RemoveAt(bestIndex);
        return bestCell;
    }

    private static int GetScore(Vector2Int cell, Dictionary<Vector2Int, int> costs, Vector2Int destination)
    {
        return costs[cell] + Mathf.Abs(cell.x - destination.x) + Mathf.Abs(cell.y - destination.y);
    }

    private static IReadOnlyList<Vector2Int> BuildPath(
        Dictionary<Vector2Int, Vector2Int> cameFrom,
        Vector2Int destination)
    {
        List<Vector2Int> path = new List<Vector2Int> { destination };
        Vector2Int current = destination;
        while (cameFrom.TryGetValue(current, out Vector2Int previous))
        {
            path.Add(previous);
            current = previous;
        }

        path.Reverse();
        return path;
    }
}
