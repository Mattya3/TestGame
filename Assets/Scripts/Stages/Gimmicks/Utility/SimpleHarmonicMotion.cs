using UnityEngine;

public class SimpleHarmonicMotion : MonoBehaviour
{
    [SerializeField]
    private float amplitude = 1f;

    [SerializeField]
    private float frequency = 1f;

    [SerializeField]
    private Vector3 direction = Vector3.up;

    private float _elapsedTime;
    private Vector3 _normalizedDirection;
    private Vector3 _initialPosition;

    void Awake()
    {
        _initialPosition = transform.position;
        _normalizedDirection = direction.normalized; 
    }

    void FixedUpdate()
    {
        _elapsedTime += Time.fixedDeltaTime;
        transform.position = _initialPosition + _normalizedDirection * amplitude * Mathf.Sin(2 * Mathf.PI * frequency * _elapsedTime);
    }
}
