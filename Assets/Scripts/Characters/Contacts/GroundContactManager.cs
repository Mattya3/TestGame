using System.Collections.Generic;
using UnityEngine;
using static Constants;

public class GroundContactManager : ContactManagerBase
{
    private const float STEEP_NORMAL_DOT_THRESHOLD = 0.70710678f; // cos(45 degrees)
    private const float SUPPORT_NORMAL_DOT_LIMIT = 0.17364818f; // cos(80 degrees)

    [SerializeField]
    private Collider2D _groundingCollider;

    [SerializeField, Min(0.0f)]
    private float _maxSnapDistance = 0.15f;

    [SerializeField, Range(0f, 90f)]
    private float _maxSnapAngle = 45f;

    [SerializeField]
    private SurfaceMaterialDatabase _surfaceMaterialDatabase;

    private int _groundLayerMask = 0;
    private float _minSnapNormalDot = 0f;
    private List<RaycastHit2D> _raycastHits = new List<RaycastHit2D>();
    private List<GroundContact> _groundContacts = new List<GroundContact>();

    public struct GroundContact
    {
        private readonly Vector2 _point;
        private readonly Vector2 _normal;
        private readonly Collider2D _collider;
        private readonly Rigidbody2D _rigidbody;

        public GroundContact(Vector2 point, Vector2 normal, Collider2D collider)
        {
            _point = point;
            _normal = normal;
            _collider = collider;
            _rigidbody = collider.attachedRigidbody;
        }

        public void AddForce(Vector2 force)
        {
            if (_rigidbody == null)
                return;
            _rigidbody.AddForceAtPosition(force, _point);
        }

        public Rigidbody2D Rigidbody => _rigidbody;
        public Collider2D Collider => _collider;
        public bool HasRigidbody => _rigidbody != null;
    }

    public struct GroundState
    {
        private static readonly List<GroundContact> EmptyGroundContacts = new List<GroundContact>();

        private readonly bool _isSupported;
        private readonly Vector2 _velocity;
        private readonly Vector2 _normal;
        private readonly Vector2 _tangent;
        private readonly bool _isSteep;
        private readonly float _friction;
        private readonly List<GroundContact> _groundContacts;
        private readonly bool _isSupportedFromFeet;

        public GroundState(
            bool isSupported = false,
            Vector2 velocity = default,
            Vector2 normal = default,
            Vector2 upVector = default,
            float friction = 0f,
            List<GroundContact> groundContacts = null,
            bool isSupportedFromFeet = true
        )
        {
            _isSupported = isSupported;
            _velocity = velocity;
            _normal = normal;
            _tangent = new Vector2(_normal.y, -_normal.x);
            if (Vector2.Dot(_normal, upVector) < 0f)
                _tangent = -_tangent;
            _isSteep = Vector2.Dot(_normal, upVector) < STEEP_NORMAL_DOT_THRESHOLD;
            _friction = friction;
            _groundContacts = groundContacts ?? EmptyGroundContacts;
            _isSupportedFromFeet = isSupportedFromFeet;
        }

        public bool IsSupported => _isSupported;
        public Vector2 Velocity => _velocity;
        public Vector2 Normal => _normal;
        public Vector2 Tangent => _tangent;
        public float Friction => IsSteep ? 0f : _friction;

        /// <summary>
        /// 接地点の情報を取得する．
        /// GroundContactManager内のフィールドを参照するため，次回取得までのみ有効であることに注意．
        /// また，取得した接地点の情報は読み取り専用であることに注意．
        /// </summary>
        public IReadOnlyCollection<GroundContact> GroundContacts => _groundContacts;
        public bool IsSteep => _isSteep;
        public bool IsSupportedFromFeet => _isSupportedFromFeet;

        public bool IsRegularFlatGround => IsSupported && !IsSteep && IsSupportedFromFeet;
    }

    public struct GroundSnapResult
    {
        private readonly bool _isSnapped;
        private readonly GroundState _groundState;

        public GroundSnapResult(bool isSnapped = false, GroundState groundState = default)
        {
            _isSnapped = isSnapped;
            _groundState = groundState;
        }

        public bool IsSnapped => _isSnapped;
        public GroundState GroundState => _groundState;
    }

    private void Awake()
    {
        if (!InitializeContactComponents(ref _groundingCollider, "Grounding", "GroundDetector"))
            return;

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
        if (_groundingCollider == null || Rigidbody == null)
            return new GroundState(false);

        _groundingCollider.GetContacts(ContactPoints);
        if (ContactPoints.Count == 0)
            return _TryFindSupportingContacts();

        Vector2 meanGroundVelocity = Vector2.zero;
        Vector2 meanGroundNormal = Vector2.zero;
        float meanFriction = 0f;
        int validContactCount = _CountValidContacts(
            out meanGroundVelocity,
            out meanGroundNormal,
            out meanFriction
        );
        if (validContactCount == 0)
            return _TryFindSupportingContacts();

        return new GroundState(
            true,
            meanGroundVelocity,
            meanGroundNormal,
            UpDirection(),
            meanFriction,
            _groundContacts,
            true
        );
    }

    private GroundState _TryFindSupportingContacts()
    {
        Rigidbody.GetContacts(ContactPoints);
        if (ContactPoints.Count == 0)
            return new GroundState(false);

        Vector2 meanGroundVelocity = Vector2.zero;
        Vector2 meanGroundNormal = Vector2.zero;
        float meanFriction = 0f;
        int validContactCount = _CountValidContacts(
            out meanGroundVelocity,
            out meanGroundNormal,
            out meanFriction
        );
        if (validContactCount == 0)
            return new GroundState(false);

        return new GroundState(
            true,
            meanGroundVelocity,
            meanGroundNormal,
            UpDirection(),
            meanFriction,
            _groundContacts,
            false
        );
    }

