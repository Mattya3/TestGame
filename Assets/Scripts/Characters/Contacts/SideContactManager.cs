using System.Collections.Generic;
using UnityEngine;
using static Constants;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-100)]
public class SideContactManager : ContactManagerBase
{
    private static readonly float MAX_NORMAL_DOT = 0.70710678f; // = cos(45°)
    private static readonly float MIN_NORMAL_DOT = -0.866025403f; // = -cos(30°)
    private static readonly float MIN_PUSH_IMPULSE = 1e-6f;

    [SerializeField]
    private Collider2D _bodyCollider;

    private int _targetLayerMask = 0;
    private bool _isTouchingLeftSide;
    private bool _isTouchingRightSide;
    private bool _isPushedFromLeft;
    private bool _isPushedFromRight;
    private bool _isPushableLeftward;
    private bool _isPushableRightward;
    private List<ContactPoint2D> _pushableContactsLeftSide = new List<ContactPoint2D>();
    private List<ContactPoint2D> _pushableContactsRightSide = new List<ContactPoint2D>();

    public bool IsTouchingLeftSide => _isTouchingLeftSide;
    public bool IsTouchingRightSide => _isTouchingRightSide;
    public bool IsTouchingAnySide => _isTouchingLeftSide || _isTouchingRightSide;
    public bool IsPushedFromLeft => _isPushedFromLeft;
    public bool IsPushedFromRight => _isPushedFromRight;
    public bool IsPushedFromAnySide => _isPushedFromLeft || _isPushedFromRight;
    public bool IsPushableLeftward => _isPushableLeftward;
    public bool IsPushableRightward => _isPushableRightward;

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

        _Reset();
        _bodyCollider.GetContacts(ContactPoints);
        if (ContactPoints.Count == 0)
            return;

        Vector2 down = DownDirection();
        Vector2 up = -down;
        Vector2 right = RightDirection();

        bool hasUnpushableContactLeftSide = false;
        bool hasUnpushableContactRightSide = false;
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

            bool isPushable = contact.rigidbody != null && contact.rigidbody.bodyType == RigidbodyType2D.Dynamic;
            
            float normalDotRight = Vector2.Dot(contact.normal, right);
            if (normalDotRight > 0f)
            {
                _isTouchingLeftSide = true;
                if (isPushable)
                    _pushableContactsLeftSide.Add(contact);
                else
                    hasUnpushableContactLeftSide = true;
            }
            else if (normalDotRight < 0f)
            {
                _isTouchingRightSide = true;
                if (isPushable)
                    _pushableContactsRightSide.Add(contact);
                else
                    hasUnpushableContactRightSide = true;
            }

            // 力を受けているか
            if (contact.normalImpulse <= MIN_PUSH_IMPULSE)
                continue;

            if (normalDotRight > 0f)
                _isPushedFromLeft = true;
            else if (normalDotRight < 0f)
                _isPushedFromRight = true;
        }

        _isPushableLeftward = hasUnpushableContactLeftSide == false && _pushableContactsLeftSide.Count > 0;
        _isPushableRightward = hasUnpushableContactRightSide == false && _pushableContactsRightSide.Count > 0;
    }

    private void _Reset()
    {
        _isTouchingLeftSide = false;
        _isTouchingRightSide = false;
        _isPushedFromLeft = false;
        _isPushedFromRight = false;
        _isPushableLeftward = false;
        _isPushableRightward = false;
        _pushableContactsLeftSide.Clear();
        _pushableContactsRightSide.Clear();
    }

    public void TryPushLeftward(float absDeltaVelocity)
    {
        if (_isPushableLeftward)
            _TryPush(_pushableContactsLeftSide, absDeltaVelocity, Vector2.left);
    }

    public void TryPushRightward(float absDeltaVelocity)
    {
        if (_isPushableRightward)
            _TryPush(_pushableContactsRightSide, absDeltaVelocity, Vector2.right);
    }

    private void _TryPush(List<ContactPoint2D> pushableContacts, float absDeltaVelocity, Vector2 direction)
    {
        if (pushableContacts.Count == 0)
            return;
        
        Vector2 impulsePerContact = new Vector2(absDeltaVelocity * Rigidbody.mass / pushableContacts.Count, 0f) * direction;
        foreach (var contact in pushableContacts)
            contact.rigidbody?.AddForce(impulsePerContact, ForceMode2D.Impulse);
    }
}
