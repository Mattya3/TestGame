using System.Collections.Generic;
using UnityEngine;
using static Constants;

public class GroundContactManager : MonoBehaviour
{
    private const float GROUND_MOVE_MARGIN = 1e-1f;

    [SerializeField]
    private Collider2D _groundingCollider;

    [SerializeField]
    private Rigidbody2D _rigidBody;

    [SerializeField, Min(0.0f)]
    private float _maxSnapDistance = 0.15f;

    [SerializeField, Range(0f, 90f)]
    private float _maxSnapAngle = 45f;

    [SerializeField]
    private SurfaceMaterialDatabase _surfaceMaterialDatabase;

    private int _groundLayerMask = 0;
    private float _minSnapNormalDot = 0f;
    private List<ContactPoint2D> _contactPoints = new List<ContactPoint2D>();
    private List<RaycastHit2D> _raycastHits = new List<RaycastHit2D>();

    public struct GroundState
    {
        private static readonly float MIN_FRICTION_NORMAL_Y = 0.70710678f;

        private readonly bool _isSupported;
        private readonly Vector2 _velocity;
        private readonly Vector2 _normal;
        private readonly float _friction;
        private readonly float _staticFriction;
        private readonly float _velocityResponse;
        private readonly Vector2 _deltaVelocityCompensation;

        public GroundState(
            bool isSupported = false,
            Vector2 velocity = default,
            Vector2 normal = default,
            Vector2 deltaVelocityCompensation = default,
            SurfaceMaterial2D surfaceMaterial = null
        )
        {
            _isSupported = isSupported;
            _velocity = velocity;
            _normal = normal;
            _deltaVelocityCompensation = deltaVelocityCompensation;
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
        public Vector2 DeltaVelocityCompensation => _deltaVelocityCompensation;
        public float Friction => IsSteep ? 0f : _friction;
        public float StaticFriction => IsSteep ? 0f : _staticFriction;
        public float VelocityResponse => IsSteep ? 0f : _velocityResponse;
        public bool IsSteep => _normal.y < MIN_FRICTION_NORMAL_Y;
    }

    public struct GroundSnapResult
    {
        private readonly bool _isSnapped;
        private readonly GroundState _groundState;

        public GroundSnapResult(
            bool isSnapped = false,
            GroundState groundState = default
        )
        {
            _isSnapped = isSnapped;
            _groundState = groundState;
        }

        public bool IsSnapped => _isSnapped;
        public GroundState GroundState => _groundState;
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
        _minSnapNormalDot = Mathf.Cos(Mathf.Deg2Rad * _maxSnapAngle);
    }

    public GroundState GetGroundState()
    {
        if (_groundingCollider == null || _rigidBody == null)
            return new GroundState(false);

        _groundingCollider.GetContacts(_contactPoints);
        if (_contactPoints.Count == 0)
            return new GroundState(false);

        Vector2 down = _DownDirection();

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
            var thisVelocity = _rigidBody.linearVelocity;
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
            if (contactYAlongGravity > lowestContactYAlongGravity)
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
            ? groundRigidbody.GetPointVelocity(lowestContact.point)
            : Vector2.zero;
        Vector2 groundNormal = lowestContact.normal;
        Vector2 accelerationCompensation = Vector2.zero;
        if (groundRigidbody?.TryGetComponent<Rigidbody2DExtension>(out var rigidbodyExtension) ?? false)
            accelerationCompensation = rigidbodyExtension.DeltaVelocityCompensation;
        var surfaceMaterial = _surfaceMaterialDatabase.Get(lowestContact.collider.sharedMaterial);
        return new GroundState(true, groundVelocity, groundNormal, accelerationCompensation, surfaceMaterial);
    }

    public GroundSnapResult TrySnapToGround()
    {
        if (_groundingCollider == null || _rigidBody == null)
            return new GroundSnapResult(false);

        Vector2 down = _DownDirection();
        Vector2 up = -down;

        var contactFilter = new ContactFilter2D();
        contactFilter.SetLayerMask(_groundLayerMask);
        contactFilter.useTriggers = false;

        int contactCount = _groundingCollider.Cast(
            down,
            contactFilter,
            _raycastHits,
            _maxSnapDistance,
            ignoreSiblingColliders: true
        );

        bool hasValidContact = false;
        float minDistance = float.PositiveInfinity;
        RaycastHit2D closestHit = default;
        for (int i = 0; i < contactCount; i++)
        {
            var hit = _raycastHits[i];
            if (hit.collider == null)
                continue;
            // 接触点の法線が重力方向と同じ方向を向いている場合は接地していないものとみなす
            if (Vector2.Dot(hit.normal, down) >= 0f)
                continue;
            // 接触点の法線が最大スナップ角度を超えている場合は接地していないものとみなす
            if (Vector2.Dot(hit.normal, up) < _minSnapNormalDot)
                continue;
            // レイヤマスクを使用して、接触点のコライダーが接地可能なレイヤーに属しているかを確認する
            if ((_groundLayerMask & (1 << hit.collider.gameObject.layer)) == 0)
                continue;
            if (hit.distance < minDistance)
            {
                minDistance = hit.distance;
                closestHit = hit;
                hasValidContact = true;
            }
        }

        if (!hasValidContact)
            return new GroundSnapResult(false);

        // 地面へスナップ
        _rigidBody.position += down * closestHit.distance;

        // 地面の加速度補正
        var groundRigidbody = closestHit.rigidbody;
        Vector2 deltaVelocityCompensation = Vector2.zero;
        Rigidbody2DExtension rigidbodyExtension = null;
        groundRigidbody?.TryGetComponent(out rigidbodyExtension);
        if (rigidbodyExtension != null)
            deltaVelocityCompensation = rigidbodyExtension.DeltaVelocityCompensation;

        // スナップ後の速度補正
        Vector2 groundVelocity = groundRigidbody != null
            ? groundRigidbody.GetPointVelocity(closestHit.point)
            : Vector2.zero;
        bool isOnDynamicRigidbody = groundRigidbody != null
            ? groundRigidbody.bodyType == RigidbodyType2D.Dynamic
            : false;
        Vector2 relativeVelocity = _rigidBody.linearVelocity - groundVelocity;
        float normalVelocity = Vector2.Dot(relativeVelocity, closestHit.normal);
        if (normalVelocity > 0f)
        {
            var speed = relativeVelocity.magnitude;
            relativeVelocity -= closestHit.normal * normalVelocity;
            if (relativeVelocity.sqrMagnitude > 1e-6f && !isOnDynamicRigidbody)
                relativeVelocity = relativeVelocity.normalized * speed;
            _rigidBody.linearVelocity = relativeVelocity + groundVelocity;
        }

        var surfaceMaterial = _surfaceMaterialDatabase.Get(closestHit.collider.sharedMaterial);
        var newGroundState = new GroundState(true, groundVelocity, closestHit.normal, deltaVelocityCompensation, surfaceMaterial);
        return new GroundSnapResult(true, newGroundState);
    }

    private Vector2 _DownDirection()
    {
        return (Physics2D.gravity * _rigidBody.gravityScale).normalized;
    }
}
