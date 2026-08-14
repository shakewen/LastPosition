// 引入泛型集合类型以维护开放列表和路径结果。
/*
 * 只采样 Obstacle 层，建立固定网格并提供四向 A* 寻路。
 */
using System.Collections.Generic;
// 引入 Unity 二维坐标和物理类型。
using UnityEngine;

// 按 Obstacle 层构建固定网格并提供静态 A* 路径。
public sealed class StaticGridPathfinder : MonoBehaviour
{
    // 配置网格左下角的世界坐标。
    [Header("网格左下角")]
    [SerializeField] private Vector2 gridOrigin = new Vector2(-10f, -6f);
    // 配置网格横纵单元数。
    [Header("网格单元数量")]
    [SerializeField] private Vector2Int gridSize = new Vector2Int(20, 12);
    // 配置每个正方形单元的世界尺寸。
    [Header("单元尺寸")]
    [SerializeField] private float cellSize = 1f;

    // 记录每个网格单元是否被 Obstacle 层占据。
    private bool[] blockedCells;

    // 场景加载时建立一次静态网格。
    private void Awake()
    {
        // 采样当前场景中的静态路障。
        Rebuild();
    }

    // 重新采样 Obstacle 层以反映永久路障变化。
    public void Rebuild()
    {
        // 确保网格至少包含一个单元。
        gridSize.x = Mathf.Max(1, gridSize.x);
        // 确保网格至少包含一个单元。
        gridSize.y = Mathf.Max(1, gridSize.y);
        // 确保单元尺寸为正数。
        cellSize = Mathf.Max(Mathf.Epsilon, cellSize);
        // 创建与网格单元一一对应的阻塞表。
        blockedCells = new bool[gridSize.x * gridSize.y];
        // 获取路障层索引。
        int obstacleLayer = LayerMask.NameToLayer("Obstacle");
        // 在项目缺少该层时保留空网格。
        if (obstacleLayer < 0)
        {
            // 结束本次重建。
            return;
        }

        // 构建只查询路障层的碰撞掩码。
        int obstacleMask = 1 << obstacleLayer;
        // 使用略小于单元的采样框以避免边界相切误判。
        Vector2 sampleSize = Vector2.one * (cellSize * 0.99f);
        // 遍历所有网格行。
        for (int y = 0; y < gridSize.y; y++)
        {
            // 遍历当前行的所有网格列。
            for (int x = 0; x < gridSize.x; x++)
            {
                // 将当前网格坐标转换为一维索引。
                int index = ToIndex(x, y);
                // 仅根据 Obstacle 层的碰撞体决定该单元是否阻塞。
                blockedCells[index] = Physics2D.OverlapBox(GetCellCenter(x, y), sampleSize, 0f, obstacleMask) != null;
            }
        }
    }

    // 返回从起点到终点的四向静态 A* 路径。
    public List<Vector2> FindPath(Vector2 start, Vector2 destination)
    {
        // 使用零身体半径保持已有调用方的原始格子寻路行为。
        return FindPath(start, destination, 0f);
    }

