using System;
using UnityEngine;
using static Constants;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(AnimationTransitions))]
[RequireComponent(typeof(CharacterEffectsPlayer))]
public abstract class Character : MonoEventReactingBehaviour
{
    private static readonly float JUMP_CONTROL_ON_STEEP_SLOPE = 0.25f;
    private static readonly float JUMP_REDUCTION_ON_STEEP_SLOPE = 0.5f;

    public enum FacingDirectionType
    {
        Left = -1,
        Right = 1,
    }

    [SerializeField]
    private PlayerActionConfiguration _actionConfiguration;

    [SerializeField]
    private GroundContactManager _groundContactManager;

    [SerializeField]
    private PilingContactManager _pilingContactManager;

    [SerializeField]
    private SideContactManager _sideContactManager;

    private Rigidbody2D _rigidBody;
    private Collider2D[] _colliders;
    private AnimationTransitions _animationTransitions;
    private CharacterEffectsPlayer _effectsPlayer;

    private FacingDirectionType _facingDirection = FacingDirectionType.Right;
    private GroundContactManager.GroundState _groundState;
    private float _pilingSnapEnableCounter = 0f;

    private bool _isInitialized = false;

    protected virtual void Awake()
    {
        _rigidBody = GetComponent<Rigidbody2D>();
        _effectsPlayer = GetComponent<CharacterEffectsPlayer>();
        _animationTransitions = GetComponent<AnimationTransitions>();

        _colliders = GetComponentsInChildren<Collider2D>();
        if (_colliders == null || _colliders.Length == 0)
        {
            Debug.LogError(
                "Collider2D component not found on Character GameObject or its children."
            );
            enabled = false;
            return;
        }

        if (_actionConfiguration == null)
        {
            Debug.LogError("PlayerActionConfiguration is not assigned in the inspector.");
            enabled = false;
            return;
        }
        if (_groundContactManager == null)
        {
            Debug.LogError("GroundDetector is not assigned in the inspector.");
            enabled = false;
            return;
        }
    }

    protected virtual void Start()
    {
        EnsureInitialized();
    }

    protected virtual void Initialize()
    {
        _groundState = _groundContactManager.GetGroundState();
    }

    public void EnsureInitialized()
    {
        if (_isInitialized)
            return;

        Initialize();
        _isInitialized = true;
    }

    protected virtual void Update() { }

    protected virtual void LateUpdate()
    {
        _animationTransitions.Play(GetAnimationName());
    }

    protected virtual void FixedUpdate()
    {
        _groundState = _groundContactManager.GetGroundState();

        _pilingContactManager?.SetSnapPositionResetDistance(PilingSnapResetDistance);
        _pilingContactManager?.SetSnapPositionUpdateMode(PilingContactManager.SnapPositionUpdateMode.TryToStick);
        _pilingSnapEnableCounter -= Time.fixedDeltaTime;
        if (_pilingSnapEnableCounter < 0f)
            _pilingSnapEnableCounter = 0f;
    }

    protected virtual string GetAnimationName()
    {
        return AnimationTransitions.IGNORED_ANIMATION_NAME;
    }

    protected virtual float MoveSpeed => _actionConfiguration._moveSpeed;
    protected virtual float JumpInitialVelocity => _actionConfiguration._jumpInitialVelocity;
    protected virtual float AirControlFactor => _actionConfiguration._airControlFactor;
    protected virtual float JumpVelocityDampingFactor =>
        _actionConfiguration._jumpVelocityDampingFactor;
    protected virtual float PushForceStrength => _actionConfiguration._pushForceStrength;
    protected virtual float PushVelocityScale => _actionConfiguration._pushVelocityScale;
    protected virtual float PilingSnapStrength => _actionConfiguration._pilingSnapStrength;
    protected virtual float PilingSnapResetDistance => _actionConfiguration._pilingSnapResetDistance;
    protected virtual float PilingSnapEnableDelayTime => _actionConfiguration._pilingSnapEnableDelayTime;

    protected FacingDirectionType FacingDirection
    {
        get => _facingDirection;
        set
        {
            _facingDirection = value;
            _animationTransitions.SetFacingDirection(value);
        }
    }

    protected void ApplyMovement(Vector2 direction)
    {
        if (CurrentGroundState.IsSupported)
            ApplyMovementGrounded(direction);
        else
            ApplyMovementAirborne(direction);
    }

