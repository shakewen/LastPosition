/*
 * 在 TestRoom 中按固定轮数生成随机数量的普通敌人，并在清场后进入下一波。
 */
using System.Collections.Generic;
using UnityEngine;

// 管理测试房多轮敌人刷新的最小控制器。
public sealed class TestRoomWaveController : MonoBehaviour
{
    // 定义波次运行中的内部阶段。
    private enum WaveState
    {
        // 等待按间隔刷出本波敌人。
        Spawning,
        // 等待本波全部敌人完成死亡。
        WaitingForClear,
        // 等待下一波开始延迟。
        WaitingForNextWave,
        // 所有配置波次已经完成。
        Completed
    }

    // 绑定普通远程敌人 Prefab。
    [Header("普通远程敌人 Prefab")]
    [SerializeField] private GameObject rangedPrefab;
    // 绑定普通近战敌人 Prefab。
    [Header("普通近战敌人 Prefab")]
    [SerializeField] private GameObject meleePrefab;
    // 绑定直接放在 TestRoom Hierarchy 中的出生点。
    [Header("场景出生点")]
    [SerializeField] private Transform[] spawnPoints;
    // 配置本局总波次数。
    [Header("波次总轮数")]
    [SerializeField, Min(1)] private int waveCount = 3;
    // 配置每波随机敌人数的最小值。
    [Header("每波最少敌人数")]
    [SerializeField, Min(1)] private int minEnemiesPerWave = 2;
    // 配置每波随机敌人数的最大值。
    [Header("每波最多敌人数")]
    [SerializeField, Min(1)] private int maxEnemiesPerWave = 4;
    // 配置同一波敌人的刷怪间隔。
    [Header("刷怪间隔")]
    [SerializeField, Min(0.05f)] private float spawnInterval = 0.5f;
    // 配置清场至下一波开始前的等待时间。
    [Header("清场后下一波延迟")]
    [SerializeField, Min(0f)] private float nextWaveDelay = 2f;
    // 配置本控制器传给敌人的生成灰盒效果时长。
    [Header("生成（重生）效果时长")]
    [SerializeField, Min(0.05f)] private float spawnEffectDuration = 0.2f;
    // 配置本控制器传给敌人的死亡灰盒效果时长。
    [Header("死亡效果时长")]
    [SerializeField, Min(0.05f)] private float deathEffectDuration = 0.25f;

    // 保存当前存活敌人的集合。
    private readonly HashSet<EnemyHealth> livingEnemies = new HashSet<EnemyHealth>();
    // 保存当前执行阶段。
    private WaveState state;
    // 保存当前波次编号。
    private int currentWave;
    // 保存本波开始时已经确定的敌人数量。
    private int plannedEnemyCount;
    // 保存本波已经实际刷出的敌人数量。
    private int spawnedEnemyCount;
    // 保存本阶段剩余等待时间。
    private float remainingTime;
    // 记录本局是否已经完成全部波次。
    private bool isComplete;

    // 提供当前波次编号的只读访问。
    public int CurrentWave => currentWave;
    // 提供本波固定随机敌人数的只读访问。
    public int PlannedEnemyCount => plannedEnemyCount;
    // 提供当前仍在死亡流程前的敌人数。
    public int LivingEnemyCount => livingEnemies.Count;
    // 提供全部波次是否完成的只读访问。
    public bool IsComplete => isComplete;

    // 自动开始 TestRoom 的第一波。
    private void Start()
    {
        // 开始新的波次流程。
        BeginRun();
    }

    // 每帧推进当前波次状态。
    private void Update()
    {
        // 使用当前帧时间推进波次。
        Tick(Time.deltaTime);
    }

    // 从第一波开始新的固定轮数流程。
    public void BeginRun()
    {
        // 解除已有敌人的死亡订阅。
        foreach (EnemyHealth enemy in livingEnemies)
        {
            // 跳过已经销毁的敌人。
            if (enemy != null)
            {
                // 解除死亡通知。
                enemy.Died -= HandleEnemyDied;
            }
        }

        // 清空上一局存活记录。
        livingEnemies.Clear();
        // 重置波次编号。
        currentWave = 0;
        // 清空本波计划数量。
        plannedEnemyCount = 0;
        // 清空本波已生成数量。
        spawnedEnemyCount = 0;
        // 标记本局尚未完成。
        isComplete = false;
        // 启动第一波。
        StartNextWave();
    }

    // 推进刷怪、清场等待和下一波延迟。
    public void Tick(float deltaTime)
    {
        // 已完成全部波次时不再处理。
        if (state == WaveState.Completed)
        {
            // 结束本帧推进。
            return;
        }

        // 忽略负的外部测试时间。
        float elapsed = Mathf.Max(0f, deltaTime);
        // 按当前内部阶段推进。
        switch (state)
        {
            case WaveState.Spawning:
                // 推进本波下一只敌人的刷怪计时。
                remainingTime -= elapsed;
                // 未到刷怪时间时保持等待。
                if (remainingTime > 0f)
                {
                    // 结束本帧推进。
                    return;
                }

                // 刷出本波下一只敌人。
                SpawnEnemy();
                // 本波全部敌人生成后开始等待清场。
                if (spawnedEnemyCount >= plannedEnemyCount)
                {
                    // 切换到等待清场阶段。
                    state = WaveState.WaitingForClear;
                    // 结束本帧推进。
                    return;
                }

                // 设置下一只敌人的刷怪间隔。
                remainingTime = Mathf.Max(0.05f, spawnInterval);
                // 结束本帧推进。
                return;

            case WaveState.WaitingForClear:
                // 本波仍有存活敌人时绝不开始下一波。
                if (livingEnemies.Count > 0)
                {
                    // 结束本帧推进。
                    return;
                }

                // 清场后开始计算下一波延迟。
                remainingTime = Mathf.Max(0f, nextWaveDelay);
                // 切换到下一波等待阶段。
                state = WaveState.WaitingForNextWave;
                // 结束本帧推进。
                return;

            case WaveState.WaitingForNextWave:
                // 扣除下一波开始前的等待时间。
                remainingTime -= elapsed;
                // 延迟尚未结束时继续等待。
                if (remainingTime > 0f)
                {
                    // 结束本帧推进。
                    return;
                }

                // 开始下一波或完成全部波次。
                StartNextWave();
                // 结束本帧推进。
                return;
        }
    }

