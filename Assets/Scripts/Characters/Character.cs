using System;
using UnityEngine;
using static Constants;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(AnimationTransitions))]
[RequireComponent(typeof(CharacterEffectsPlayer))]
public abstract class Character : MonoEventReactingBehaviour
{
    public enum FacingDirectionType
    {
        Left = -1,
        Right = 1,
    }

    [SerializeField]
    private PlayerActionConfiguration _actionConfiguration;

    [SerializeField]
    private GroundDetector _groundDetector;

    private Rigidbody2D _rigidBody;
    private Collider2D[] _colliders;
    private AnimationTransitions _animationTransitions;
    private CharacterEffectsPlayer _effectsPlayer;

    private FacingDirectionType _facingDirection = FacingDirectionType.Right;
    private GroundDetector.GroundState _groundState;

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
            Debug.LogError(
                "PlayerActionConfiguration is not assigned in the inspector."
            );
            enabled = false;
            return;
        }
        if (_groundDetector == null)
        {
            Debug.LogError(
                "GroundDetector is not assigned in the inspector."
            );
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
        _groundState = _groundDetector.GetGroundState();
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
        _groundState = _groundDetector.GetGroundState();
    }

    protected virtual string GetAnimationName()
    {
        return AnimationTransitions.IGNORED_ANIMATION_NAME;
    }

    protected FacingDirectionType FacingDirection
    {
        get => _facingDirection;
        set
        {
            _facingDirection = value;
            _animationTransitions.SetFacingDirection(value);
        }
    }

    protected void _ApplyMovement(Vector2 direction)
    {
        if (CurrentGroundState.IsGrounded)
            ApplyMovementGrounded(direction);
        else
            ApplyMovementAirborne(direction);

        return;

        Vector2 groundVelocity = CurrentGroundState.GroundVelocity;
        _rigidBody.linearVelocity = new Vector2(
            direction.x * _actionConfiguration._moveSpeed + groundVelocity.x,
            _rigidBody.linearVelocity.y
        );
    }

    protected void ApplyMovementGrounded(Vector2 direction)
    {
        var alignedDirection = _AlignToGround(direction);
        Vector2 groundVelocity = CurrentGroundState.GroundVelocity;
        float groundFriction = CurrentGroundState.GroundFriction;

        float targetVelocityX = alignedDirection.x * _actionConfiguration._moveSpeed + groundVelocity.x;
        float currentVelocityX = _rigidBody.linearVelocity.x;
        float deltaVx = targetVelocityX - currentVelocityX;
        float adjustedDeltaVx = deltaVx * groundFriction;
        _rigidBody.AddForce(new Vector2(adjustedDeltaVx * _rigidBody.mass, 0f), ForceMode2D.Impulse);
    }

    protected void ApplyMovementAirborne(Vector2 direction)
    {
        Vector2 groundVelocity = CurrentGroundState.GroundVelocity;
        float targetVelocityX = direction.x * _actionConfiguration._moveSpeed + groundVelocity.x;
        float currentVelocityX = _rigidBody.linearVelocity.x;
        float deltaVx = targetVelocityX - currentVelocityX;
        float adjustedDeltaVx = deltaVx * _actionConfiguration._airControlFactor;
        _rigidBody.AddForce(new Vector2(adjustedDeltaVx * _rigidBody.mass, 0f), ForceMode2D.Impulse);
    }

    protected void _ApplyJump()
    {
        if (!CurrentGroundState.IsGrounded)
            return;

        float deltaVy = Mathf.Max(
            _actionConfiguration._jumpInitialVelocity - _rigidBody.linearVelocity.y,
            0f
        );
        _rigidBody.AddForce(Vector2.up * deltaVy * _rigidBody.mass, ForceMode2D.Impulse);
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

    protected Vector2 CurrentLinearVelocity => _rigidBody.linearVelocity;

    protected GroundDetector.GroundState CurrentGroundState => _groundState;

    private Vector2 _AlignToGround(Vector2 direction)
    {
        Vector2 groundNormal = CurrentGroundState.GroundNormal;
        Vector2 rightVector = new Vector2(groundNormal.y, -groundNormal.x);
        return direction.ComplexMultiply(rightVector);
    }
}
