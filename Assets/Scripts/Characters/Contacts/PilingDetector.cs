using System.Collections.Generic;
using UnityEngine;
using static Constants;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-100)]
public class PilingDetector : MonoBehaviour
{
    private const float PILING_MOVE_MARGIN = 1e-1f;
    private static readonly int _MAX_RECURSION_COUNT = 5;

    [SerializeField]
    private Collider2D _headCollider;

    [SerializeField]
    private Rigidbody2D _rigidBody;

    private int _targetLayerMask = 0;
    private List<ContactPoint2D> _contactPoints = new();
    private Dictionary<Rigidbody2D, ContactPoint2D> _uniqueContactPoints = new();
    private Dictionary<Rigidbody2D, ContactPoint2D> _oldUniqueContactPoints = new();
    private List<PilingDetector> _piledTargets = new();

    private void Awake()
    {
        if (_headCollider == null)
        {
            _headCollider = GetComponentInChildren<Collider2D>();
            if (_headCollider == null)
            {
                Debug.LogError(
                    "Head Collider2D component not found on PilingDetector GameObject or its children."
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
                Debug.LogError("Rigidbody2D component not found on PilingDetector GameObject.");
                enabled = false;
                return;
            }
        }

        _targetLayerMask = LayerMask.GetMask(Layers.PLAYER);
    }

    private void FixedUpdate()
    {
        if (_headCollider == null || _rigidBody == null)
            return;

        _headCollider.GetContacts(_contactPoints);
        if (_contactPoints.Count == 0)
        {
            _ResetAll();
            return;
        }

        Vector2 down = _DownDirection();
        Vector2 up = -down;

        _uniqueContactPoints.Clear();

        foreach (var contact in _contactPoints)
        {
            // Rigidbodyの存在を判定
            if (contact.rigidbody == null)
                continue;

            // 自分自身のコライダーとの接触は無視
            if (contact.rigidbody == _rigidBody)
                continue;

            // 接触点の法線が重力方向と同じ方向を向いているか
            if (Vector2.Dot(contact.normal, down) < 0f)
                continue;

            // 接点間が離れる方向に速度がある場合は接触していないものとみなす
            var thisVelocity = _rigidBody.linearVelocity;
            var otherVelocity = contact.rigidbody != null
                ? contact.rigidbody.GetPointVelocity(contact.point)
                : Vector2.zero;
            Vector2 relativeVelocity = thisVelocity - otherVelocity;
            float relativeVelocityAlongNormal = Vector2.Dot(relativeVelocity, contact.normal);
            if (relativeVelocityAlongNormal > PILING_MOVE_MARGIN)
                continue;

            // レイヤマスクを使用して、接触点のコライダーが対象レイヤーに属しているかを確認する
            if ((_targetLayerMask & (1 << contact.collider.gameObject.layer)) == 0)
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
            _ResetAll();
            return;
        }

        // 接触Rigidbodyの集合が変わっていなければ中断
        if (_uniqueContactPoints.KeySetEquals(_oldUniqueContactPoints))
            return;
        _oldUniqueContactPoints.CopyFrom(_uniqueContactPoints);

        // ターゲット集合を再構築
        _piledTargets.Clear();
        foreach ( var contact in _uniqueContactPoints )
        {
            var targetRigidbody = contact.Value.rigidbody;
            var targetObject = targetRigidbody.gameObject;
            var targetDetector = targetObject.GetComponentInChildren<PilingDetector>();
            _piledTargets.Add(targetDetector);
        }
    }

    public float SumMasses(int recursionCount = 0)
    {
        if (recursionCount >= _MAX_RECURSION_COUNT)
            return 0;

        float sum = _rigidBody.mass;
        foreach(var target in _piledTargets)
        {
            if (target != null)
                sum += target.SumMasses(recursionCount + 1);
        }
        return sum;
    }

    public float ComputeLoadScale()
    {
        return SumMasses() / _rigidBody.mass;
    }

    private void _ResetAll()
    {
        _piledTargets.Clear();
        _uniqueContactPoints.Clear();
        _oldUniqueContactPoints.Clear();
    }

    private Vector2 _DownDirection()
    {
        return (Physics2D.gravity * _rigidBody.gravityScale).normalized;
    }
}
