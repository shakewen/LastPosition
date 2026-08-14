/*
 * TestRoom 底部灰盒手牌 HUD：绘制手牌、补牌条和不可用反馈。
 */
// 引入只读集合接口，用于读取当前手牌。
using System.Collections.Generic;
// 引入 Unity 基础组件类型。
using UnityEngine;
// 引入活动场景查询功能。
using UnityEngine.SceneManagement;

/*
 * 在 TestRoom 底部绘制最小灰盒手牌、补牌进度和不可用反馈。
 */
[RequireComponent(typeof(AudioSource))]
public sealed class TestRoomHandHUD : MonoBehaviour
{
    // 定义单张灰盒卡牌的宽度。
    private const float CardWidth = 80f;
    // 定义单张灰盒卡牌的高度。
    private const float CardHeight = 96f;
    // 定义相邻卡牌的水平间距。
    private const float CardGap = 8f;
    // 定义手牌区距离屏幕底部的边距。
    private const float BottomMargin = 16f;
    // 定义补牌进度条距离手牌区的水平间距。
    private const float ProgressBarGap = 12f;
    // 定义补牌进度条的宽度。
    private const float ProgressBarWidth = 8f;
    // 定义蜂鸣声的采样率。
    private const int BeepSampleRate = 44100;

    // 从 Inspector 绑定已有 Player 上的玩家战斗组件。
    [Header("玩家绑定")]
    [SerializeField] private PlayerCombat playerCombat;
    // 允许在 Inspector 统一放大或缩小整组灰盒 HUD。
    [Header("HUD 整体缩放")]
    [SerializeField, Range(0.5f, 2f)] private float uiScale = 1.25f;
    // 允许在 Inspector 调整攻击牌的低饱和红色。
    [Header("攻击牌颜色")]
    [SerializeField] private Color attackCardColor = new Color(0.72f, 0.22f, 0.28f, 0.95f);
    // 允许在 Inspector 调整闪避牌的蓝色。
    [Header("闪避牌颜色")]
    [SerializeField] private Color dodgeCardColor = new Color(0.18f, 0.48f, 0.74f, 0.95f);
    // 允许在 Inspector 调整恢复牌的绿色。
    [Header("恢复牌颜色")]
    [SerializeField] private Color healCardColor = new Color(0.22f, 0.65f, 0.38f, 0.95f);
    // 允许在 Inspector 调整补牌竖条的冷蓝色。
    [Header("补牌条颜色")]
    [SerializeField] private Color drawProgressColor = new Color(0.20f, 0.72f, 0.86f, 0.95f);
    // 允许在 Inspector 调整不可用反馈的最短间隔。
    [Header("空放反馈冷却")]
    [SerializeField, Min(0.1f)] private float unavailableFeedbackCooldown = 1f;
    // 允许在 Inspector 调整手牌区震动持续时间。
    [Header("空放震动时长")]
    [SerializeField, Min(0f)] private float shakeDuration = 0.15f;
    // 允许在 Inspector 调整手牌区震动幅度。
    [Header("空放震动幅度")]
    [SerializeField, Min(0f)] private float shakeAmplitude = 6f;
    // 允许在 Inspector 调整蜂鸣持续时间。
    [Header("空放蜂鸣时长")]
    [SerializeField, Min(0.01f)] private float beepDuration = 0.08f;
    // 允许在 Inspector 调整蜂鸣频率。
    [Header("空放蜂鸣频率")]
    [SerializeField, Min(20f)] private float beepFrequency = 330f;

    // 缓存同一物体上的音频组件。
    private AudioSource audioSource;
    // 缓存运行时生成的不可用蜂鸣声。
    private AudioClip unavailableBeep;
    // 保存下一次允许不可用反馈的时间。
    private float nextUnavailableFeedbackTime;
    // 保存手牌区震动结束时间。
    private float shakeEndTime;

    // 判断未满手时是否显示补牌进度条。
    public bool IsDrawProgressVisible => playerCombat != null && !playerCombat.Hand.IsAtHandLimit;
    // 提供供补牌进度条使用的归一化进度。
    public float DrawProgress01 => IsDrawProgressVisible ? playerCombat.Hand.DrawProgress01 : 0f;

    // 启用时订阅已绑定玩家的失败用牌通知。
    private void OnEnable()
    {
        // 仅在 Inspector 已绑定玩家战斗组件时订阅。
        if (playerCombat != null)
        {
            // 将失败用牌通知转发为 HUD 反馈。
            playerCombat.UseRejected += HandleUseRejected;
        }
    }

    // 禁用时取消订阅，避免重复订阅或保留失效引用。
    private void OnDisable()
    {
        // 仅在 Inspector 已绑定玩家战斗组件时取消订阅。
        if (playerCombat != null)
        {
            // 移除失败用牌通知处理器。
            playerCombat.UseRejected -= HandleUseRejected;
        }
    }

