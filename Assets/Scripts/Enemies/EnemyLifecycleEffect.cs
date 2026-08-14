/*
 * 为敌人的生成与死亡提供不依赖美术资源的缩放和颜色灰盒反馈。
 */
using System;
using System.Collections;
using UnityEngine;

// 控制单个敌人的生成与死亡灰盒效果。
public sealed class EnemyLifecycleEffect : MonoBehaviour
{
    // 配置生成效果的默认时长。
    [Header("生成（重生）效果时长")]
    [SerializeField, Min(0.05f)] private float spawnEffectDuration = 0.2f;
    // 配置死亡效果的默认时长。
    [Header("死亡效果时长")]
    [SerializeField, Min(0.05f)] private float deathEffectDuration = 0.25f;

    // 缓存敌人的灰盒精灵。
    private SpriteRenderer spriteRenderer;
    // 缓存生成前的初始缩放。
    private Vector3 baseScale;
    // 缓存生成前的初始颜色。
    private Color baseColor;
    // 保存当前正在执行的生命周期协程。
    private Coroutine activeRoutine;

    // 按波次控制器的公开参数设置本实例的效果时长。
    public void Configure(float configuredSpawnDuration, float configuredDeathDuration)
    {
        // 限制生成时长不小于零。
        spawnEffectDuration = Mathf.Max(0f, configuredSpawnDuration);
        // 限制死亡时长不小于零。
        deathEffectDuration = Mathf.Max(0f, configuredDeathDuration);
    }

    // 播放生成效果并在结束后恢复敌人的行为与碰撞。
    public void PlaySpawn()
    {
        // 停止可能残留的生命周期效果。
        StopActiveRoutine();
        // 开始生成效果协程。
        activeRoutine = StartCoroutine(PlaySpawnRoutine());
    }

    // 播放死亡效果并在结束后通知调用方销毁实例。
    public void PlayDeath(Action onComplete)
    {
        // 停止可能残留的生命周期效果。
        StopActiveRoutine();
        // 开始死亡效果协程。
        activeRoutine = StartCoroutine(PlayDeathRoutine(onComplete));
    }

    // 暂停当前效果协程。
    private void StopActiveRoutine()
    {
        // 没有运行中的协程时无需处理。
        if (activeRoutine == null)
        {
            // 结束本次停止操作。
            return;
        }

        // 停止正在运行的协程。
        StopCoroutine(activeRoutine);
        // 清空协程引用。
        activeRoutine = null;
    }

    // 以淡入与放大显示敌人生成。
    private IEnumerator PlaySpawnRoutine()
    {
        // 缓存本次效果的初始视觉状态。
        CacheVisualState();
        // 生成期间先关闭敌人行为与碰撞。
        SetEnemyActive(false);
        // 立即应用生成起始视觉状态。
        ApplyVisualState(0.7f, 0f);
        // 推进到完全可见状态。
        yield return AnimateVisual(0.7f, 0f, 1f, 1f, spawnEffectDuration);
        // 恢复准确的基础视觉状态。
        ApplyVisualState(1f, 1f);
        // 生成效果结束后允许敌人行动和碰撞。
        SetEnemyActive(true);
        // 清空已完成的协程引用。
        activeRoutine = null;
    }

    // 以闪白、缩小与淡出显示敌人死亡。
    private IEnumerator PlayDeathRoutine(Action onComplete)
    {
        // 缓存本次效果的初始视觉状态。
        CacheVisualState();
        // 死亡期间保持敌人停止行动和碰撞。
        SetEnemyActive(false);
        // 没有精灵时仍等待同等时长，保持波次节奏一致。
        if (spriteRenderer == null)
        {
            // 等待配置的死亡时间。
            yield return WaitForDuration(deathEffectDuration);
        }
        else
        {
            // 先短暂显示白色闪烁。
            spriteRenderer.color = Color.white;
            // 等待死亡时长的前四分之一。
            yield return WaitForDuration(deathEffectDuration * 0.25f);
            // 恢复基础颜色后缩小并淡出。
            spriteRenderer.color = baseColor;
            // 推进死亡淡出阶段。
            yield return AnimateVisual(1f, 1f, 0.65f, 0f, deathEffectDuration * 0.75f);
        }

        // 清空已完成的协程引用。
        activeRoutine = null;
        // 通知生命组件完成最终销毁。
        onComplete?.Invoke();
    }

