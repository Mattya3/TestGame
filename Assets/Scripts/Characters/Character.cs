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
    private Rigidbody2DExtension _rigidBodyExtension;
    private Collider2D[] _colliders;
    private AnimationTransitions _animationTransitions;
    private CharacterEffectsPlayer _effectsPlayer;

    private FacingDirectionType _facingDirection = FacingDirectionType.Right;
    private GroundContactManager.GroundState _groundState;

    private bool _isInitialized = false;

    protected virtual void Awake()
    {
        _rigidBody = GetComponent<Rigidbody2D>();
        _rigidBodyExtension = GetComponent<Rigidbody2DExtension>();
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

        // 地面の接線方向の速度
        Vector2 groundVelocity = CurrentGroundState.Velocity;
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
        bool isTouchingAgainstGoingDirection = (horizontalDirection.x > 0f && isTouchingRightSide) || (horizontalDirection.x < 0f && isTouchingLeftSide);
        float pushFactor = isTouchingAgainstGoingDirection ? PushForceStrength : 1f;
        if (isTouchingAgainstGoingDirection)
            targetSpeedScale *= PushVelocityScale;

        // 荷重による増加分
        float loadScale = _pilingContactManager?.ComputeLoadScale() ?? 1f;

        // 加速力
        float forceScale = Mathf.Max(pushFactor, loadScale);
        float forceMagnitude = CurrentGroundState.Friction * _rigidBody.mass * gn * (forceScale + loadScale); // 直後の摩擦による減速を打ち消すために+loadScale

        // 目標速度への加速力
        float desiredTangentVelocity = horizontalDirection.x * MoveSpeed * targetSpeedScale + groundTangentVelocity.x;
        float currentTangentVelocity = _ToGroundTangentSpace(_rigidBody.linearVelocity).x;
        float tangentVelocityDifference = desiredTangentVelocity - currentTangentVelocity;
        float tangentForce = forceMagnitude * Mathf.Sign(tangentVelocityDifference);

        // 入力方向による制限
        if (horizontalDirection.x * tangentForce <= 1e-3f)
            tangentForce = 0f;

        // 静止時の滑り落ちに対する補正
        if (Mathf.Approximately(horizontalDirection.x, 0f) && gt * tangentVelocityDifference < -1e-3f)
        {
            float slopeForce = CurrentGroundState.Friction * _rigidBody.mass * loadScale * gn;
            tangentForce -= slopeForce * Mathf.Sign(gt);
        }

        // 元空間に戻す
        Vector2 tangentForceVector = new Vector2(tangentForce, 0f);
        Vector2 force = _AlignToGround(tangentForceVector);

        // 移動中はスナップしない
        if (Mathf.Approximately(horizontalDirection.x, 0f))
        {            
            // 他プレイヤの上に乗っている時のスナップ
            if (_pilingContactManager?.IsOnLowerPilees() ?? false)
            {
                var snapOffset = _pilingContactManager.ComputePileeSnapOffset();
                var snapDeltaV = snapOffset / Time.fixedDeltaTime;
                var snapImpulse = _rigidBody.mass * loadScale * snapDeltaV * PilingSnapStrength;
                force += snapImpulse / Time.fixedDeltaTime;
            }
        }
        else
        {
            _pilingContactManager?.SetSnapPositionUpdateMode(PilingContactManager.SnapPositionUpdateMode.RecomputeAlways);
        }

        // 力を適用
        _rigidBody.AddForce(force, ForceMode2D.Force);

        // 反作用を適用
        var groundContacts = CurrentGroundState.GroundContacts;
        Vector2 reactionForcePerContact = -force / groundContacts.Count;
        foreach (var contact in groundContacts)
            contact.AddForce(reactionForcePerContact);

        // float staticFriction = CurrentGroundState.StaticFriction;
        // float velocityResponse = CurrentGroundState.VelocityResponse;

        // bool isTouchingLeftSide = _sideContactManager?.IsTouchingLeftSide ?? false;
        // bool isTouchingRightSide = _sideContactManager?.IsTouchingRightSide ?? false;
        // bool isTouchingAgainstGoingDirection = (horizontalDirection.x > 0f && isTouchingRightSide) || (horizontalDirection.x < 0f && isTouchingLeftSide);
        // bool isPushedFromAnySide = _sideContactManager?.IsPushedFromAnySide ?? false;
        // bool isPushedWhenIdle = Mathf.Approximately(horizontalDirection.x, 0f) && isPushedFromAnySide;
        // bool isPushableLeftward = _sideContactManager?.IsPushableLeftward ?? false;
        // bool isPushableRightward = _sideContactManager?.IsPushableRightward ?? false;
        // bool isPushableTowardGoingDirection = (horizontalDirection.x > 0f && isPushableRightward) || (horizontalDirection.x < 0f && isPushableLeftward);

        // // 計算対象
        // Vector2 deltaV = Vector2.zero;
        // Vector2 alignedCompensationDeltaV = Vector2.zero;

        // // 他のPilling対象に乗っているかで分岐
        // if (_pilingContactManager?.IsOnLowerPilees() ?? false)
        // {
        //     // 速度制御
        //     Vector2 targetTangentVelocity = expectedGroundTangentVelocity;
        //     Vector2 currentTangentVelocity = _ToGroundTangentSpace(_rigidBody.linearVelocity);
        //     deltaV = targetTangentVelocity - currentTangentVelocity;

        //     // 進行を妨げる方向からの押し出しがある場合はスナップを無効化
        //     bool isSnapDisabled = (isTouchingAgainstGoingDirection || isPushedWhenIdle) && !isPushableTowardGoingDirection;
        //     if (isSnapDisabled)
        //     {
        //         // 次のフレームでスナップしない
        //         _pilingContactManager?.SetSnapPositionUpdateMode(PilingContactManager.SnapPositionUpdateMode.RecomputeAlways);

        //         // 微少量の速度変化を与えて抗力を発生させる
        //         deltaV += horizontalDirection * SMALL_DELTAV;
        //     }
        //     else
        //     {
        //         // 乗った対象へのスナップ位置を更新
        //         // 対象の velocity response は1として扱う
        //         Vector2 expectedMovement = horizontalDirection * MoveSpeed * Time.fixedDeltaTime;
        //         _pilingContactManager?.ShiftPileeSnapPosition(expectedMovement);                

        //         // 乗った対象へのスナップ項
        //         var pileeSnapOffset = _pilingContactManager.ComputePileeSnapOffset();
        //         var tangentPileeSnapOffset = _ToGroundTangentSpace(pileeSnapOffset);

        //         // 速度変化をスナップ項で補正
        //         deltaV += tangentPileeSnapOffset / Time.fixedDeltaTime;
        //     }
        // }
        // else
        // {
        //     // 速度制御
        //     Vector2 targetTangentVelocity = horizontalDirection * MoveSpeed + expectedGroundTangentVelocity;
        //     Vector2 currentTangentVelocity = _ToGroundTangentSpace(_rigidBody.linearVelocity);
        //     deltaV = targetTangentVelocity - currentTangentVelocity;
            
        //     // 重力加速度を地面の接線・法線空間に変換
        //     Vector2 gravity = Physics2D.gravity * _rigidBody.gravityScale;
        //     Vector2 tangentGravity = _ToGroundTangentSpace(gravity);
        //     Vector2 tangentDown = tangentGravity.normalized;

        //     // 接線方向の重力加速度と，地面に押し付ける方向の重力加速度
        //     // 接線空間のY軸が地面の外向き法線であることを想定
        //     float gt = tangentGravity.x;
        //     float gn = Mathf.Max(0f, -tangentGravity.y);

        //     // 傾斜による滑り落ちを打ち消すための加速度
        //     float maxFrictionAcceleration = staticFriction * gn;
        //     float gravityCompensationAcceleration = -Mathf.Clamp(
        //         gt,
        //         -maxFrictionAcceleration,
        //         maxFrictionAcceleration
        //     );

        //     // 傾斜による相殺分
        //     float loadScale = _pilingContactManager?.ComputeLoadScale() ?? 1f;
        //     float additionalLoad = loadScale - 1f;
        //     float compensationDeltaVX = gravityCompensationAcceleration * Time.fixedDeltaTime;
        //     float contactAccel = deltaV.x * velocityResponse * tangentDown.x * tangentDown.x / Time.fixedDeltaTime;
        //     bool hasPositiveResistance = (gt < 0f && contactAccel > gt) || (gt >= 0f && contactAccel < gt);
        //     if (additionalLoad > 0f && hasPositiveResistance)
        //         compensationDeltaVX += (gravityCompensationAcceleration + contactAccel) * Time.fixedDeltaTime * additionalLoad;
        //     Vector2 compensationDeltaV = new Vector2(compensationDeltaVX, 0f);
        //     alignedCompensationDeltaV = _AlignToGround(compensationDeltaV);
        // }

        // // 目標加速の項
        // float smoothedDeltaVX = deltaV.x * velocityResponse;
        // Vector2 smoothedDeltaV = new Vector2(smoothedDeltaVX, 0f);
        // var alignedSmoothedDeltaV = _AlignToGround(smoothedDeltaV);

        // // 加速方向に接触がある場合は，加速項を補完項に回す
        // if (isTouchingAgainstGoingDirection)
        // {
        //     alignedCompensationDeltaV += alignedSmoothedDeltaV;
        //     alignedSmoothedDeltaV = Vector2.zero;
        // }

        // // 適用
        // _AccelerateRigidbody(alignedSmoothedDeltaV, alignedCompensationDeltaV);
    }

    protected void ApplyMovementAirborne(Vector2 direction)
    {
        Vector2 targetVelocity = direction * MoveSpeed;
        Vector2 currentVelocity = _rigidBody.linearVelocity;
        Vector2 deltaV = targetVelocity - currentVelocity;
        Vector2 adjustedDeltaV = deltaV * AirControlFactor;

        _AccelerateRigidbody(new Vector2(adjustedDeltaV.x, 0));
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

    private void _AccelerateRigidbody(Vector2 deltaVelocity, Vector2 compensation = default)
    {
        if (_rigidBodyExtension != null)
            _rigidBodyExtension.Accelerate(deltaVelocity, compensation);
        else
            _rigidBody.AddForce((deltaVelocity + compensation) * _rigidBody.mass, ForceMode2D.Impulse);
    }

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
