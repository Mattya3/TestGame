using System.Collections.Generic;
using UnityEngine;
using static Constants;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-100)]
public class PilingContactManager : ContactManagerBase
{
    private static readonly int MAX_RECURSION_COUNT = 5;

    private class PilingTarget
    {
        private PilingContactManager _target;

        public PilingTarget(PilingContactManager target)
        {
            _target = target;
        }

        public void UnregisterPilee(PilingContactManager pilee) => _target._UnregisterPilee(pilee);
        
        public float SumMasses(int recursion) => _target.SumMasses(recursion);
        
        public void AddResistanceForce(Vector2 force, Rigidbody2D rigidbody)
        {
            if (_target.Rigidbody == rigidbody)
                _target._resistanceForce += force;
        }
    }

    [SerializeField]
    private Collider2D _headCollider;

    private int _targetLayerMask = 0;
    private Dictionary<Rigidbody2D, ContactPoint2D> _uniqueContactPoints = new();
    private Dictionary<Rigidbody2D, ContactPoint2D> _oldUniqueContactPoints = new();
    private Dictionary<PilingContactManager, PilingTarget> _upperPilers = new();
    private Dictionary<PilingContactManager, PilingTarget> _lowerPilees = new();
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
        _UpdateContactReferences();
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
            _upperPilers.Add(piler, new PilingTarget(piler));
        }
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
        _lowerPilees.Add(pilee, new PilingTarget(pilee));
    }

    private void _UnregisterPilee(PilingContactManager pilee)
    {
        if (_lowerPilees.ContainsKey(pilee))
            _lowerPilees.Remove(pilee);
    }
}
