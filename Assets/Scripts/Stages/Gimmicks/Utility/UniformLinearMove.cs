using UnityEngine;

public class UniformLinearMove : ProgrammedMovementBase
{
    [SerializeField]
    private float _moveSpeed;

    [SerializeField]
    private Vector2 _direction = Vector2.right;

    private Vector2 _normalizedDirection;

    protected override void Awake()
    {
        base.Awake();
        _normalizedDirection = _direction.normalized;
    }

    protected override Vector2 GetNextPosition()
    {
        return InitialPosition + _normalizedDirection * _moveSpeed * ElapsedTime;
    }
}
