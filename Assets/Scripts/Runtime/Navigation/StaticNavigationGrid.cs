/*
 * 保存正式静态导航网格的不可变尺寸、原点、单元尺寸和阻挡数据。
 */
using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class StaticNavigationGrid
{
    private readonly HashSet<Vector2Int> blockedCells;

    private StaticNavigationGrid(Vector2 origin, Vector2Int size, float cellSize, HashSet<Vector2Int> blockedCells)
    {
        Origin = origin;
        Size = size;
        CellSize = cellSize;
        this.blockedCells = blockedCells;
    }

    public Vector2 Origin { get; }
    public Vector2Int Size { get; }
    public float CellSize { get; }

    public static StaticNavigationGrid Create(
        Vector2 origin,
        Vector2Int size,
        float cellSize,
        IEnumerable<Vector2Int> blockedCells)
    {
        if (size.x < 1 || size.y < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(size));
        }

        if (cellSize <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(cellSize));
        }

        HashSet<Vector2Int> validBlockedCells = new HashSet<Vector2Int>();
        if (blockedCells != null)
        {
            foreach (Vector2Int cell in blockedCells)
            {
                if (cell.x >= 0 && cell.x < size.x && cell.y >= 0 && cell.y < size.y)
                {
                    validBlockedCells.Add(cell);
                }
            }
        }

        return new StaticNavigationGrid(origin, size, cellSize, validBlockedCells);
    }

    public bool IsInside(Vector2Int cell)
    {
        return cell.x >= 0 && cell.x < Size.x && cell.y >= 0 && cell.y < Size.y;
    }

    public bool IsCellBlocked(Vector2Int cell)
    {
        return !IsInside(cell) || blockedCells.Contains(cell);
    }

    public bool IsCellBlocked(Vector2Int cell, float clearanceRadius)
    {
        if (IsCellBlocked(cell))
        {
            return true;
        }

        float radius = Mathf.Max(0f, clearanceRadius);
        if (radius <= Mathf.Epsilon)
        {
            return false;
        }

        int searchDistance = Mathf.CeilToInt(radius / CellSize + 0.5f);
        for (int offsetY = -searchDistance; offsetY <= searchDistance; offsetY++)
        {
            for (int offsetX = -searchDistance; offsetX <= searchDistance; offsetX++)
            {
                if (offsetX == 0 && offsetY == 0)
                {
                    continue;
                }

                Vector2Int nearbyCell = cell + new Vector2Int(offsetX, offsetY);
                if (!blockedCells.Contains(nearbyCell))
                {
                    continue;
                }

                float horizontalGap = Mathf.Max(0f, (Mathf.Abs(offsetX) - 0.5f) * CellSize);
                float verticalGap = Mathf.Max(0f, (Mathf.Abs(offsetY) - 0.5f) * CellSize);
                if (horizontalGap * horizontalGap + verticalGap * verticalGap <= radius * radius)
                {
                    return true;
                }
            }
        }

        return false;
    }

    public Vector2Int WorldToCell(Vector2 worldPosition)
    {
        return new Vector2Int(
            Mathf.FloorToInt((worldPosition.x - Origin.x) / CellSize),
            Mathf.FloorToInt((worldPosition.y - Origin.y) / CellSize));
    }

    public Vector2 CellToWorldCenter(Vector2Int cell)
    {
        return Origin + new Vector2((cell.x + 0.5f) * CellSize, (cell.y + 0.5f) * CellSize);
    }
}
