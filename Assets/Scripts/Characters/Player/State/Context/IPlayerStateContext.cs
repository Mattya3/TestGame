using UnityEngine;
using static Constants;

public interface IPlayerStateContext
{
    Object LogContext { get; }
    void ChangeState(IPlayerState nextState);
    void MoveByInput(Vector2 inputDirection);
    void ApplyJumpVelocityDamping();
    bool IsGrounded();
    bool IsSupportedFromFeet();
    bool IsOnRegularFlatGround();
    bool TryJump();
    bool TrySnapToGround();
    void FreezePhysics();
    void NotifyDied(DeathReason deathReason);
    void NotifyGoalReached();
    void SetAnimatorSpeed(float speed);
    void SetAnimatorUpdateMode(AnimatorUpdateMode updateMode);
    void CompleteCurrentAnimation();
    void PlayCharacterEffect(string effectKey);
    void StopCharacterEffect(string effectKey);

    Vector2 CurrentInputDirection { get; }
    bool IsJumpInputPressed { get; }
    Vector2 CurrentLinearVelocity { get; }

    Character.FacingDirectionType FacingDirection { get; set; }
    void SetFacingDirectionByVector(Vector2 direction)
    {
        if (direction.x > 0)
            FacingDirection = Character.FacingDirectionType.Right;
        else if (direction.x < 0)
            FacingDirection = Character.FacingDirectionType.Left;
    }
}
