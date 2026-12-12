using System.Collections.Generic;
using UnityEngine;
using static Constants;

public class GroundDetector : MonoBehaviour
{
    private const float GROUND_MOVE_MARGIN = 1e-1f;

    [SerializeField]
    private Collider2D _groundingCollider;

    [SerializeField]
    private Rigidbody2D _rigidBody;

    [SerializeField]
    private SurfaceMaterialDatabase _surfaceMaterialDatabase;

    private int _groundLayerMask = 0;
    private List<ContactPoint2D> _contactPoints = new List<ContactPoint2D>();

    public struct GroundState
    {
        private static readonly float MIN_FRICTION_NORMAL_Y = 0.70710678f;

        private readonly bool _isSupported;
        private readonly Vector2 _velocity;
        private readonly Vector2 _normal;
        private readonly float _friction;
        private readonly float _staticFriction;
        private readonly float _velocityResponse;

        public GroundState(
            bool isSupported = false,
            Vector2 velocity = default,
            Vector2 normal = default,
            SurfaceMaterial2D surfaceMaterial = null
        )
        {
            _isSupported = isSupported;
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

        public bool IsSupported => _isSupported;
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

        _groundingCollider.GetContacts(_contactPoints);
        if (_contactPoints.Count == 0)
            return new GroundState(false);

        Vector2 down = (Physics2D.gravity * _rigidBody.gravityScale).normalized;

        bool hasValidContact = false;
        ContactPoint2D lowestContact = _contactPoints[0];
        float lowestContactYAlongGravity = Vector2.Dot(lowestContact.point, down);

        foreach (var contact in _contactPoints)
        {
            // 自分自身のコライダーとの接触は無視
            if (contact.rigidbody == _rigidBody)
                continue;

            // 接触点の法線が重力方向と同じ方向を向いている場合は接地していないものとみなす
            if (Vector2.Dot(contact.normal, down) >= 0f)
                continue;

            // 接点間が離れる方向に速度がある場合は接地していないものとみなす
            var thisVelocity = _rigidBody.GetPointVelocity(contact.point);
            var otherVelocity = contact.rigidbody != null
                ? contact.rigidbody.GetPointVelocity(contact.point)
                : Vector2.zero;
            Vector2 relativeVelocity = thisVelocity - otherVelocity;
            float relativeVelocityAlongNormal = Vector2.Dot(relativeVelocity, contact.normal);
            if (relativeVelocityAlongNormal > GROUND_MOVE_MARGIN)
                continue;

            // レイヤマスクを使用して、接触点のコライダーが接地可能なレイヤーに属しているかを確認する
            if ((_groundLayerMask & (1 << contact.collider.gameObject.layer)) == 0)
                continue;

            // 接触点のY座標が最も低い接触点を選択する
            var contactYAlongGravity = Vector2.Dot(contact.point, down);
            if (contactYAlongGravity < lowestContactYAlongGravity)
            {
                lowestContact = contact;
                lowestContactYAlongGravity = contactYAlongGravity;
            }
            hasValidContact = true;
        }

        if (!hasValidContact)
            return new GroundState(false);

        Rigidbody2D groundRigidbody = lowestContact.rigidbody;
        Vector2 groundVelocity = groundRigidbody != null
            ? groundRigidbody.GetPointVelocity(_groundingCollider.bounds.center)
            : Vector2.zero;
        Vector2 groundNormal = lowestContact.normal;
        var surfaceMaterial = _surfaceMaterialDatabase.Get(lowestContact.collider.sharedMaterial);
        return new GroundState(true, groundVelocity, groundNormal, surfaceMaterial);
    }
}
