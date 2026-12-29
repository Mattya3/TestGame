using System;
using UnityEngine;

[RequireComponent(typeof(GameManagerMutableAccess))]
public class StageSceneContext : MonoEventReactingBehaviour, IStageSceneContext
{
    private static StageSceneContext _instance;

    private event Action _onSceneEnd;
    private ProgressDataPerGameMode _progressDataPerGameMode;
    private ProgressDataPerStageSession _progressDataPerStageSession; // ステージセッションの初期化は，ワールドマップとの遷移が実装できてから作成する
    private ProgressDataPerAttempt _progressDataPerAttempt;

    private GameManagerMutableAccess _gameManagerAccess;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            // GameEventTriggerに登録されたイベントアクションはシーン終了時にクリアされるため、シーン再読み込み後にイベントアクションを再登録する必要がある。
            _instance.RegisterEventActions();
            _instance._OnSceneBegin();

            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);

        _CreateProgressDataInstances();
        _gameManagerAccess = GetComponent<GameManagerMutableAccess>();

        _OnSceneBegin();

        AccessComponent<IStageSceneContext>.RegisterReference(this);
    }

    public void EnsureInitialized() { }

    private void OnDestroy()
    {
        AccessComponent<IStageSceneContext>.UnregisterReference(this);

        if (_instance == this)
            _instance = null;
    }

    public bool AfterRestart => _progressDataPerStageSession.RestartCount > 0;
    public int NumCoins => _progressDataPerAttempt.NumCoins;
    public bool IsAnyCheckPointReached => _progressDataPerStageSession.IsAnyCheckPointReached;
    public ulong TopPriorityReachedCheckPointId =>
        _progressDataPerStageSession.TopPriorityReachedCheckPointId;

    public bool IsCoinCollected(ulong coinId) => _progressDataPerAttempt.IsCoinCollected(coinId);

    public bool IsCheckPointReached(ulong checkPointId) =>
        _progressDataPerStageSession.IsCheckPointReached(checkPointId);

    public bool TryCollectCoin(Coin coin)
    {
        bool collected = _progressDataPerAttempt.TryCollectCoin(coin);
        if (collected)
            _gameManagerAccess.HandleAcquireItem();
        return collected;
    }

    public bool TryReachCheckPoint(CheckPoint checkPoint)
    {
        bool reached = _progressDataPerStageSession.TryReachCheckPoint(checkPoint);
        if (reached)
            _progressDataPerStageSession.Commit(_progressDataPerAttempt);
        return reached;
    }

    protected override void OnSuccess()
    {
        _onSceneEnd += () =>
        {
            _progressDataPerStageSession.Commit(_progressDataPerAttempt);
            _progressDataPerGameMode.Commit(_progressDataPerStageSession);
        };
    }

    protected override void OnFailure()
    {
        _onSceneEnd += () =>
        {
            _progressDataPerStageSession.OnFailure();
        };
    }

    protected override void OnSceneEnd()
    {
        base.OnSceneEnd();
        _onSceneEnd?.Invoke();
        _onSceneEnd = null;
    }

    private void _OnSceneBegin()
    {
        _progressDataPerAttempt = new ProgressDataPerAttempt(_progressDataPerStageSession);
    }

    private void _CreateProgressDataInstances()
    {
        _progressDataPerGameMode = new ProgressDataPerGameMode();
        _progressDataPerStageSession = new ProgressDataPerStageSession(_progressDataPerGameMode);
        _progressDataPerAttempt = new ProgressDataPerAttempt(_progressDataPerStageSession);
    }
}
