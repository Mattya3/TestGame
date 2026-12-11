using UnityEngine;

[DisallowMultipleComponent]
public class SimpleHarmonicMotion : ProgrammedMovementBase
{
    [SerializeField]
    private float amplitude = 1f;

    [SerializeField]
    private float frequency = 1f;

    [SerializeField]
    private Vector2 direction = Vector2.up;

    private Vector2 _normalizedDirection;

    protected override void Awake()
    {
        base.Awake();
        _normalizedDirection = direction.normalized; 
    }

    protected override Vector2 GetNextPosition()
    {
        return InitialPosition + _normalizedDirection * amplitude * Mathf.Sin(2 * Mathf.PI * frequency * ElapsedTime);
    }
}
