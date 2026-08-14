/*
 * 作为正式敌人唯一的刚体速度写入入口，并保持二维物理移动稳定。
 */
using UnityEngine;

public sealed class EnemyBodyMotor : MonoBehaviour
{
    private Rigidbody2D body;
    private Vector2 desiredVelocity;

    public float ActualSpeed => body == null ? 0f : body.velocity.magnitude;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        if (body == null)
        {
            enabled = false;
            return;
        }

        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    public void SetDesiredVelocity(Vector2 value)
    {
        desiredVelocity = value;
    }

    public void Stop()
    {
        desiredVelocity = Vector2.zero;
    }

    private void FixedUpdate()
    {
        if (body != null)
        {
            body.velocity = desiredVelocity;
        }
    }
}
