using UnityEngine;

public class GroundState : PlayableState
{
    private static readonly string _EFFECT_KEY_JUMP = "Jump";
    private static readonly float UNSTABLE_ANIMATION_THRESHOLD = 0.9f;
    private static readonly float UNSTABLE_ANIMATION_SMOOTHING_TIME = 0.1f;

    private bool _jumpRequested = false;
    private SmoothedCondition _isUnstableAnimationPlayed;

    public GroundState(IPlayerStateContext context)
        : base(context)
    {
        _isUnstableAnimationPlayed = new SmoothedCondition(
            UNSTABLE_ANIMATION_SMOOTHING_TIME,
            UNSTABLE_ANIMATION_THRESHOLD,
            !Context.IsSupportedFromFeet()
        );
    }

    public override void FixedUpdate(Vector2 inputDirection)
    {
        base.FixedUpdate(inputDirection);

        Context.SetFacingDirectionByVector(inputDirection);

        _UpdateState();
        Context.MoveByInput(inputDirection);
        _TryJump();
    }

    public override void OnJumpInput()
    {
        _jumpRequested = true;
    }

    public override bool IsFootFrictionEnabled => Context.IsOnRegularFlatGround();

    public override string GetAnimationName()
    {
        // 足元で接地していない場合は不安定アニメーションにする
        _isUnstableAnimationPlayed.Update(!Context.IsSupportedFromFeet(), Time.deltaTime);
        if (_isUnstableAnimationPlayed.IsSatisfied)
            return "OnUnstableGround";

        return Mathf.Approximately(Context.CurrentInputDirection.x, 0) ? "Idle" : "Run";
    }

    private void _UpdateState()
    {
        if (!Context.IsGrounded())
        {
            if (Context.TrySnapToGround())
                return;

            Context.ChangeState(new AirState(Context));
            return;
        }
    }

    private void _TryJump()
    {
        if (!Context.IsGrounded())
            return;
        if (!_jumpRequested)
            return;

        _jumpRequested = false;

        if (!Context.TryJump())
            return;

        Context.PlayCharacterEffect(_EFFECT_KEY_JUMP);
        Context.ChangeState(new AirState(Context, true));
    }
}