    // 按时长等待且允许零时长立即结束。
    private static IEnumerator WaitForDuration(float duration)
    {
        // 零时长不需要等待下一帧。
        if (duration <= Mathf.Epsilon)
        {
            // 立即结束协程。
            yield break;
        }

        // 等待指定秒数。
        yield return new WaitForSeconds(duration);
    }

    // 在指定时长内插值缩放和透明度。
    private IEnumerator AnimateVisual(float startScale, float startAlpha, float endScale, float endAlpha, float duration)
    {
        // 零时长直接应用结束状态。
        if (duration <= Mathf.Epsilon)
        {
            // 应用结束视觉状态。
            ApplyVisualState(endScale, endAlpha);
            // 结束协程。
            yield break;
        }

        // 记录已经过的动画时间。
        float elapsed = 0f;
        // 在未到达配置时长前持续插值。
        while (elapsed < duration)
        {
            // 累计当前帧时间。
            elapsed += Time.deltaTime;
            // 计算零到一之间的插值比例。
            float progress = Mathf.Clamp01(elapsed / duration);
            // 应用当前缩放和透明度。
            ApplyVisualState(Mathf.Lerp(startScale, endScale, progress), Mathf.Lerp(startAlpha, endAlpha, progress));
            // 等待下一帧继续动画。
            yield return null;
        }

        // 确保结束帧使用精确目标值。
        ApplyVisualState(endScale, endAlpha);
    }

    // 缓存敌人可恢复的基础缩放和颜色。
    private void CacheVisualState()
    {
        // 读取同一对象或子物体上的灰盒精灵。
        if (spriteRenderer == null)
        {
            // 获取第一个可用精灵渲染器。
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        // 保存本次开始时的基础缩放。
        baseScale = transform.localScale;
        // 存在精灵时保存其基础颜色。
        if (spriteRenderer != null)
        {
            // 保存精灵当前颜色。
            baseColor = spriteRenderer.color;
        }
    }

    // 将归一化缩放与透明度应用到灰盒精灵。
    private void ApplyVisualState(float scaleMultiplier, float alpha)
    {
        // 应用基于初始值的缩放。
        transform.localScale = baseScale * scaleMultiplier;
        // 没有精灵时不需要应用颜色。
        if (spriteRenderer == null)
        {
            // 结束本次视觉应用。
            return;
        }

        // 复制基础颜色以保留其 RGB。
        Color color = baseColor;
        // 写入限制后的透明度。
        color.a = Mathf.Clamp01(alpha);
        // 应用新的精灵颜色。
        spriteRenderer.color = color;
    }

    // 切换同一敌人上的行为组件与全部二维碰撞体。
    private void SetEnemyActive(bool isActive)
    {
        SetFormalBehaviourActive(isActive);

        // 遍历同一对象与子物体上的所有二维碰撞体。
        foreach (Collider2D collider in GetComponentsInChildren<Collider2D>(true))
        {
            // 设置碰撞体是否参与物理。
            collider.enabled = isActive;
        }
    }

    private void SetFormalBehaviourActive(bool isActive)
    {
        EnemyBodyMotor motor = GetComponent<EnemyBodyMotor>();
        if (motor != null)
        {
            if (!isActive)
            {
                motor.Stop();
            }

            motor.enabled = isActive;
        }

        RangedEnemyBrain rangedBrain = GetComponent<RangedEnemyBrain>();
        if (rangedBrain != null)
        {
            rangedBrain.enabled = isActive;
        }

        PursuitEnemyBrain pursuitBrain = GetComponent<PursuitEnemyBrain>();
        if (pursuitBrain != null)
        {
            pursuitBrain.enabled = isActive;
        }

        EnemyRangedWeapon weapon = GetComponent<EnemyRangedWeapon>();
        if (weapon != null)
        {
            weapon.enabled = isActive;
        }

        foreach (EnemyContactHitbox hitbox in GetComponentsInChildren<EnemyContactHitbox>(true))
        {
            hitbox.enabled = isActive;
        }
    }
}
