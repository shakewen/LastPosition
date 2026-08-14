/*
 * 从正式静态阻挡层采样一次网格，并向敌人提供下一个路径点。
 */
using System.Collections.Generic;
using UnityEngine;

public sealed class StaticAStarNavigation : MonoBehaviour, IEnemyNavigation
{
    [Header("网格左下角")]
    [SerializeField] private Vector2 gridOrigin = new Vector2(-9f, -6f);

    [Header("网格单元数量")]
    [SerializeField] private Vector2Int gridSize = new Vector2Int(18, 12);

    [Header("单元尺寸")]
    [SerializeField, Min(0.1f)] private float cellSize = 1f;

    [Header("正式静态遮挡层")]
    [SerializeField] private LayerMask navigationObstacleMask;

    private StaticNavigationGrid grid;

    private void Reset()
    {
        navigationObstacleMask = LayerMask.GetMask("NavigationObstacle");
    }

    private void Awake()
    {
        Rebuild();
    }

    public void Rebuild()
    {
        Vector2Int validSize = new Vector2Int(Mathf.Max(1, gridSize.x), Mathf.Max(1, gridSize.y));
        float validCellSize = Mathf.Max(0.1f, cellSize);
        grid = StaticNavigationGrid.Create(
            gridOrigin,
            validSize,
            validCellSize,
            SampleBlockedCells(validSize, validCellSize));
    }

    public bool IsCellBlocked(Vector2Int cell)
    {
        EnsureGrid();
        return grid.IsCellBlocked(cell);
    }

    public bool TryGetNextWaypoint(
        Vector2 currentPosition,
        Vector2 destination,
        float clearanceRadius,
        out Vector2 waypoint)
    {
        EnsureGrid();
        return StaticAStarSolver.TryGetNextWaypoint(
            grid,
            currentPosition,
            destination,
            clearanceRadius,
            out waypoint);
    }

    private List<Vector2Int> SampleBlockedCells(Vector2Int validSize, float validCellSize)
    {
        List<Vector2Int> blockedCells = new List<Vector2Int>();
        Vector2 sampleSize = Vector2.one * Mathf.Max(0.01f, validCellSize * 0.99f);
        for (int y = 0; y < validSize.y; y++)
        {
            for (int x = 0; x < validSize.x; x++)
            {
                Vector2Int cell = new Vector2Int(x, y);
                Vector2 cellCenter = gridOrigin + new Vector2(
                    (cell.x + 0.5f) * validCellSize,
                    (cell.y + 0.5f) * validCellSize);
                if (Physics2D.OverlapBox(cellCenter, sampleSize, 0f, navigationObstacleMask) != null)
                {
                    blockedCells.Add(cell);
                }
            }
        }

        return blockedCells;
    }

    private void EnsureGrid()
    {
        if (grid == null)
        {
            Rebuild();
        }
    }
}
