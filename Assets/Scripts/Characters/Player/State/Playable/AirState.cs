using UnityEngine;

public class AirState : PlayableState
{
    private const float DefaultCoyoteTime = 0.1f;
    private const string JumpEffectKey = "Jump";
    private static readonly string _EFFECT_KEY_LAND = "Land";
    private static readonly float _RISING_ANIMATION_SMOOTHING_TIME = 0.1f;
    private static readonly float _RISING_ANIMATION_THRESHOLD = 0.9f;

    private readonly float _coyoteTime;
    private bool _jumpRequested = false;
    private bool _enteredByJump = false;
    private bool _isJumping = false;
    private SmoothedCondition _isRisingAnimationPlayed;

    public bool IsJumpable => base.ElapsedTimeInState < _coyoteTime;

    public AirState(IPlayerStateContext context, bool jump = false)
        : base(context)
    {
        _coyoteTime = jump ? 0f : DefaultCoyoteTime;
        _enteredByJump = jump;
        _isJumping = jump;
        _isRisingAnimationPlayed = new SmoothedCondition(
            _RISING_ANIMATION_SMOOTHING_TIME,
            _RISING_ANIMATION_THRESHOLD,
            Context.CurrentLinearVelocity.y > 0f
        );
    }

    public override void FixedUpdate(Vector2 inputDirection)
    {
        base.FixedUpdate(inputDirection);

        // ジャンプボタンを離すとジャンプ中フラグを解除
        if (!Context.IsJumpInputPressed)
            _isJumping = false;

        // 上昇中かつジャンプ中でない場合は上昇速度を減衰させる
        if (_enteredByJump && Context.CurrentLinearVelocity.y > 0 && !_isJumping)
            Context.ApplyJumpVelocityDamping();

        Context.MoveByInput(inputDirection);
        _TryJump();

        if (Context.IsGrounded())
        {
            if (Context.IsOnRegularFlatGround())
                Context.PlayCharacterEffect(_EFFECT_KEY_LAND);
            Context.ChangeState(new GroundState(Context));
        }

        _isRisingAnimationPlayed.Update(Context.CurrentLinearVelocity.y > 0f, Time.deltaTime);
    }

    public override void OnJumpInput()
    {
        _jumpRequested = true;
    }

    public override bool IsFootFrictionEnabled =>
        Mathf.Approximately(Context.CurrentInputDirection.x, 0f);
    public override bool IsHeadFrictionEnabled => false;

    public override string GetAnimationName()
    {
        return _isRisingAnimationPlayed.IsSatisfied ? "AirUp" : "AirDown";
    }

    private void _TryJump()
    {
        if (!_jumpRequested)
            return;

        _jumpRequested = false;

        if (Context.IsGrounded() || !Context.TryJump())
            return;

        Context.PlayCharacterEffect(JumpEffectKey);
        Context.ChangeState(new AirState(Context, true));
    }
}
