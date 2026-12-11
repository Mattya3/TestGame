using UnityEngine;

[DisallowMultipleComponent]
public class SimpleHarmonicMotion : ProgrammedMovementBase
{
    [SerializeField, Min(0f)]
    private float _amplitude = 1f;

    [SerializeField, Min(1e-3f)]
    private float _period = 1f;

    [SerializeField]
    private float _timeOffset = 0f;

    [SerializeField]
    private Vector2 _direction = Vector2.up;

    private Vector2 _normalizedDirection;

    protected override void Awake()
    {
        base.Awake();
        _normalizedDirection = _direction.normalized;
    }

    protected override Vector2 GetNextPosition()
    {
        return InitialPosition
            + _normalizedDirection
                * _amplitude
                * Mathf.Sin(2 * Mathf.PI * (ElapsedTime + _timeOffset) / _period);
    }

    private void OnDrawGizmosSelected()
    {
        if (!Application.isEditor)
            return;

        Vector2 start = (Vector2)transform.position - _direction.normalized * _amplitude;
        Vector2 end = (Vector2)transform.position + _direction.normalized * _amplitude;

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(start, end);
        Gizmos.DrawWireSphere(start, 0.1f);
        Gizmos.DrawWireSphere(end, 0.1f);
    }
}