    // 初始化音频组件与运行时蜂鸣声。
    private void Awake()
    {
        // 获取同一物体上的音频组件。
        audioSource = GetComponent<AudioSource>();
        // 缺少音频组件时停止 HUD，避免空引用。
        if (audioSource == null)
        {
            // 输出可定位的配置错误。
            Debug.LogError($"{nameof(TestRoomHandHUD)} 缺少 {nameof(AudioSource)}。", this);
            // 禁用无效 HUD 组件。
            enabled = false;
            // 结束初始化。
            return;
        }

        // 禁止场景启动时自动播放提示音。
        audioSource.playOnAwake = false;
        // 让提示音固定在屏幕声道而非世界空间。
        audioSource.spatialBlend = 0f;
        // 创建本局复用的短促灰盒蜂鸣声。
        unavailableBeep = CreateUnavailableBeep();
    }

    // 销毁 HUD 时清理运行时生成的音频对象。
    private void OnDestroy()
    {
        // 没有生成蜂鸣声时无需清理。
        if (unavailableBeep == null)
        {
            // 结束销毁回调。
            return;
        }

        // 在播放模式中销毁运行时音频对象。
        if (Application.isPlaying)
        {
            // 延迟销毁由 Unity 管理的音频对象。
            Destroy(unavailableBeep);
            // 结束销毁回调。
            return;
        }

        // 在编辑模式中立即清理运行时音频对象。
        DestroyImmediate(unavailableBeep);
    }

    // 在冷却结束后触发一次不可用震动与蜂鸣。
    public bool TryShowUnavailableFeedback()
    {
        // 冷却期间拒绝重复反馈。
        if (Time.unscaledTime < nextUnavailableFeedbackTime)
        {
            // 报告本次反馈未触发。
            return false;
        }

        // 记录下一次允许反馈的时间。
        nextUnavailableFeedbackTime = Time.unscaledTime + unavailableFeedbackCooldown;
        // 记录本次手牌区震动结束时间。
        shakeEndTime = Time.unscaledTime + shakeDuration;
        // 播放一次短促灰盒蜂鸣声。
        PlayUnavailableBeep();
        // 报告本次反馈已触发。
        return true;
    }

    // 将玩家失败的用牌尝试转换为一次受节流保护的 HUD 反馈。
    private void HandleUseRejected()
    {
        // 尝试播放本次不可用反馈。
        TryShowUnavailableFeedback();
    }

    // 在 GUI 阶段绘制测试房手牌信息。
    private void OnGUI()
    {
        // 非 TestRoom、非播放模式或未绑定玩家时不绘制。
        if (!ShouldDraw())
        {
            // 结束本次 GUI 绘制。
            return;
        }

        // 读取当前实际持有的手牌。
        IReadOnlyList<CardType> cards = playerCombat.Hand.Cards;
        // 计算当前动态手牌区的宽度。
        float rowWidth = GetRowWidth(cards.Count);
        // 计算手牌区起始横坐标。
        float rowX = (Screen.width - rowWidth) * 0.5f + GetShakeOffset();
        // 计算当前缩放后的卡牌宽度。
        float cardWidth = CardWidth * uiScale;
        // 计算当前缩放后的卡牌高度。
        float cardHeight = CardHeight * uiScale;
        // 计算当前缩放后的卡牌间距。
        float cardGap = CardGap * uiScale;
        // 计算当前缩放后的底部边距。
        float bottomMargin = BottomMargin * uiScale;
        // 计算手牌区顶端纵坐标。
        float rowY = Screen.height - cardHeight - bottomMargin;

        // 逐张绘制当前实际持有的手牌。
        for (int index = 0; index < cards.Count; index++)
        {
            // 计算当前卡牌的屏幕位置。
            Rect cardRect = new Rect(rowX + index * (cardWidth + cardGap), rowY, cardWidth, cardHeight);
            // 绘制当前卡牌的类型色与文字。
            DrawCard(cardRect, cards[index]);
        }

        // 未满手时绘制右侧冷蓝色竖向补牌进度条。
        if (IsDrawProgressVisible)
        {
            // 计算补牌进度条位置。
            Rect progressBarRect = new Rect(rowX + rowWidth + ProgressBarGap * uiScale, rowY, ProgressBarWidth * uiScale, cardHeight);
            // 绘制当前补牌进度条。
            DrawProgressBar(progressBarRect);
        }
    }

    // 判断当前是否应在 TestRoom 的播放画面绘制 HUD。
    private bool ShouldDraw()
    {
        // 编辑模式不绘制运行时 HUD。
        if (!Application.isPlaying)
        {
            // 报告当前不能绘制。
            return false;
        }

        // 未绑定玩家战斗组件时不绘制。
        if (playerCombat == null)
        {
            // 报告当前不能绘制。
            return false;
        }

        // 仅允许 TestRoom 场景绘制 HUD。
        return SceneManager.GetActiveScene().name == "TestRoom";
    }

    // 计算动态手牌区的总宽度。
    private float GetRowWidth(int cardCount)
    {
        // 没有手牌时不占用卡牌宽度。
        if (cardCount <= 0)
        {
            // 返回空手牌区宽度。
            return 0f;
        }

        // 返回卡牌宽度与间距之和。
        return cardCount * CardWidth * uiScale + (cardCount - 1) * CardGap * uiScale;
    }