    private bool _IsValidContact(ContactPoint2D contact, Vector2 down)
    {
        // 自分自身のコライダーとの接触は無視
        if (contact.rigidbody == Rigidbody)
            return false;
        // 接触点の法線が重力方向と同じ方向を向いている場合は無視
        if (Vector2.Dot(contact.normal, down) >= -SUPPORT_NORMAL_DOT_LIMIT)
            return false;
        // 接点間が離れる方向に速度がある場合は無視
        if (IsMovingApart(contact))
            return false;
        // 接触点のコライダーが接地可能なレイヤーに属しているかを確認
        if (!IsInLayerMask(contact.collider, _groundLayerMask))
            return false;
        return true;
    }

    private int _CountValidContacts(
        out Vector2 meanGroundVelocity,
        out Vector2 meanGroundNormal,
        out float meanFriction
    )
    {
        meanGroundVelocity = Vector2.zero;
        meanGroundNormal = Vector2.zero;
        meanFriction = 0f;
        _groundContacts.Clear();

        Vector2 down = DownDirection();
        int validContactCount = 0;

        foreach (var contact in ContactPoints)
        {
            if (!_IsValidContact(contact, down))
                continue;

            meanGroundVelocity +=
                contact.rigidbody != null
                    ? contact.rigidbody.GetPointVelocity(contact.point)
                    : Vector2.zero;
            var normalWeight = Mathf.Max(contact.normalImpulse, 1e-3f);
            meanGroundNormal += contact.normal * normalWeight;
            meanFriction += contact.friction;
            _groundContacts.Add(new GroundContact(contact.point, contact.normal, contact.collider));
            validContactCount++;
        }

        if (validContactCount == 0)
            return 0;

        meanGroundVelocity /= validContactCount;
        meanGroundNormal.Normalize();
        meanFriction /= validContactCount;

        return validContactCount;
    }

    public GroundSnapResult TrySnapToGround()
    {
        if (_groundingCollider == null || Rigidbody == null)
            return new GroundSnapResult(false);

        Vector2 down = DownDirection();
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
        _groundContacts.Clear();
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
            if (!IsInLayerMask(hit.collider, _groundLayerMask))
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
        Rigidbody.position += down * closestHit.distance;

        // スナップ後の速度補正
        var groundRigidbody = closestHit.rigidbody;
        Vector2 groundVelocity =
            groundRigidbody != null
                ? groundRigidbody.GetPointVelocity(closestHit.point)
                : Vector2.zero;
        bool isOnDynamicRigidbody =
            groundRigidbody != null ? groundRigidbody.bodyType == RigidbodyType2D.Dynamic : false;
        Vector2 relativeVelocity = Rigidbody.linearVelocity - groundVelocity;
        float normalVelocity = Vector2.Dot(relativeVelocity, closestHit.normal);
        if (normalVelocity > 0f)
        {
            var speed = relativeVelocity.magnitude;
            relativeVelocity -= closestHit.normal * normalVelocity;
            if (relativeVelocity.sqrMagnitude > 1e-6f && !isOnDynamicRigidbody)
                relativeVelocity = relativeVelocity.normalized * speed;
            Rigidbody.linearVelocity = relativeVelocity + groundVelocity;
        }

        _groundContacts.Add(
            new GroundContact(closestHit.point, closestHit.normal, closestHit.collider)
        );
        var newGroundState = new GroundState(
            true,
            groundVelocity,
            closestHit.normal,
            UpDirection(),
            _GetSurfaceFriction(closestHit, _groundingCollider),
            _groundContacts,
            true
        );
        return new GroundSnapResult(true, newGroundState);
    }

    private static bool _IsPlatformSide(PlatformEffector2D effector, Vector2 normal)
    {
        if (effector.sideArc <= 0f)
            return false;

        if (effector.sideArc >= 180f)
            return true;

        float angle = effector.transform.eulerAngles.z + effector.rotationalOffset;

        Vector2 right = Quaternion.Euler(0f, 0f, angle) * Vector3.right;

        float dot = Mathf.Abs(Vector2.Dot(normal.normalized, right));

        float threshold = Mathf.Cos(effector.sideArc * 0.5f * Mathf.Deg2Rad);

        return dot >= threshold;
    }

    private static float _GetSurfaceFriction(RaycastHit2D hit, Collider2D sourceCollider)
    {
        var collider = hit.collider;
        float friction = PhysicsMaterial2D.GetCombinedValues(
            collider.friction,
            sourceCollider.friction,
            collider.frictionCombine,
            sourceCollider.frictionCombine
        );

        if (!collider.usedByEffector)
            return friction;

        if (!collider.TryGetComponent<PlatformEffector2D>(out var effector))
            return friction;

        if (!effector.isActiveAndEnabled || effector.useSideFriction)
            return friction;

        // Effectorの対象レイヤーか判定
        if (
            effector.useColliderMask
            && (effector.colliderMask & (1 << sourceCollider.gameObject.layer)) == 0
        )
            return friction;

        // 左右の側面に該当するか判定
        if (_IsPlatformSide(effector, hit.normal))
            return 0f;

        return friction;
    }
}
