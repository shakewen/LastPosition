/*
 * 验证正式远程与近战敌人的基础状态切换及静态导航移动请求。
 */
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class RangedEnemyBrainTests
{
    [Test]
    public void FixedTick_WhenTargetIsInsideMinimumDistance_RetreatsUntilExitDistance()
    {
        Type brainType = Type.GetType("RangedEnemyBrain, LastPosition.Runtime");
        Assert.That(brainType, Is.Not.Null);

        BrainSetup setup = CreateRangedSetup(brainType, 3f);
        try
        {
            InvokeFixedTick(setup.Brain, 0.02f);
            Assert.That(GetStateName(setup.Brain), Is.EqualTo("Retreat"));

            setup.Target.position = new Vector2(4.2f, 0f);
            InvokeFixedTick(setup.Brain, 0.02f);

            Assert.That(GetStateName(setup.Brain), Is.Not.EqualTo("Retreat"));
        }
        finally
        {
            setup.Destroy();
        }
    }

    [Test]
    public void FixedTick_WhenTargetIsOutsideAttackRange_EntersChase()
    {
        Type brainType = Type.GetType("RangedEnemyBrain, LastPosition.Runtime");
        Assert.That(brainType, Is.Not.Null);

        BrainSetup setup = CreateRangedSetup(brainType, 9f);
        try
        {
            InvokeFixedTick(setup.Brain, 0.02f);

            Assert.That(GetStateName(setup.Brain), Is.EqualTo("Chase"));
            Assert.That((bool)setup.Brain.GetType().GetProperty("WeaponIsAllowedToAttack").GetValue(setup.Brain), Is.False);
        }
        finally
        {
            setup.Destroy();
        }
    }

    [Test]
    public void FixedTick_WhenTargetIsVisibleInsideAttackRange_AllowsWeaponAttack()
    {
        Type brainType = Type.GetType("RangedEnemyBrain, LastPosition.Runtime");
        Assert.That(brainType, Is.Not.Null);

        BrainSetup setup = CreateRangedSetup(brainType, 5f);
        try
        {
            InvokeFixedTick(setup.Brain, 0.02f);

            Assert.That(GetStateName(setup.Brain), Is.EqualTo("Attack"));
            Assert.That((bool)setup.Brain.GetType().GetProperty("WeaponIsAllowedToAttack").GetValue(setup.Brain), Is.True);
        }
        finally
        {
            setup.Destroy();
        }
    }

    [Test]
    public void FixedTick_WhenLineOfSightHasNoDuplicateProfile_UsesBrainProfile()
    {
        Type brainType = Type.GetType("RangedEnemyBrain, LastPosition.Runtime");
        Assert.That(brainType, Is.Not.Null);

        BrainSetup setup = CreateRangedSetup(brainType, 5f);
        try
        {
            InvokeFixedTick(setup.Brain, 0.02f);

            Assert.That(GetStateName(setup.Brain), Is.EqualTo("Attack"));
            Assert.That((bool)setup.Brain.GetType().GetProperty("WeaponIsAllowedToAttack").GetValue(setup.Brain), Is.True);
        }
        finally
        {
            setup.Destroy();
        }
    }

    [Test]
    public void FixedTick_WhenTargetIsReachable_RequestsStaticWaypointForPursuit()
    {
        Type pursuitType = Type.GetType("PursuitEnemyBrain, LastPosition.Runtime");
        Assert.That(pursuitType, Is.Not.Null);

        GameObject enemyObject = new GameObject("MeleeEnemy");
        GameObject targetObject = new GameObject("Target");
        GameObject navigationObject = new GameObject("Navigation");
        EnemyProfile profile = ScriptableObject.CreateInstance<EnemyProfile>();
        try
        {
            targetObject.transform.position = new Vector2(-7.5f, -5.5f);
            Rigidbody2D body = enemyObject.AddComponent<Rigidbody2D>();
            enemyObject.transform.position = new Vector2(-8.5f, -5.5f);
            EnemyBodyMotor motor = enemyObject.AddComponent<EnemyBodyMotor>();
            EnemyRuntime runtime = enemyObject.AddComponent<EnemyRuntime>();
            SetField(runtime, "profile", profile);
            StaticAStarNavigation navigation = navigationObject.AddComponent<StaticAStarNavigation>();
            runtime.Configure(targetObject.transform, navigation);
            Component pursuit = enemyObject.AddComponent(pursuitType);
            SetField(pursuit, "runtime", runtime);
            SetField(pursuit, "motor", motor);

            InvokeFixedTick(pursuit, 0.02f);
            InvokePrivate(motor, "FixedUpdate");

            Assert.That(body.velocity.x, Is.GreaterThan(0f));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(profile);
            UnityEngine.Object.DestroyImmediate(navigationObject);
            UnityEngine.Object.DestroyImmediate(targetObject);
            UnityEngine.Object.DestroyImmediate(enemyObject);
        }
    }

    private static BrainSetup CreateRangedSetup(Type brainType, float targetDistance)
    {
        Type weaponType = Type.GetType("EnemyRangedWeapon, LastPosition.Runtime");
        Assert.That(weaponType, Is.Not.Null);

        GameObject enemyObject = new GameObject("RangedEnemy");
        GameObject targetObject = new GameObject("Target");
        GameObject navigationObject = new GameObject("Navigation");
        EnemyProfile enemyProfile = ScriptableObject.CreateInstance<EnemyProfile>();
        EnemyKitingProfile kiting = ScriptableObject.CreateInstance<EnemyKitingProfile>();
        targetObject.transform.position = new Vector2(targetDistance, 0f);
        enemyObject.AddComponent<Rigidbody2D>();
        EnemyBodyMotor motor = enemyObject.AddComponent<EnemyBodyMotor>();
        EnemyRuntime runtime = enemyObject.AddComponent<EnemyRuntime>();
        SetField(runtime, "profile", enemyProfile);
        StaticAStarNavigation navigation = navigationObject.AddComponent<StaticAStarNavigation>();
        runtime.Configure(targetObject.transform, navigation);
        EnemyLineOfSight lineOfSight = enemyObject.AddComponent<EnemyLineOfSight>();
        SetField(kiting, "lineOfSightMask", (LayerMask)0);
        Component weapon = enemyObject.AddComponent(weaponType);
        Component brain = enemyObject.AddComponent(brainType);
        SetField(brain, "runtime", runtime);
        SetField(brain, "kiting", kiting);
        SetField(brain, "motor", motor);
        SetField(brain, "lineOfSight", lineOfSight);
        SetField(brain, "weapon", weapon);
        return new BrainSetup(enemyObject, targetObject, navigationObject, enemyProfile, kiting, brain);
    }

    private static void InvokeFixedTick(Component component, float deltaTime)
    {
        MethodInfo method = component.GetType().GetMethod("FixedTick");
        Assert.That(method, Is.Not.Null);
        method.Invoke(component, new object[] { deltaTime });
    }

    private static void InvokePrivate(object target, string methodName)
    {
        MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(method, Is.Not.Null);
        method.Invoke(target, null);
    }

    private static string GetStateName(Component brain)
    {
        PropertyInfo state = brain.GetType().GetProperty("State");
        Assert.That(state, Is.Not.Null);
        return state.GetValue(brain).ToString();
    }

    private static void SetField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"Missing field: {fieldName}");
        field.SetValue(target, value);
    }

    private sealed class BrainSetup
    {
        private readonly GameObject enemyObject;
        private readonly GameObject targetObject;
        private readonly GameObject navigationObject;
        private readonly EnemyProfile enemyProfile;
        private readonly EnemyKitingProfile kiting;

        public BrainSetup(GameObject enemyObject, GameObject targetObject, GameObject navigationObject, EnemyProfile enemyProfile, EnemyKitingProfile kiting, Component brain)
        {
            this.enemyObject = enemyObject;
            this.targetObject = targetObject;
            this.navigationObject = navigationObject;
            this.enemyProfile = enemyProfile;
            this.kiting = kiting;
            Brain = brain;
        }

        public Component Brain { get; }
        public Transform Target => targetObject.transform;

        public void Destroy()
        {
            UnityEngine.Object.DestroyImmediate(kiting);
            UnityEngine.Object.DestroyImmediate(enemyProfile);
            UnityEngine.Object.DestroyImmediate(navigationObject);
            UnityEngine.Object.DestroyImmediate(targetObject);
            UnityEngine.Object.DestroyImmediate(enemyObject);
        }
    }
}
