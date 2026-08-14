/*
 * 将敌人子物体 Trigger 的接触事件转发为一次由运行时数值决定的玩家伤害。
 */
using UnityEngine;

public sealed class EnemyContactHitbox : MonoBehaviour
{
    [Header("敌人运行时配置")]
    [SerializeField] private EnemyRuntime runtime;

    private void OnTriggerEnter2D(Collider2D other)
    {
        ProcessTrigger(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        ProcessTrigger(other);
    }

    public bool ProcessTrigger(Collider2D other)
    {
        PlayerHealth health = other == null ? null : other.GetComponentInParent<PlayerHealth>();
        if (health == null || runtime == null)
        {
            return false;
        }

        return health.TryTakeDamage(runtime.ContactDamage);
    }
}