    // 返回为指定圆形身体半径预留净空的四向静态 A* 路径。
    public List<Vector2> FindPath(Vector2 start, Vector2 destination, float clearanceRadius)
    {
        // 在网格尚未建立时先建立静态网格。
        if (blockedCells == null)
        {
            // 采样当前场景中的静态路障。
            Rebuild();
        }

        // 将世界起点转换为网格坐标。
        Vector2Int startCell = WorldToCell(start);
        // 将世界终点转换为网格坐标。
        Vector2Int destinationCell = WorldToCell(destination);
        // 忽略负的调用方半径。
        float radius = Mathf.Max(0f, clearanceRadius);
        // 拒绝网格外或被路障占据的起点和终点。
        if (!IsWalkable(startCell, radius) || !IsWalkable(destinationCell, radius))
        {
            // 返回空路径表示无法到达。
            return new List<Vector2>();
        }

        // 将起点转换为内部索引。
        int startIndex = ToIndex(startCell.x, startCell.y);
        // 将终点转换为内部索引。
        int destinationIndex = ToIndex(destinationCell.x, destinationCell.y);
        // 初始化待搜索节点列表。
        List<int> openNodes = new List<int> { startIndex };
        // 初始化节点是否仍在开放列表中的标记。
        bool[] isOpen = new bool[blockedCells.Length];
        // 标记起点已进入开放列表。
        isOpen[startIndex] = true;
        // 初始化已完成搜索节点的标记。
        bool[] isClosed = new bool[blockedCells.Length];
        // 初始化每个节点的累计移动代价。
        int[] costs = new int[blockedCells.Length];
        // 初始化每个节点的父节点索引。
        int[] parents = new int[blockedCells.Length];
        // 初始化全部父节点为空。
        for (int index = 0; index < parents.Length; index++)
        {
            // 用负值表示尚未设置父节点。
            parents[index] = -1;
            // 用最大值表示尚未到达该节点。
            costs[index] = int.MaxValue;
        }

        // 设置起点的累计移动代价。
        costs[startIndex] = 0;
        // 在仍有候选节点时持续搜索。
        while (openNodes.Count > 0)
        {
            // 选择总代价最小的候选节点。
            int currentIndex = TakeBestOpenNode(openNodes, costs, destinationCell);
            // 标记当前节点已离开开放列表。
            isOpen[currentIndex] = false;
            // 标记当前节点已完成搜索。
            isClosed[currentIndex] = true;
            // 到达终点时还原完整路径。
            if (currentIndex == destinationIndex)
            {
                // 返回从起点到终点的网格中心点序列。
                return ReconstructPath(currentIndex, parents);
            }

            // 读取当前节点的网格坐标。
            Vector2Int currentCell = ToCell(currentIndex);
            // 尝试向左移动一格。
            TryAddNeighbor(currentCell.x - 1, currentCell.y, currentIndex, openNodes, isOpen, isClosed, costs, parents, radius);
            // 尝试向右移动一格。
            TryAddNeighbor(currentCell.x + 1, currentCell.y, currentIndex, openNodes, isOpen, isClosed, costs, parents, radius);
            // 尝试向下移动一格。
            TryAddNeighbor(currentCell.x, currentCell.y - 1, currentIndex, openNodes, isOpen, isClosed, costs, parents, radius);
            // 尝试向上移动一格。
            TryAddNeighbor(currentCell.x, currentCell.y + 1, currentIndex, openNodes, isOpen, isClosed, costs, parents, radius);
        }

        // 返回空路径表示没有静态可达路线。
        return new List<Vector2>();
    }

    // 尝试将一个可通行相邻节点加入 A* 开放列表。
    private void TryAddNeighbor(int x, int y, int currentIndex, List<int> openNodes, bool[] isOpen, bool[] isClosed, int[] costs, int[] parents, float clearanceRadius)
    {
        // 拒绝网格外和静态路障占据的单元。
        if (!IsWalkable(new Vector2Int(x, y), clearanceRadius))
        {
            // 结束当前相邻节点处理。
            return;
        }

        // 将相邻单元转换为一维索引。
        int neighborIndex = ToIndex(x, y);
        // 跳过已完成搜索的节点。
        if (isClosed[neighborIndex])
        {
            // 结束当前相邻节点处理。
            return;
        }

        // 计算经过当前节点到达相邻节点的代价。
        int candidateCost = costs[currentIndex] + 1;
        // 忽略没有更低代价的旧路径。
        if (candidateCost >= costs[neighborIndex])
        {
            // 结束当前相邻节点处理。
            return;
        }

        // 更新更优路径的累计代价。
        costs[neighborIndex] = candidateCost;
        // 记录更优路径的父节点。
        parents[neighborIndex] = currentIndex;
        // 仅在节点尚未入队时加入开放列表。
        if (!isOpen[neighborIndex])
        {
            // 加入待搜索节点列表。
            openNodes.Add(neighborIndex);
            // 标记节点已在开放列表中。
            isOpen[neighborIndex] = true;
        }
    }

