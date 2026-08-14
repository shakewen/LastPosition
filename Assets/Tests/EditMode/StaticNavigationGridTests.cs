/*
 * 验证正式静态导航网格与 A* 求解器的最小运行时数据契约。
 */
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class StaticNavigationGridTests
{
    [Test]
    public void StaticNavigationContracts_ExposeRequiredRuntimeTypesAndMethods()
    {
        Type gridType = Type.GetType("StaticNavigationGrid, LastPosition.Runtime");
        Type solverType = Type.GetType("StaticAStarSolver, LastPosition.Runtime");
        Type navigationType = Type.GetType("StaticAStarNavigation, LastPosition.Runtime");

        Assert.That(gridType, Is.Not.Null);
        Assert.That(solverType, Is.Not.Null);
        Assert.That(navigationType, Is.Not.Null);
        Assert.That(gridType.GetMethod("Create"), Is.Not.Null);
        Assert.That(solverType.GetMethod("FindPath"), Is.Not.Null);
        Assert.That(navigationType.GetMethod("TryGetNextWaypoint"), Is.Not.Null);
    }

    [Test]
    public void FindPath_RoutesAroundSolidCover_AndNeverUsesBlockedCells()
    {
        StaticNavigationGrid grid = StaticNavigationGrid.Create(
            origin: new Vector2(0f, 0f),
            size: new Vector2Int(5, 3),
            cellSize: 1f,
            blockedCells: new[] { new Vector2Int(2, 1) });

        IReadOnlyList<Vector2Int> path = StaticAStarSolver.FindPath(
            grid,
            new Vector2Int(0, 1),
            new Vector2Int(4, 1));

        Assert.That(path.Count, Is.GreaterThan(5));
        CollectionAssert.DoesNotContain(path, new Vector2Int(2, 1));
    }

    [Test]
    public void TryGetNextWaypoint_ReturnsTheNextCellCenterAlongTheSolvedPath()
    {
        StaticNavigationGrid grid = StaticNavigationGrid.Create(
            origin: Vector2.zero,
            size: new Vector2Int(3, 1),
            cellSize: 1f,
            blockedCells: null);

        bool found = StaticAStarSolver.TryGetNextWaypoint(
            grid,
            currentPosition: new Vector2(0.5f, 0.5f),
            destination: new Vector2(2.5f, 0.5f),
            clearanceRadius: 0f,
            out Vector2 waypoint);

        Assert.That(found, Is.True);
        Assert.That(waypoint, Is.EqualTo(new Vector2(1.5f, 0.5f)));
    }

    [Test]
    public void NavigationComponent_RebuildsOnceAndReturnsTheNextStaticWaypoint()
    {
        GameObject navigationObject = new GameObject("StaticNavigationTest");
        try
        {
            StaticAStarNavigation navigation = navigationObject.AddComponent<StaticAStarNavigation>();
            navigation.Rebuild();

            bool found = navigation.TryGetNextWaypoint(
                currentPosition: new Vector2(-8.5f, -5.5f),
                destination: new Vector2(-7.5f, -5.5f),
                clearanceRadius: 0f,
                out Vector2 waypoint);

            Assert.That(found, Is.True);
            Assert.That(waypoint, Is.EqualTo(new Vector2(-7.5f, -5.5f)));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(navigationObject);
        }
    }

    [Test]
    public void NavigationComponent_ResetUsesNavigationObstacleOnly()
    {
        GameObject navigationObject = new GameObject("StaticNavigationMaskTest");
        try
        {
            Assert.That(LayerMask.NameToLayer("NavigationObstacle"), Is.GreaterThanOrEqualTo(0));
            StaticAStarNavigation navigation = navigationObject.AddComponent<StaticAStarNavigation>();
            MethodInfo reset = typeof(StaticAStarNavigation).GetMethod("Reset", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo maskField = typeof(StaticAStarNavigation).GetField("navigationObstacleMask", BindingFlags.Instance | BindingFlags.NonPublic);

            Assert.That(reset, Is.Not.Null);
            Assert.That(maskField, Is.Not.Null);
            reset.Invoke(navigation, null);

            int actualMask = ((LayerMask)maskField.GetValue(navigation)).value;
            Assert.That(actualMask, Is.EqualTo(LayerMask.GetMask("NavigationObstacle")));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(navigationObject);
        }
    }
}