    protected void ApplyMovementGrounded(Vector2 direction)
    {
        var horizontalDirection = new Vector2(direction.x, 0f);
        float targetSpeedScale = 1f;

        // 入力判定
        bool isStopping = Mathf.Approximately(horizontalDirection.x, 0f);
        bool isMoving = !isStopping;
        bool isMovingRight = isMoving && horizontalDirection.x > 0f;
        bool isMovingLeft = isMoving && horizontalDirection.x < 0f;

        // 地面の接線方向の速度
        Vector2 groundVelocity = CurrentGroundState.Velocity;
        Vector2 groundNormal = CurrentGroundState.Normal;
        float groundFriction = CurrentGroundState.Friction;
        var groundTangentVelocity = _ToGroundTangentSpace(groundVelocity);

        // 重力加速度を地面の接線・法線空間に変換
        Vector2 gravity = Physics2D.gravity * _rigidBody.gravityScale;
        Vector2 tangentGravity = _ToGroundTangentSpace(gravity);

        // 接線方向の重力加速度と，地面に押し付ける方向の重力加速度
        // 接線空間のY軸が地面の外向き法線であることを想定
        float gt = tangentGravity.x;
        float gn = Mathf.Max(0f, -tangentGravity.y);

        // 進行方向に押そうとしているかどうかを判定
        bool isTouchingLeftSide = _sideContactManager?.IsTouchingLeftSide ?? false;
        bool isTouchingRightSide = _sideContactManager?.IsTouchingRightSide ?? false;
        bool isTouchingAgainstGoingDirection = (isMovingRight && isTouchingRightSide) || (isMovingLeft && isTouchingLeftSide);
        float pushFactor = isTouchingAgainstGoingDirection ? PushForceStrength : 1f;
        if (isTouchingAgainstGoingDirection)
            targetSpeedScale *= PushVelocityScale;

        // 荷重による増加分
        float loadScale = _pilingContactManager?.ComputeLoadScale() ?? 1f;

        // 加速力
        float forceScale = Mathf.Max(pushFactor, loadScale);
        float forceMagnitude = groundFriction * _rigidBody.mass * gn * (forceScale + loadScale); // 直後の摩擦による減速を打ち消すために+loadScale

        // 目標速度への加速力
        float desiredTangentVelocity = horizontalDirection.x * MoveSpeed * targetSpeedScale + groundTangentVelocity.x;
        float currentTangentVelocity = _ToGroundTangentSpace(_rigidBody.linearVelocity).x;
        float tangentVelocityDifference = desiredTangentVelocity - currentTangentVelocity;
        float tangentForce = forceMagnitude * Mathf.Sign(tangentVelocityDifference);

        // 入力方向による制限
        if (horizontalDirection.x * tangentForce <= 1e-3f)
            tangentForce = 0f;

        // 静止時の滑り落ちに対する補正
        if (isStopping && gt * tangentVelocityDifference < -1e-3f)
        {
            float slopeForce = groundFriction * _rigidBody.mass * loadScale * gn;
            tangentForce -= slopeForce * Mathf.Sign(gt);
        }

        // 元空間に戻す
        Vector2 tangentForceVector = new Vector2(tangentForce, 0f);
        Vector2 force = _AlignToGround(tangentForceVector);

        // スナップカウンター更新
        if (isMoving)
            _pilingSnapEnableCounter = PilingSnapEnableDelayTime;

        // 他プレイヤの上に乗っている時のスナップ
        bool isSnapEnabled = Mathf.Approximately(_pilingSnapEnableCounter, 0f);
        bool isOnLowerPilees = _pilingContactManager?.IsOnLowerPilees() ?? false;
        if (isOnLowerPilees)
        {
            if (isSnapEnabled)
            {            
                var snapOffset = _pilingContactManager.ComputePileeSnapOffset();
                var snapDeltaV = snapOffset / Time.fixedDeltaTime;
                var snapImpulse = _rigidBody.mass * loadScale * snapDeltaV * PilingSnapStrength;
                var alignedSnapImpulse = snapImpulse - Vector2.Dot(snapImpulse, groundNormal) * groundNormal;
                force += alignedSnapImpulse / Time.fixedDeltaTime;
            }
            else
            {
                // 移動中はスナップしない
                _pilingContactManager?.SetSnapPositionUpdateMode(PilingContactManager.SnapPositionUpdateMode.RecomputeAlways);
            }
        }

        // 上から受けた反作用に踏ん張る力
        if (_pilingContactManager != null)
        {
            var maxResistanceForce = groundFriction * _rigidBody.mass * gn * loadScale;
            var resistanceForce = _pilingContactManager.GetResistanceForce();
            var tangentResistanceForce = _ToGroundTangentSpace(resistanceForce);
            var clampedTangentResistanceForce = Vector2.ClampMagnitude(new Vector2(tangentResistanceForce.x, 0f), maxResistanceForce);
            var alignedResistanceForce = _AlignToGround(clampedTangentResistanceForce);
            force += alignedResistanceForce;
        }

        // 力を適用
        _rigidBody.AddForce(force, ForceMode2D.Force);

        // 反作用を適用
        var groundContacts = CurrentGroundState.GroundContacts;
        Vector2 reactionForcePerContact = -force / groundContacts.Count;
        foreach (var contact in groundContacts)
        {
            contact.AddForce(reactionForcePerContact);
            _pilingContactManager?.AddResistanceForceToLowerPilees(-reactionForcePerContact, contact.Rigidbody);
        }
    }

