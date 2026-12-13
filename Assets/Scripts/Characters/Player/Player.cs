using System;
using UnityEngine;
using UnityEngine.InputSystem;
using static Constants;

[RequireComponent(typeof(PlayerInputSetup))]
[RequireComponent(typeof(StageSceneContextReadonlyAccess))]
public partial class Player : Character
{
    private static readonly int _COLLIDER_MATERIAL_INDEX_GROUNDED = 0;
    private static readonly int _COLLIDER_MATERIAL_INDEX_AIRBORNE = 1;

    public event Action<Player> OnGoal;
    public event Action<DeathReason> OnDied;

    private IPlayerState _currentState;

    private PlayerExternalEffectApplier _externalEffectApplier;
    private Vector2 _inputDirection;
    private bool _isJumpInputPressed;
    private PilingDetector _pilingDetector;
    private ColliderMaterialSwitcher _colliderMaterialSwitcher;
    private Func<Vector2, Vector2> _inputDirectionConversion;
    private IPlayerStateContext _stateContext;

    private StageSceneContextReadonlyAccess _stageContextAccess;

    public bool IsInGoalState => _currentState?.HasReachedGoal ?? false;
    public bool IsAlive => _currentState?.IsAlive ?? true;
    public Vector2 InputDirection => _inputDirection;

    protected override void Awake()
    {
        base.Awake();

        _stageContextAccess = GetComponent<StageSceneContextReadonlyAccess>();
        _pilingDetector = GetComponentInChildren<PilingDetector>();
        if ( _pilingDetector == null )
        {
            Debug.LogError(
                "PilingDetector component not found on Player GameObject or its children.",
                this
            );
        }
        _colliderMaterialSwitcher = GetComponentInChildren<ColliderMaterialSwitcher>();
        if ( _colliderMaterialSwitcher == null )
        {
            Debug.LogError(
                "ColliderMaterialSwitcher component not found on Player GameObject or its children.",
                this
            );
            enabled = false;
            return;
        }

        _stateContext = new StateContext(this);
        _externalEffectApplier = new PlayerExternalEffectApplier();
    }

    protected override void Start()
    {
        // Character側でInitializeが呼ばれるので，ここでは呼ばない
        base.Start();
    }

    protected override void Initialize()
    {
        base.Initialize();
        _ChangeState(_CreateInitialState());
    }

    protected override void Update()
    {
        base.Update();
        _currentState?.Update(_inputDirection);
    }

    protected override string GetAnimationName()
    {
        return _currentState?.GetAnimationName() ?? AnimationTransitions.IGNORED_ANIMATION_NAME;
    }

    protected override void FixedUpdate()
    {
        // ExplictFixedUpdateで更新を行うため，ここでは何もしない
    }

    public void ExplicitFixedUpdate()
    {
        base.FixedUpdate();
        _externalEffectApplier.UpdateEffectState();
        _currentState?.FixedUpdate(_inputDirection);
        _UpdateColliderMaterial();
    }

    protected override void OnGamePlayStart()
    {
        base.OnGamePlayStart();
        _ChangeState(_CreateGamePlayStartState());
    }

    public void SetupPlayerInput(int playerIndex)
    {
        var inputSetup = GetComponent<PlayerInputSetup>();
        inputSetup.Setup(playerIndex);
    }

    public void OnMoveInput(InputAction.CallbackContext context)
    {
        _inputDirection = context.ReadValue<Vector2>();
    }

    public void OnJumpInput(InputAction.CallbackContext context)
    {
        _isJumpInputPressed = context.performed;

        if (!context.performed)
            return;

        _currentState?.OnJumpInput();
    }

    public void Die(DeathReason deathReason)
    {
        _currentState?.Die(deathReason);
    }

    public void Goal()
    {
        _currentState?.Goal();
    }

    public void Freeze()
    {
        _currentState?.Freeze();
    }

    public void SetExternalEffect(IExternalEffect externalEffect)
    {
        _externalEffectApplier.SetExternalEffect(externalEffect);
    }

    private void _ChangeState(IPlayerState nextState)
    {
        if (nextState == null)
        {
            Debug.LogError("Next state is null.", this);
            return;
        }

        _currentState?.OnDisabled();
        _currentState = nextState;
        _currentState.OnEnabled();
    }

    private void _MoveByInput(Vector2 inputDirection)
    {
        Vector2 direction =
            _inputDirectionConversion != null
                ? _inputDirectionConversion(inputDirection)
                : inputDirection;
        ApplyMovement(direction, _pilingDetector.ComputeLoadScale());
    }

    private bool _TryJump()
    {
        if (!CurrentGroundState.IsSupported)
            return false;

        ApplyJump();
        return true;
    }

    private void _NotifyDied(DeathReason deathReason)
    {
        OnDied?.Invoke(deathReason);
    }

    private void _NotifyGoalReached()
    {
        OnGoal?.Invoke(this);
    }

    private IPlayerState _CreateInitialState()
    {
        // リスタート時はEntranceStateを経由せずにゲームプレイ開始状態に遷移する
        if (_stageContextAccess.AfterRestart)
            return _CreateGamePlayStartState();

        return new EntranceState(_stateContext);
    }

    private IPlayerState _CreateGamePlayStartState()
    {
        return CurrentGroundState.IsSupported
            ? new GroundState(_stateContext)
            : new AirState(_stateContext);
    }

    private void _UpdateColliderMaterial()
    {
        if (_colliderMaterialSwitcher == null)
            return;

        _colliderMaterialSwitcher.SetMaterial(CurrentGroundState.IsSupported
            ? _COLLIDER_MATERIAL_INDEX_GROUNDED
            : _COLLIDER_MATERIAL_INDEX_AIRBORNE
        );
    }
}
