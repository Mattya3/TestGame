using System.Collections.Generic;
using UnityEngine;
using static Constants;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-100)]
public class PilingContactManager : ContactManagerBase
{
    private static readonly float DEFAULT_SNAP_POSITION_RESET_DISTANCE = 0.05f;
    private static readonly float DEFAULT_PILING_SNAP_DAMPING_FACTOR = 0.5f;
    private static readonly int MAX_RECURSION_COUNT = 5;
    private static readonly float DISCARD_OLD_TARGET_TIME = 0.05f;

    public enum SnapPositionUpdateMode
    {
        RecomputeAlways,
        TryToStick,
    }

    private class PilingTarget
    {
        private PilingContactManager _target;
        private Vector2 _relativeSnapPosition;

        public PilingTarget(PilingContactManager target, PilingContactManager self, PilingTarget oldTarget = null)
        {
            _target = target;
            _relativeSnapPosition = self.Rigidbody.position - target.Rigidbody.position;

            if (oldTarget != null)
            {
                var difference = _relativeSnapPosition - oldTarget._relativeSnapPosition;
                if (difference.magnitude < self._snapPositionResetDistance)
                    _relativeSnapPosition = oldTarget._relativeSnapPosition;
            }
        }

        public void UpdateSnapPosition(PilingContactManager self)
        {
            var currentRelativePosition = self.Rigidbody.position - _target.Rigidbody.position;
            var difference = currentRelativePosition - _relativeSnapPosition;
            if (difference.magnitude < self._snapPositionResetDistance)
                _relativeSnapPosition += difference * self._pilingSnapDampingFactor;
            else
                _relativeSnapPosition = currentRelativePosition;
        }

        public void ForceRecomputeSnapPosition(PilingContactManager self)
        {
            _relativeSnapPosition = self.Rigidbody.position - _target.Rigidbody.position;
        }

        public void UnregisterPilee(PilingContactManager pilee) => _target._UnregisterPilee(pilee);
        public float SumMasses(int recursion) => _target.SumMasses(recursion);
        public Vector2 ComputeSnapOffset(PilingContactManager self)
        {
            var selfPositionGoal = _target.Rigidbody.position + _relativeSnapPosition;
            return selfPositionGoal - self.Rigidbody.position;
        }
        public void AddResistanceForce(Vector2 force, Rigidbody2D rigidbody)
        {
            if (_target.Rigidbody == rigidbody)
                _target._resistanceForce += force;
        }
    }

    private class OldPilingTargetCache
    {
        private PilingTarget _target;
        private float _elapsedTime;

        public OldPilingTargetCache(PilingTarget target)
        {
            _target = target;
            _elapsedTime = 0f;
        }

        public void UpdateElapsedTime(float deltaTime)
        {
            _elapsedTime += deltaTime;
        }
        public bool ShouldDiscard => _elapsedTime > DISCARD_OLD_TARGET_TIME;
        public PilingTarget Target => _target;
    }

    [SerializeField]
    private Collider2D _headCollider;

    [SerializeField, Min(0f)]
    private float _snapPositionResetDistance = DEFAULT_SNAP_POSITION_RESET_DISTANCE;

    [SerializeField, Range(0f, 1f)]
    private float _pilingSnapDampingFactor = DEFAULT_PILING_SNAP_DAMPING_FACTOR;

    private int _targetLayerMask = 0;
    private SnapPositionUpdateMode _snapPositionUpdateMode = SnapPositionUpdateMode.TryToStick;
    private Dictionary<Rigidbody2D, ContactPoint2D> _uniqueContactPoints = new();
    private Dictionary<Rigidbody2D, ContactPoint2D> _oldUniqueContactPoints = new();
    private Dictionary<PilingContactManager, PilingTarget> _upperPilers = new();
    private Dictionary<PilingContactManager, PilingTarget> _lowerPilees = new();
    private Dictionary<PilingContactManager, OldPilingTargetCache> _oldPilingTargets = new();
    private Vector2 _resistanceForce;

    private void Awake()
    {
        if (!InitializeContactComponents(ref _headCollider, "Head", "PilingDetector"))
            return;

        _targetLayerMask = LayerMask.GetMask(Layers.PLAYER);
    }

    private void FixedUpdate()
    {
        _ResetResistanceForce();
        _UpdateOldPilingTargets(Time.fixedDeltaTime);
        _UpdateContactReferences();

        switch (_snapPositionUpdateMode)
        {
            case SnapPositionUpdateMode.RecomputeAlways:
                _ForceRecomputeSnapPositions();
                break;
            case SnapPositionUpdateMode.TryToStick:
                _UpdateSnapPositions();
                break;
        }
    }

