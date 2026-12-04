using UnityEngine;
using static Constants;

public class GroundDetector : MonoBehaviour
{
    private const float GROUND_CHECK_THICKNESS = 5e-3f;
    private const float GROUND_MOVE_MARGIN = 1e-3f;

    [SerializeField]
    private Collider2D _groundingCollider;

    [SerializeField]
    private Rigidbody2D _rigidBody;

    public struct GroundState
    {
        private readonly bool _isGrounded;
        private readonly Vector2 _groundVelocity;
        private readonly Vector2 _groundNormal;
        private readonly float _groundFriction;

        public GroundState(bool isGrounded=false, Vector2 groundVelocity=default, Vector2 groundNormal=default, float groundFriction=0f)
        {
            _isGrounded = isGrounded;
            _groundVelocity = groundVelocity;
            _groundNormal = groundNormal;
            _groundFriction = groundFriction;
        }

        public bool IsGrounded => _isGrounded;
        public Vector2 GroundVelocity => _groundVelocity;
        public Vector2 GroundNormal => _groundNormal;
        public float GroundFriction => _groundFriction;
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
    }

    public bool IsGrounded()
    {
        return _GetValidGroundHit(Layers.SOLID, Layers.PLAYER).collider != null;
    }

    public GroundState GetGroundState()
    {
        RaycastHit2D hit = _GetValidGroundHit(Layers.SOLID, Layers.PLAYER);
        if (hit.collider == null)
            return new GroundState(false);

        Rigidbody2D groundRigidbody = hit.collider.attachedRigidbody;
        Vector2 groundVelocity = groundRigidbody != null
            ? groundRigidbody.GetPointVelocity(_groundingCollider.bounds.center + Vector3.down * _groundingCollider.bounds.extents.y)
            : Vector2.zero;
        Vector2 groundNormal = hit.normal;
        float groundFriction = hit.collider.sharedMaterial != null
            ? hit.collider.sharedMaterial.friction
            : 0f;
        return new GroundState(true, groundVelocity, groundNormal, groundFriction);
    }

    public Vector2 GetGroundVelocity()
    {
        RaycastHit2D hit = _GetValidGroundHit(Layers.PLAYER);
        if (hit.collider == null || hit.collider.attachedRigidbody == null)
            return Vector2.zero;

        Rigidbody2D groundRigidbody = hit.collider.attachedRigidbody;
        return groundRigidbody.GetPointVelocity(_groundingCollider.bounds.center);
    }

    private RaycastHit2D _GetValidGroundHit(params string[] layerNames)
    {
        RaycastHit2D hit = _GroundCheck(layerNames);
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

    private RaycastHit2D _GroundCheck(params string[] layerNames)
    {
        Bounds bounds = _groundingCollider.bounds;
        Vector2 origin = new Vector2(bounds.center.x, bounds.min.y - GROUND_CHECK_THICKNESS * 2);
        Vector2 boxSize = new Vector2(bounds.size.x, GROUND_CHECK_THICKNESS);
        int mask = LayerMask.GetMask(layerNames);
        return Physics2D.BoxCast(origin, boxSize, 0f, Vector2.down, GROUND_CHECK_THICKNESS, mask);
    }
}