    // 计算当前手牌区的水平震动偏移。
    private float GetShakeOffset()
    {
        // 非震动时间不偏移手牌区。
        if (Time.unscaledTime >= shakeEndTime)
        {
            // 返回零偏移。
            return 0f;
        }

        // 用正弦波生成短促水平震动。
        return Mathf.Sin(Time.unscaledTime * 180f) * shakeAmplitude * uiScale;
    }

    // 绘制一张带类型色的灰盒手牌。
    private void DrawCard(Rect cardRect, CardType cardType)
    {
        // 缓存绘制前的 GUI 背景色。
        Color previousColor = GUI.color;
        // 使用纯白纹理避免默认 IMGUI 皮肤压暗牌面颜色。
        GUI.color = GetCardColor(cardType);
        // 绘制纯色卡牌底板。
        GUI.DrawTexture(cardRect, Texture2D.whiteTexture);
        // 恢复白色文字颜色。
        GUI.color = Color.white;
        // 绘制包含键位与中文名称的卡牌文字。
        GUI.Label(cardRect, GetCardLabel(cardType));
        // 还原先前的 GUI 颜色。
        GUI.color = previousColor;
    }

    // 绘制由下向上填充的冷蓝色补牌进度条。
    private void DrawProgressBar(Rect progressBarRect)
    {
        // 缓存绘制前的 GUI 背景色。
        Color previousColor = GUI.color;
        // 使用深色绘制进度条底框。
        GUI.color = new Color(0.08f, 0.14f, 0.18f, 0.95f);
        // 绘制完整的进度条背景。
        GUI.DrawTexture(progressBarRect, Texture2D.whiteTexture);
        // 计算当前进度的填充高度。
        float fillHeight = progressBarRect.height * DrawProgress01;
        // 计算由下向上填充的区域。
        Rect fillRect = new Rect(progressBarRect.x, progressBarRect.yMax - fillHeight, progressBarRect.width, fillHeight);
        // 使用冷蓝色绘制实际补牌进度。
        GUI.color = drawProgressColor;
        // 绘制实际补牌进度区域。
        GUI.DrawTexture(fillRect, Texture2D.whiteTexture);
        // 还原先前的 GUI 颜色。
        GUI.color = previousColor;
    }

    // 返回指定牌型的键位与中文名称。
    private static string GetCardLabel(CardType cardType)
    {
        // 按牌型返回固定的灰盒文字。
        switch (cardType)
        {
            // 返回攻击牌文字。
            case CardType.Attack:
                return "J\n攻击";
            // 返回闪避牌文字。
            case CardType.Dodge:
                return "K\n闪避";
            // 返回恢复牌文字。
            case CardType.Heal:
                return "L\n恢复";
            // 返回未知牌型的安全占位文字。
            default:
                return "?\n未知";
        }
    }

    // 返回指定牌型的低饱和灰盒颜色。
    private Color GetCardColor(CardType cardType)
    {
        // 按牌型返回固定的低饱和颜色。
        switch (cardType)
        {
            // 返回攻击牌的低饱和红色。
            case CardType.Attack:
                return attackCardColor;
            // 返回闪避牌的低饱和蓝色。
            case CardType.Dodge:
                return dodgeCardColor;
            // 返回恢复牌的低饱和绿色。
            case CardType.Heal:
                return healCardColor;
            // 返回未知牌型的中性灰色。
            default:
                return new Color(0.30f, 0.30f, 0.30f, 0.95f);
        }
    }

    // 创建用于不可用反馈的短促正弦波蜂鸣声。
    private AudioClip CreateUnavailableBeep()
    {
        // 计算蜂鸣声所需的总采样数。
        int sampleCount = Mathf.CeilToInt(BeepSampleRate * beepDuration);
        // 创建单声道的运行时音频片段。
        AudioClip beep = AudioClip.Create("TestRoomUnavailableBeep", sampleCount, 1, BeepSampleRate, false);
        // 创建用于写入音频片段的采样数组。
        float[] samples = new float[sampleCount];

        // 逐个写入衰减的正弦波采样。
        for (int index = 0; index < sampleCount; index++)
        {
            // 计算当前采样所在的秒数。
            float time = index / (float)BeepSampleRate;
            // 计算当前采样的线性衰减值。
            float envelope = 1f - index / (float)sampleCount;
            // 写入当前采样的低音量正弦波值。
            samples[index] = Mathf.Sin(time * beepFrequency * Mathf.PI * 2f) * envelope * 0.12f;
        }

        // 将全部采样写入运行时音频片段。
        beep.SetData(samples, 0);
        // 返回创建完成的蜂鸣声。
        return beep;
    }

    // 播放一次不可用反馈蜂鸣声。
    private void PlayUnavailableBeep()
    {
        // 缺少音频组件或蜂鸣声时不播放。
        if (audioSource == null || unavailableBeep == null)
        {
            // 结束播放请求。
            return;
        }

        // 播放一次短促蜂鸣声。
        audioSource.PlayOneShot(unavailableBeep);
    }
}
