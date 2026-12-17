using UnityEngine;

public class AirState : PlayableState
{
    private static readonly string _EFFECT_KEY_LAND = "Land";
    private static readonly float _RISING_THRESHOULD = 0.1f;

    private bool _enteredByJump = false;
    private bool _isJumping = false;

    public AirState(IPlayerStateContext context, bool jump = false)
        : base(context)
    {
        _enteredByJump = jump;
        _isJumping = jump;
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

        if (Context.IsGrounded())
        {
            if (Context.IsOnRegularFlatGround())
                Context.PlayCharacterEffect(_EFFECT_KEY_LAND);
            Context.ChangeState(new GroundState(Context));
        }
    }

    public override bool IsFootFrictionEnabled => Mathf.Approximately(Context.CurrentInputDirection.x, 0f);
    public override bool IsHeadFrictionEnabled => false;

    public override string GetAnimationName()
    {
        return Context.CurrentLinearVelocity.y > _RISING_THRESHOULD ? "AirUp" : "AirDown";
    }
}
