using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-100)]
public abstract class ProgrammedMovementBase : MonoBehaviour
{
    private Rigidbody2D _rigidbody;
    private float _elapsedTime;
    private Vector2 _initialPosition;

    protected virtual void Awake()
    {
        _initialPosition = new Vector2(transform.position.x, transform.position.y);

        TryGetComponent<Rigidbody2D>(out _rigidbody);
        if (_rigidbody != null && _rigidbody.bodyType != RigidbodyType2D.Kinematic)
        {
            Debug.LogWarning("Rigidbody2D must be set to Kinematic for ProgrammedMovementBase.");
            _rigidbody.bodyType = RigidbodyType2D.Kinematic;
        }
    }

    protected virtual void Start()
    {
        _elapsedTime = 0f;
        if (_rigidbody != null)
            _rigidbody.position = GetNextPosition();
        else
            transform.position = new Vector3(
                GetNextPosition().x,
                GetNextPosition().y,
                transform.position.z
            );
    }

    protected virtual void FixedUpdate()
    {
        _elapsedTime += Time.fixedDeltaTime;
        _MoveTo(GetNextPosition());
    }

    protected virtual void OnDisable()
    {
        if (_rigidbody != null)
            _rigidbody.linearVelocity = Vector2.zero;
    }

    protected abstract Vector2 GetNextPosition();

    protected Vector2 InitialPosition => _initialPosition;
    protected float ElapsedTime => _elapsedTime;

    private void _MoveTo(Vector2 position)
    {
        if (_rigidbody != null)
        {
            var currentPosition = _rigidbody.position;
            var displacement = position - currentPosition;
            _rigidbody.linearVelocity = displacement / Time.fixedDeltaTime;
        }
        else
        {
            transform.position = new Vector3(position.x, position.y, transform.position.z);
        }
    }
}
