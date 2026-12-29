using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;

[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(SoundEffectOutput))]
[RequireComponent(typeof(StageSceneContextReadonlyAccess))]
public class CheckPoint : MonoBehaviour
{
    private static readonly int REACHED_STATE_HASH = Animator.StringToHash("Reached");
    private static readonly int UNREACHED_STATE_HASH = Animator.StringToHash("Unreached");
    private static readonly int TRANSITION_TO_REACHED_STATE_HASH = Animator.StringToHash(
        "TransitionToReached"
    );

    [SerializeField]
    private int _priority;

    [SerializeField]
    private GameObject _reachEffectPrefab;

    [SerializeField]
    private List<Transform> _spawnPoints = new List<Transform>();

    private ulong _id;
    private bool _isReached = false;
    private EffectsCompositePlayer _effectsCompositePlayer;
    private Animator _animator;
    private StageSceneContextReadonlyAccess _stageSceneContextAccess;

    public int Priority => _priority;
    public ulong Id => _id;
    public ReadOnlyCollection<Transform> SpawnPoints => _spawnPoints.AsReadOnly();

    private void Awake()
    {
        _id = transform.position.XY().ToIntegerKey();
        _animator = GetComponent<Animator>();
        _stageSceneContextAccess = GetComponent<StageSceneContextReadonlyAccess>();
        _effectsCompositePlayer = new EffectsCompositePlayer(
            _reachEffectPrefab,
            GetComponentInChildren<SoundEffectOutput>(),
            null,
            null,
            GetComponentInChildren<Renderer>(),
            transform.position,
            transform.rotation,
            transform
        );

        if (Application.isEditor)
            _CheckUniquePriority();
    }

    private void Start()
    {
        // ステージ開始時にチェックポイントがすでに到達済みか確認
        if (_stageSceneContextAccess.IsCheckPointReached(_id))
        {
            _isReached = true;
            _animator.Play(REACHED_STATE_HASH);
        }
        else
        {
            _animator.Play(UNREACHED_STATE_HASH);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_isReached)
            return;

        Player player = other.GetComponentInParent<Player>();
        if (player == null)
            return;

        if (!player.TryReachCheckPoint(this))
            return;

        _isReached = true;

        // TODO: エフェクト追加・スプライトの変更
        _animator.Play(TRANSITION_TO_REACHED_STATE_HASH);
        _effectsCompositePlayer.PlayEffects();
    }

    private void _CheckUniquePriority()
    {
        // Debug用: 同じ優先度のチェックポイントが他に存在しないか確認
        CheckPoint[] allCheckPoints = FindObjectsByType<CheckPoint>(FindObjectsSortMode.None);
        foreach (var cp in allCheckPoints)
        {
            if (cp != this && cp.Priority == _priority)
            {
                Debug.LogWarning($"同じ優先度のチェックポイントが存在します: {_priority}", this);
            }
        }
    }
}
