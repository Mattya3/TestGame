using UnityEngine;
using static Constants;

public class GroundDetector : MonoBehaviour
{
    private const float GROUND_CHECK_THICKNESS = 5e-2f;
    private const float GROUND_MOVE_MARGIN = 1e-2f;

    [SerializeField]
    private Collider2D _groundingCollider;

    [SerializeField]
    private Rigidbody2D _rigidBody;

    [SerializeField]
    private SurfaceMaterialDatabase _surfaceMaterialDatabase;

    private int _groundLayerMask = 0;

    public struct GroundState
    {
        private static readonly float MIN_FRICTION_NORMAL_Y = 0.70710678f;

        private readonly bool _isGrounded;
        private readonly Vector2 _velocity;
        private readonly Vector2 _normal;
        private readonly float _friction;
        private readonly float _staticFriction;
        private readonly float _velocityResponse;

        public GroundState(
            bool isGrounded = false,
            Vector2 velocity = default,
            Vector2 normal = default,
            SurfaceMaterial2D surfaceMaterial = null
        )
        {
            _isGrounded = isGrounded;
            _velocity = velocity;
            _normal = normal;
            if (surfaceMaterial == null)
            {
                _friction = 0f;
                _staticFriction = 0f;
                _velocityResponse = 0f;
                return;
            }
            _friction = surfaceMaterial.Friction;
            _staticFriction = surfaceMaterial.StaticFriction;
            _velocityResponse = surfaceMaterial.VelocityResponse;
        }

        public bool IsGrounded => _isGrounded;
        public Vector2 Velocity => _velocity;
        public Vector2 Normal => _normal;
        public float Friction => IsSteep ? 0f : _friction;
        public float StaticFriction => IsSteep ? 0f : _staticFriction;
        public float VelocityResponse => IsSteep ? 0f : _velocityResponse;
        public bool IsSteep => _normal.y < MIN_FRICTION_NORMAL_Y;
    }

    private void Awake()
    {
        if (_groundingCollider == null)
        {
            _groundingCollider = GetComponentInChildren<Collider2D>();
            if (_groundingCollider == null)
            {
                Debug.LogError(
                    "Grounding Collider2D component not found on GroundDetector GameObject or its children."
                );
                enabled = false;
                return;
            }
        }
        if (_rigidBody == null)
        {
            _rigidBody = GetComponent<Rigidbody2D>();
            if (_rigidBody == null)
            {
                Debug.LogError("Rigidbody2D component not found on GroundDetector GameObject.");
                enabled = false;
                return;
            }
        }
        if (_surfaceMaterialDatabase == null)
        {
            Debug.LogError("SurfaceMaterialDatabase not assigned on GroundDetector GameObject.");
            enabled = false;
            return;
        }

        _groundLayerMask = LayerMask.GetMask(Layers.SOLID);
    }

    public GroundState GetGroundState()
    {
        if (_groundingCollider == null || _rigidBody == null)
            return new GroundState(false);

        RaycastHit2D hit = _GetValidGroundHit();
        if (hit.collider == null)
            return new GroundState(false);

        Rigidbody2D groundRigidbody = hit.collider.attachedRigidbody;
        Vector2 groundVelocity =
            groundRigidbody != null
                ? groundRigidbody.GetPointVelocity(
                    _groundingCollider.bounds.center
                        + Vector3.down * _groundingCollider.bounds.extents.y
                )
                : Vector2.zero;
        Vector2 groundNormal = hit.normal;
        var surfaceMaterial = _surfaceMaterialDatabase.Get(hit.collider.sharedMaterial);
        return new GroundState(true, groundVelocity, groundNormal, surfaceMaterial);
    }

    private RaycastHit2D _GetValidGroundHit()
    {
        RaycastHit2D hit = _GroundCheck();
        if (hit.collider == null)
            return hit;

        Rigidbody2D groundRigidbody = hit.collider.attachedRigidbody;
        if (groundRigidbody == null)
            return hit;

        float groundVelocityY = groundRigidbody
            .GetPointVelocity(_groundingCollider.bounds.center)
            .y;
        float relativeVy = _rigidBody.linearVelocity.y - groundVelocityY;

        // 相対上向き速度が閾値（GROUND_MOVE_MARGIN）を上回る場合は接地していないものとみなす
        if (relativeVy > GROUND_MOVE_MARGIN)
            return default;
        return hit;
    }

    private RaycastHit2D _GroundCheck()
    {
        Bounds bounds = _groundingCollider.bounds;
        Vector2 origin = new Vector2(bounds.center.x, bounds.min.y);
        Vector2 boxSize = new Vector2(bounds.size.x, GROUND_CHECK_THICKNESS);
        return Physics2D.BoxCast(
            origin,
            boxSize,
            0f,
            Vector2.down,
            GROUND_CHECK_THICKNESS,
            _groundLayerMask
        );
    }
}