    // 从开放列表取出总代价最小的节点。
    private int TakeBestOpenNode(List<int> openNodes, int[] costs, Vector2Int destinationCell)
    {
        // 默认选择第一个候选节点。
        int bestListIndex = 0;
        // 读取第一个候选节点的索引。
        int bestNodeIndex = openNodes[bestListIndex];
        // 计算第一个候选节点的总代价。
        int bestScore = costs[bestNodeIndex] + GetManhattanDistance(ToCell(bestNodeIndex), destinationCell);
        // 遍历其余候选节点。
        for (int listIndex = 1; listIndex < openNodes.Count; listIndex++)
        {
            // 读取当前候选节点的索引。
            int nodeIndex = openNodes[listIndex];
            // 计算当前候选节点的总代价。
            int score = costs[nodeIndex] + GetManhattanDistance(ToCell(nodeIndex), destinationCell);
            // 保留已有节点以保证相同输入下的稳定路径。
            if (score >= bestScore)
            {
                // 继续检查下一个候选节点。
                continue;
            }

            // 记录更优候选节点所在的列表位置。
            bestListIndex = listIndex;
            // 记录更优候选节点。
            bestNodeIndex = nodeIndex;
            // 记录更优候选节点的总代价。
            bestScore = score;
        }

        // 从开放列表移除最佳节点。
        openNodes.RemoveAt(bestListIndex);
        // 返回最佳节点索引。
        return bestNodeIndex;
    }

    // 由终点沿父节点反向还原路径。
    private List<Vector2> ReconstructPath(int destinationIndex, int[] parents)
    {
        // 创建逆序存放节点的路径列表。
        List<Vector2> path = new List<Vector2>();
        // 从终点开始回溯。
        int currentIndex = destinationIndex;
        // 持续回溯直到起点前的空父节点。
        while (currentIndex >= 0)
        {
            // 将当前节点的网格中心加入路径。
            path.Add(GetCellCenter(ToCell(currentIndex).x, ToCell(currentIndex).y));
            // 移动到当前节点的父节点。
            currentIndex = parents[currentIndex];
        }

        // 将逆序节点改为起点到终点顺序。
        path.Reverse();
        // 返回完整路径。
        return path;
    }

    // 判断一个网格坐标是否位于范围内且未被静态路障占据。
    private bool IsWalkable(Vector2Int cell, float clearanceRadius = 0f)
    {
        // 拒绝网格范围外的坐标。
        if (cell.x < 0 || cell.x >= gridSize.x || cell.y < 0 || cell.y >= gridSize.y)
        {
            // 报告该单元不可通行。
            return false;
        }

        // 路障占据的单元不可通行。
        if (blockedCells[ToIndex(cell.x, cell.y)])
        {
            // 报告该单元不可通行。
            return false;
        }

        // 零半径调用方不需要额外身体净空检查。
        if (clearanceRadius <= Mathf.Epsilon)
        {
            // 报告该单元可通行。
            return true;
        }

        // 获取路障层索引。
        int obstacleLayer = LayerMask.NameToLayer("Obstacle");
        // 缺少路障层时保留空网格行为。
        if (obstacleLayer < 0)
        {
            // 报告该单元可通行。
            return true;
        }

        // 仅查询路障层，避免将玩家和敌人视为动态障碍。
        int obstacleMask = 1 << obstacleLayer;
        // 圆形身体与路障相切也视为无净空，防止贴墙行走。
        float queryRadius = clearanceRadius + 0.001f;
        // 报告该单元中心是否留有足够身体空间。
        return Physics2D.OverlapCircle(GetCellCenter(cell.x, cell.y), queryRadius, obstacleMask) == null;
    }

    // 将世界坐标转换为包含它的网格单元。
    private Vector2Int WorldToCell(Vector2 worldPosition)
    {
        // 计算世界坐标相对网格原点的偏移。
        Vector2 localPosition = worldPosition - gridOrigin;
        // 返回向下取整后的网格坐标。
        return new Vector2Int(Mathf.FloorToInt(localPosition.x / cellSize), Mathf.FloorToInt(localPosition.y / cellSize));
    }

    // 将网格坐标转换为一维数组索引。
    private int ToIndex(int x, int y)
    {
        // 按行优先规则计算索引。
        return y * gridSize.x + x;
    }

    // 将一维数组索引转换为网格坐标。
    private Vector2Int ToCell(int index)
    {
        // 返回按行优先规则还原的网格坐标。
        return new Vector2Int(index % gridSize.x, index / gridSize.x);
    }

    // 返回网格单元的世界中心坐标。
    private Vector2 GetCellCenter(int x, int y)
    {
        // 计算并返回单元中心点。
        return gridOrigin + new Vector2((x + 0.5f) * cellSize, (y + 0.5f) * cellSize);
    }

    // 计算四向网格的曼哈顿启发式距离。
    private static int GetManhattanDistance(Vector2Int from, Vector2Int to)
    {
        // 返回横纵坐标差绝对值之和。
        return Mathf.Abs(from.x - to.x) + Mathf.Abs(from.y - to.y);
    }
}
