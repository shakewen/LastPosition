/*
 * 为同一敌人弹体 Prefab 复用运行时实例，避免连续射击产生无限对象。
 */
using System.Collections.Generic;
using UnityEngine;

public static class EnemyProjectilePool
{
    private static readonly Dictionary<EnemyProjectile, Stack<EnemyProjectile>> AvailableByPrefab = new Dictionary<EnemyProjectile, Stack<EnemyProjectile>>();
    private static Transform poolRoot;

    public static EnemyProjectile Spawn(EnemyProjectile prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null)
        {
            return null;
        }

        Stack<EnemyProjectile> available = GetAvailable(prefab);
        while (available.Count > 0)
        {
            EnemyProjectile candidate = available.Pop();
            if (candidate == null)
            {
                continue;
            }

            candidate.transform.SetParent(null, false);
            candidate.transform.SetPositionAndRotation(position, rotation);
            candidate.gameObject.SetActive(true);
            return candidate;
        }

        EnemyProjectile instance = Object.Instantiate(prefab, position, rotation);
        instance.SetPoolPrefab(prefab);
        return instance;
    }

    public static void Recycle(EnemyProjectile projectile)
    {
        if (projectile == null)
        {
            return;
        }

        EnemyProjectile prefab = projectile.PoolPrefab;
        if (prefab == null)
        {
            Object.Destroy(projectile.gameObject);
            return;
        }

        projectile.transform.SetParent(GetPoolRoot(), false);
        projectile.gameObject.SetActive(false);
        GetAvailable(prefab).Push(projectile);
    }

    private static Stack<EnemyProjectile> GetAvailable(EnemyProjectile prefab)
    {
        if (!AvailableByPrefab.TryGetValue(prefab, out Stack<EnemyProjectile> available))
        {
            available = new Stack<EnemyProjectile>();
            AvailableByPrefab.Add(prefab, available);
        }

        return available;
    }

    private static Transform GetPoolRoot()
    {
        if (poolRoot != null)
        {
            return poolRoot;
        }

        GameObject root = new GameObject("[Runtime] EnemyProjectilePool");
        root.hideFlags = HideFlags.HideInHierarchy;
        poolRoot = root.transform;
        return poolRoot;
    }
}
