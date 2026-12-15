using UnityEngine;
using static Constants;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-100)]
public class SideContactManager : ContactManagerBase
{
    private static readonly float MAX_NORMAL_DOT = 0.70710678f;
    private static readonly float MIN_NORMAL_DOT = -0.866025403f;

    [SerializeField]
    private Collider2D _bodyCollider;

    private int _targetLayerMask = 0;
    private bool _isTouchingLeftSide;
    private bool _isTouchingRightSide;

    public bool IsTouchingLeftSide => _isTouchingLeftSide;
    public bool IsTouchingRightSide => _isTouchingRightSide;
    public bool IsTouchingAnySide => _isTouchingLeftSide || _isTouchingRightSide;

    private void Awake()
    {
        if (!InitializeContactComponents(ref _bodyCollider, "Body", "SideContactManager"))
            return;

        _targetLayerMask = LayerMask.GetMask(Layers.SOLID, Layers.PLAYER);
    }

    private void FixedUpdate()
    {
        _UpdateContactPoints();
    }

    private void _UpdateContactPoints()
    {
        if (_bodyCollider == null || Rigidbody == null)
            return;

        _bodyCollider.GetContacts(ContactPoints);
        if (ContactPoints.Count == 0)
        {
            _Reset();
            return;
        }

        Vector2 down = DownDirection();
        Vector2 up = -down;
        Vector2 right = RightDirection();

        ContactPoints.Clear();
        Rigidbody.GetContacts(ContactPoints);
        foreach (var contact in ContactPoints)
        {
            // 自分自身のコライダーとの接触は無視
            if (contact.rigidbody == Rigidbody)
                continue;

            // 接点間が離れる方向に速度がある場合は接触していないものとみなす
            if (IsMovingApart(contact))
                continue;

            // レイヤマスクを使用して、接触点のコライダーが対象レイヤーに属しているかを確認する
            if (!IsInLayerMask(contact.collider, _targetLayerMask))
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
}
