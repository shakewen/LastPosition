/*
 * 验证敌人仅在持续堵塞达到阈值后才进入短暂让行状态。
 */
using System;
using System.Reflection;
using NUnit.Framework;

public sealed class EnemyYieldStateTests
{
    [Test]
    public void Tick_WhenSpeedStaysBelowThresholdUntilTimeout_StartsOneYield()
    {
        Type stateType = Type.GetType("EnemyYieldState, LastPosition.Runtime");
        Type settingsType = Type.GetType("EnemyYieldSettings, LastPosition.Runtime");
        Assert.That(stateType, Is.Not.Null);
        Assert.That(settingsType, Is.Not.Null);

        object state = Activator.CreateInstance(stateType);
        object settings = Activator.CreateInstance(settingsType, 0.6f, 0.05f, 0.2f, 0.25f);
        MethodInfo tick = stateType.GetMethod("Tick");
        PropertyInfo isYielding = stateType.GetProperty("IsYielding");
        Assert.That(tick, Is.Not.Null);
        Assert.That(isYielding, Is.Not.Null);

        tick.Invoke(state, new object[] { true, 0f, 0.59f, settings });
        Assert.That((bool)isYielding.GetValue(state), Is.False);

        tick.Invoke(state, new object[] { true, 0f, 0.01f, settings });
        Assert.That((bool)isYielding.GetValue(state), Is.True);
    }

    [Test]
    public void Tick_WhenYieldDurationExpires_LeavesYieldAndStartsRetryInterval()
    {
        Type stateType = Type.GetType("EnemyYieldState, LastPosition.Runtime");
        Type settingsType = Type.GetType("EnemyYieldSettings, LastPosition.Runtime");
        Assert.That(stateType, Is.Not.Null);
        Assert.That(settingsType, Is.Not.Null);

        object state = Activator.CreateInstance(stateType);
        object settings = Activator.CreateInstance(settingsType, 0.1f, 0.05f, 0.2f, 0.25f);
        MethodInfo tick = stateType.GetMethod("Tick");
        PropertyInfo isYielding = stateType.GetProperty("IsYielding");

        tick.Invoke(state, new object[] { true, 0f, 0.1f, settings });
        tick.Invoke(state, new object[] { true, 0f, 0.2f, settings });

        Assert.That((bool)isYielding.GetValue(state), Is.False);
    }
}
