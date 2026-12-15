using System.Collections.Generic;
using UnityEngine;
using static Constants;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-100)]
public class SideContactManager : MonoBehaviour
{
    private static readonly float MOVE_MARGIN = 1e-1f;
    private static readonly float MAX_NORMAL_DOT = 0.70710678f;
    private static readonly float MIN_NORMAL_DOT = -0.866025403f;

    [SerializeField]
    private Collider2D _bodyCollider;

    [SerializeField]
    private Rigidbody2D _rigidBody;

    private int _targetLayerMask = 0;
    private List<ContactPoint2D> _contactPoints = new();
    private bool _isTouchingLeftSide;
    private bool _isTouchingRightSide;

    public bool IsTouchingLeftSide => _isTouchingLeftSide;
    public bool IsTouchingRightSide => _isTouchingRightSide;
    public bool IsTouchingAnySide => _isTouchingLeftSide || _isTouchingRightSide;

    private void Awake()
    {
        if (_bodyCollider == null)
        {
            _bodyCollider = GetComponentInChildren<Collider2D>();
            if (_bodyCollider == null)
            {
                Debug.LogError(
                    "Body Collider2D component not found on SideContactManager GameObject or its children."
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
                Debug.LogError("Rigidbody2D component not found on SideContactManager GameObject.");
                enabled = false;
                return;
            }
        }

        _targetLayerMask = LayerMask.GetMask(Layers.SOLID, Layers.PLAYER);
    }

    private void FixedUpdate()
    {
        _UpdateContactPoints();
    }

    private void _UpdateContactPoints()
    {
        if (_bodyCollider == null || _rigidBody == null)
            return;

        _bodyCollider.GetContacts(_contactPoints);
        if (_contactPoints.Count == 0)
        {
            _Reset();
            return;
        }

        Vector2 down = _DownDirection();
        Vector2 up = -down;
        Vector2 right = _RightDirection();

        _contactPoints.Clear();
        _rigidBody.GetContacts(_contactPoints);
        foreach (var contact in _contactPoints)
        {
            // 自分自身のコライダーとの接触は無視
            if (contact.rigidbody == _rigidBody)
                continue;

            // 接点間が離れる方向に速度がある場合は接触していないものとみなす
            var thisVelocity = _rigidBody.linearVelocity;
            var otherVelocity = contact.rigidbody != null
                ? contact.rigidbody.GetPointVelocity(contact.point)
                : Vector2.zero;
            Vector2 relativeVelocity = thisVelocity - otherVelocity;
            float relativeVelocityAlongNormal = Vector2.Dot(relativeVelocity, contact.normal);
            if (relativeVelocityAlongNormal > MOVE_MARGIN)
                continue;

            // レイヤマスクを使用して、接触点のコライダーが対象レイヤーに属しているかを確認する
            if ((_targetLayerMask & (1 << contact.collider.gameObject.layer)) == 0)
                continue;

            // 接触点の法線が左右方向に近い場合のみ処理する
            float normalDotUp = Vector2.Dot(contact.normal, up);
            if (normalDotUp > MAX_NORMAL_DOT || normalDotUp < MIN_NORMAL_DOT)
                continue;
            
            float normalDotRight = Vector2.Dot(contact.normal, right);
            if (normalDotRight > 0f)
                _isTouchingLeftSide = true;
            else if (normalDotRight < 0f)
                _isTouchingRightSide = true;
        }
    }

    private void _Reset()
    {
        _isTouchingLeftSide = false;
        _isTouchingRightSide = false;
    }

    private Vector2 _DownDirection()
    {
        return (Physics2D.gravity * _rigidBody.gravityScale).normalized;
    }

    private Vector2 _RightDirection()
    {
        return new Vector2(1f, 0f);
    }
}