    protected void ApplyMovementAirborne(Vector2 direction)
    {
        Vector2 targetVelocity = direction * MoveSpeed;
        Vector2 currentVelocity = _rigidBody.linearVelocity;
        Vector2 deltaV = targetVelocity - currentVelocity;
        Vector2 adjustedDeltaV = deltaV * AirControlFactor;

        _rigidBody.AddForce(new Vector2(adjustedDeltaV.x * _rigidBody.mass, 0), ForceMode2D.Impulse);
    }

    protected void ApplyJump()
    {
        if (!CurrentGroundState.IsSupported)
            return;

        Vector2 deltaV = new Vector2(
            0f,
            Mathf.Max(JumpInitialVelocity - _rigidBody.linearVelocity.y, 0f)
        );
        if (!CurrentGroundState.IsRegularFlatGround)
        {
            // 急傾斜時・足元が接地していない場合のジャンプ制御
            deltaV *= JUMP_CONTROL_ON_STEEP_SLOPE;
            deltaV +=
                CurrentGroundState.Normal
                * JumpInitialVelocity
                * (1f - JUMP_CONTROL_ON_STEEP_SLOPE)
                * JUMP_REDUCTION_ON_STEEP_SLOPE;
        }
        
        _rigidBody.AddForce(deltaV * _rigidBody.mass, ForceMode2D.Impulse);
    }

    protected void ApplyVerticalVelocityDamping(float dampingFactor)
    {
        Vector2 currentVelocity = _rigidBody.linearVelocity;
        float newVy = currentVelocity.y * dampingFactor;
        _rigidBody.linearVelocity = new Vector2(currentVelocity.x, newVy);
    }

    protected bool TrySnapToGround()
    {
        var snapResult = _groundContactManager.TrySnapToGround();
        if (!snapResult.IsSnapped)
            return false;
        _groundState = snapResult.GroundState;
        return true;
    }

    protected override void OnFailure() { }

    protected override void OnSuccess() { }

    protected void FreezePhysics()
    {
        _rigidBody.linearVelocity = Vector2.zero;
        _rigidBody.bodyType = RigidbodyType2D.Static;
    }

    protected void SetAnimatorSpeed(float speed)
    {
        _animationTransitions.SetAnimatorSpeed(speed);
    }

    protected void SetAnimatorUpdateMode(AnimatorUpdateMode updateMode)
    {
        _animationTransitions.SetAnimatorUpdateMode(updateMode);
    }

    protected void CompleteCurrentAnimation()
    {
        _animationTransitions.CompleteCurrentAnimation();
    }

    protected void PlayCharacterEffect(string effectKey)
    {
        EffectsPlayer.Play(effectKey, FacingDirection);
    }

    protected void StopCharacterEffect(string effectKey)
    {
        EffectsPlayer.Stop(effectKey);
    }

    public Bounds Bounds
    {
        get
        {
            if (_colliders == null || _colliders.Length == 0)
                return default;

            Bounds bounds = _colliders[0].bounds;
            for (int i = 1; i < _colliders.Length; i++)
                bounds.Encapsulate(_colliders[i].bounds);
            return bounds;
        }
    }

    protected CharacterEffectsPlayer EffectsPlayer => _effectsPlayer;

    public Vector2 RigidbodyPosition => _rigidBody.position;

    protected Vector2 CurrentLinearVelocity => _rigidBody.linearVelocity;

    protected GroundContactManager.GroundState CurrentGroundState => _groundState;

    private Vector2 _ToGroundTangentSpace(Vector2 direction)
    {
        Vector2 groundNormal = CurrentGroundState.Normal;
        Vector2 rightVector = new Vector2(groundNormal.y, -groundNormal.x);
        rightVector = groundNormal.y < 0f ? -rightVector : rightVector;

        return new Vector2(
            Vector2.Dot(direction, rightVector),
            Vector2.Dot(direction, groundNormal)
        );
    }

    private Vector2 _AlignToGround(Vector2 direction)
    {
        Vector2 groundNormal = CurrentGroundState.Normal;
        Vector2 rightVector = new Vector2(groundNormal.y, -groundNormal.x);
        rightVector = groundNormal.y < 0f ? -rightVector : rightVector;

        return direction.ComplexMultiply(rightVector);
    }
}