    // 开始下一轮并只随机一次本轮敌人数。
    private void StartNextWave()
    {
        // 已经达到配置轮数时结束流程。
        if (currentWave >= Mathf.Max(1, waveCount))
        {
            // 标记全部波次完成。
            isComplete = true;
            // 切换到完成阶段。
            state = WaveState.Completed;
            // 结束本次开始操作。
            return;
        }

        // 进入下一波编号。
        currentWave++;
        // 读取合法的最小敌人数。
        int minimum = Mathf.Max(1, minEnemiesPerWave);
        // 保证最大值不小于最小值。
        int maximum = Mathf.Max(minimum, maxEnemiesPerWave);
        // 仅在本波开始时随机一次敌人数。
        plannedEnemyCount = Random.Range(minimum, maximum + 1);
        // 重置本波实际刷怪数量。
        spawnedEnemyCount = 0;
        // 首只敌人允许立即生成。
        remainingTime = 0f;
        // 切换到本波刷怪阶段。
        state = WaveState.Spawning;
    }

    // 从现有普通敌人 Prefab 和场景出生点生成一只敌人。
    private void SpawnEnemy()
    {
        // 选择本次要刷出的普通敌人模板。
        GameObject prefab = SelectEnemyPrefab();
        // 读取本次使用的场景出生点。
        Transform spawnPoint = SelectSpawnPoint();
        // 缺少必要配置时停止本局流程，避免无休止等待。
        if (prefab == null || spawnPoint == null)
        {
            // 输出可定位的场景配置错误。
            Debug.LogError("TestRoomWaveController 缺少敌人 Prefab 或场景出生点。", this);
            // 标记流程已完成。
            isComplete = true;
            // 切换到完成阶段。
            state = WaveState.Completed;
            // 结束本次刷怪。
            return;
        }

        // 在场景出生点创建新的敌人实例。
        GameObject enemyObject = Instantiate(prefab, spawnPoint.position, spawnPoint.rotation);
        // 记录本波已经刷出一只敌人。
        spawnedEnemyCount++;
        // 读取实例上的敌人生命组件。
        EnemyHealth health = enemyObject.GetComponent<EnemyHealth>();
        // 缺少生命组件时立即清理无效实例。
        if (health == null)
        {
            // 输出可定位的 Prefab 配置错误。
            Debug.LogError("TestRoomWaveController 生成的敌人 Prefab 必须挂载 EnemyHealth。", enemyObject);
            // 销毁无效实例。
            Destroy(enemyObject);
            // 结束本次刷怪。
            return;
        }

        // 记录该敌人仍属于当前波次。
        livingEnemies.Add(health);
        // 订阅其死亡完成通知。
        health.Died += HandleEnemyDied;
        // 读取可选生命周期效果组件。
        EnemyLifecycleEffect effect = enemyObject.GetComponent<EnemyLifecycleEffect>();
        // 有效果组件时写入波次控制器公开的时长并播放生成效果。
        if (effect != null)
        {
            // 传入当前波次的可调效果时长。
            effect.Configure(spawnEffectDuration, deathEffectDuration);
            // 播放生成灰盒效果。
            effect.PlaySpawn();
        }
    }

    // 在敌人完整死亡后从本波存活集合中移除它。
    private void HandleEnemyDied(EnemyHealth enemy)
    {
        // 忽略空引用通知。
        if (enemy == null)
        {
            // 结束本次死亡处理。
            return;
        }

        // 解除本敌人的死亡订阅。
        enemy.Died -= HandleEnemyDied;
        // 从本波存活集合中移除敌人。
        livingEnemies.Remove(enemy);
    }

    // 随机选择可用的普通远程或普通近战 Prefab。
    private GameObject SelectEnemyPrefab()
    {
        // 只配置远程模板时固定使用远程。
        if (meleePrefab == null)
        {
            // 返回远程模板。
            return rangedPrefab;
        }

        // 只配置近战模板时固定使用近战。
        if (rangedPrefab == null)
        {
            // 返回近战模板。
            return meleePrefab;
        }

        // 两类模板均存在时等概率随机选择。
        return Random.Range(0, 2) == 0 ? rangedPrefab : meleePrefab;
    }

    // 循环选择当前波次内的场景出生点。
    private Transform SelectSpawnPoint()
    {
        // 没有配置出生点时无法生成敌人。
        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            // 报告缺少出生点。
            return null;
        }

        // 以本波生成序号循环选择出生点。
        return spawnPoints[spawnedEnemyCount % spawnPoints.Length];
    }
}
