using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[DefaultExecutionOrder(1000)]
public class Rigidbody2DExtension : MonoBehaviour
{
    private Rigidbody2D _rigidbody;
    private Vector2 _deltaVelocityCompensation = Vector2.zero;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody2D>();
    }

    private void FixedUpdate()
    {
        // フレーム終わりにリセット
        _deltaVelocityCompensation = Vector2.zero;
    }

    public void Accelerate(Vector2 deltaVelocity, Vector2 compensation = default)
    {
        _rigidbody.AddForce((deltaVelocity + compensation) * _rigidbody.mass, ForceMode2D.Impulse);
        _deltaVelocityCompensation += compensation; // そのフレーム内での補正項を累積
    }

    public Vector2 DeltaVelocityCompensation => _deltaVelocityCompensation;
}