    private void _UpdateContactReferences()
    {
        if (_headCollider == null || Rigidbody == null)
            return;

        _headCollider.GetContacts(ContactPoints);
        if (ContactPoints.Count == 0)
        {
            _ResetUpperContacts();
            return;
        }

        Vector2 down = DownDirection();

        _uniqueContactPoints.Clear();

        foreach (var contact in ContactPoints)
        {
            // Rigidbodyの存在を判定
            if (contact.rigidbody == null)
                continue;

            // 自分自身のコライダーとの接触は無視
            if (contact.rigidbody == Rigidbody)
                continue;

            // 接触点の法線が重力方向と同じ方向を向いているか
            if (Vector2.Dot(contact.normal, down) < 0f)
                continue;

            // 接点間が離れる方向に速度がある場合は接触していないものとみなす
            if (IsMovingApart(contact))
                continue;

            // レイヤマスクを使用して、接触点のコライダーが対象レイヤーに属しているかを確認する
            if (!IsInLayerMask(contact.collider, _targetLayerMask))
                continue;

            // Rigidbodyごとに1点のみ取得
            if(_uniqueContactPoints.ContainsKey(contact.rigidbody))
            {
                // 接触点のY座標が最も低い接触点を選択する
                float lowestContactYAlongGravity = Vector2.Dot(_uniqueContactPoints[contact.rigidbody].point, down);
                var contactYAlongGravity = Vector2.Dot(contact.point, down);
                if (contactYAlongGravity > lowestContactYAlongGravity)
                    _uniqueContactPoints[contact.rigidbody] = contact;
            }
            else
            {
                _uniqueContactPoints[contact.rigidbody] = contact;
            }
        }

        if (_uniqueContactPoints.Count == 0)
        {
            _ResetUpperContacts();
            return;
        }

        // 接触Rigidbodyの集合が変わっていなければ中断
        if (_uniqueContactPoints.KeySetEquals(_oldUniqueContactPoints))
            return;
        _oldUniqueContactPoints.CopyFrom(_uniqueContactPoints);

        // 上に乗っていた対象から自身の登録を解除
        foreach(var piler in _upperPilers)
            piler.Value.UnregisterPilee(this);

        // ターゲット集合を再構築
        _upperPilers.Clear();
        foreach ( var contact in _uniqueContactPoints )
        {
            var targetRigidbody = contact.Value.rigidbody;
            var targetObject = targetRigidbody.gameObject;
            var piler = targetObject.GetComponentInChildren<PilingContactManager>();
            piler._RegisterPilee(this);
            _upperPilers.Add(piler, new PilingTarget(piler, this));
        }
    }

    private void _UpdateSnapPositions()
    {
        foreach (var target in _lowerPilees)
            target.Value.UpdateSnapPosition(this);
    }

    private void _ForceRecomputeSnapPositions()
    {
        foreach (var target in _lowerPilees)
            target.Value.ForceRecomputeSnapPosition(this);
    }

    private void _UpdateOldPilingTargets(float deltaTime)
    {
        foreach (var kvp in _oldPilingTargets)
            kvp.Value.UpdateElapsedTime(deltaTime);

        _DiscardExpiredOldPilingTargets();
    }
    
    private void _DiscardExpiredOldPilingTargets()
    {
        var keysToRemove = new List<PilingContactManager>();
        foreach (var kvp in _oldPilingTargets)
        {
            if (kvp.Value.ShouldDiscard)
                keysToRemove.Add(kvp.Key);
        }
        foreach (var key in keysToRemove)
            _oldPilingTargets.Remove(key);
    }

    public void SetSnapPositionUpdateMode(SnapPositionUpdateMode mode)
    {
        _snapPositionUpdateMode = mode;
    }

    public float SumMasses(int recursionCount = 0)
    {
        if (recursionCount >= MAX_RECURSION_COUNT)
            return 0;

        float sum = Rigidbody.mass;
        foreach (var target in _upperPilers)
            sum += target.Value.SumMasses(recursionCount + 1);
        return sum;
    }

    public float ComputeLoadScale()
    {
        return SumMasses() / Rigidbody.mass;
    }

    public Vector2 ComputePileeSnapOffset()
    {
        if (_lowerPilees.Count == 0)
            return Vector2.zero;

        Vector2 shortestSnapOffset = Vector2.positiveInfinity;
        foreach(var target in _lowerPilees)
        {
            var snapOffset = target.Value.ComputeSnapOffset(this);
            if (snapOffset.magnitude > shortestSnapOffset.magnitude)
                continue;

            shortestSnapOffset = snapOffset;
        }
        return shortestSnapOffset;
    }

    public bool IsOnLowerPilees()
    {
        return _lowerPilees.Count > 0;
    }

    public Vector2 GetResistanceForce()
    {
        return _resistanceForce;
    }

    public void AddResistanceForceToLowerPilees(Vector2 force, Rigidbody2D rigidbody)
    {
        foreach (var pilee in _lowerPilees)
            pilee.Value.AddResistanceForce(force, rigidbody);
    }

    private void _ResetResistanceForce()
    {
        _resistanceForce = Vector2.zero;
    }

    private void _ResetUpperContacts()
    {
        foreach (var piler in _upperPilers)
            piler.Value.UnregisterPilee(this);
        _upperPilers.Clear();
        _uniqueContactPoints.Clear();
        _oldUniqueContactPoints.Clear();
    }

    private void _RegisterPilee(PilingContactManager pilee)
    {
        if (_lowerPilees.ContainsKey(pilee))
            return;

        PilingTarget oldTarget = null;
        if (_oldPilingTargets.ContainsKey(pilee))
            oldTarget = _oldPilingTargets[pilee].Target;
        _lowerPilees.Add(pilee, new PilingTarget(pilee, this, oldTarget));
    }

    private void _UnregisterPilee(PilingContactManager pilee)
    {
        if (_lowerPilees.ContainsKey(pilee))
            _oldPilingTargets[pilee] = new OldPilingTargetCache(_lowerPilees[pilee]);
        _lowerPilees.Remove(pilee);
    }
}
