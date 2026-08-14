/*
 * 读取标准战斗房数据，按完整阵型生成敌人，并在清场后推进波次或开放出口。
 */
using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class CombatRoomWaveController : MonoBehaviour
{
    [Header("标准战斗房")]
    [SerializeField] private StandardCombatRoomTemplate room;

    [Header("玩家目标")]
    [SerializeField] private Transform player;

    [Header("战斗奖励生成")]
    [SerializeField] private CombatRoomImprintRewardSpawner rewardSpawner;

    private readonly HashSet<EnemyHealth> livingEnemies = new HashSet<EnemyHealth>();
    private readonly System.Random random = new System.Random();
    private int currentWaveIndex;
    private float activationRemaining;
    private bool isWaitingToSpawn;
    private bool isComplete;

    public int CurrentWaveIndex => currentWaveIndex;
    public int LivingEnemyCount => livingEnemies.Count;
    public IReadOnlyCollection<EnemyHealth> LivingEnemies => livingEnemies;
    public CombatRoomExitGate ExitGate => room == null ? null : room.ExitGate;
    public event Action RoomCompleted;

    public void ConfigurePlayer(Transform configuredPlayer)
    {
        player = configuredPlayer;
    }

    private void Start()
    {
        BeginRun();
    }

    private void Update()
    {
        Tick(Time.deltaTime);
    }

    public void BeginRun()
    {
        foreach (EnemyHealth enemy in livingEnemies)
        {
            if (enemy != null)
            {
                enemy.Died -= HandleEnemyDied;
            }
        }

        livingEnemies.Clear();
        currentWaveIndex = 0;
        isComplete = false;
        if (room == null || room.Definition == null || room.Definition.Waves.Count == 0)
        {
            isComplete = true;
            Debug.LogError("CombatRoomWaveController 缺少有效的 StandardCombatRoomTemplate 或波次数据。", this);
            return;
        }

        room.ExitGate?.Close();
        ScheduleCurrentWave();
    }

    public void Tick(float deltaTime)
    {
        if (isComplete || !isWaitingToSpawn)
        {
            return;
        }

        activationRemaining -= Mathf.Max(0f, deltaTime);
        if (activationRemaining > 0f)
        {
            return;
        }

        isWaitingToSpawn = false;
        SpawnCurrentWave();
    }

    private void ScheduleCurrentWave()
    {
        CombatWaveDefinition wave = room.Definition.Waves[currentWaveIndex];
        activationRemaining = Mathf.Max(0f, wave.ActivationDelay);
        isWaitingToSpawn = true;
    }

    private void SpawnCurrentWave()
    {
        CombatWaveDefinition wave = room.Definition.Waves[currentWaveIndex];
        if (!wave.Validate(out string error))
        {
            StopForConfigurationError(error);
            return;
        }

        SpawnFormationDefinition formation = wave.SelectFormation(random);
        if (formation == null)
        {
            StopForConfigurationError("未选择到有效的 SpawnFormation。");
            return;
        }

        int count = random.Next(wave.MinimumEnemyCount, wave.MaximumEnemyCount + 1);
        for (int index = 0; index < count; index++)
        {
            if (!CombatRoomWaveSpawner.TrySpawn(room, player, random, formation.Slots[index], out EnemyHealth health, out string spawnError))
            {
                StopForConfigurationError(spawnError);
                return;
            }

            livingEnemies.Add(health);
            health.Died += HandleEnemyDied;
        }
    }

    private void HandleEnemyDied(EnemyHealth enemy)
    {
        if (enemy == null || !livingEnemies.Remove(enemy))
        {
            return;
        }

        enemy.Died -= HandleEnemyDied;
        if (livingEnemies.Count > 0)
        {
            return;
        }

        if (currentWaveIndex + 1 < room.Definition.Waves.Count)
        {
            currentWaveIndex++;
            ScheduleCurrentWave();
            return;
        }

        isComplete = true;
        rewardSpawner?.TrySpawnCombatReward();
        room.ExitGate?.Open();
        RoomCompleted?.Invoke();
    }

    private void StopForConfigurationError(string error)
    {
        isComplete = true;
        Debug.LogError($"CombatRoomWaveController 配置无效：{error}", this);
    }
}
