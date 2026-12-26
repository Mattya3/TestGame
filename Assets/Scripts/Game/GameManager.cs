using UnityEngine;
using static Constants;

[RequireComponent(typeof(GameEventTriggerAccess))]
public class GameManager : MonoBehaviour, IGameManager
{
    private GameEventTriggerAccess _gameEventTriggerAccess;

    private void Awake()
    {
        _gameEventTriggerAccess = GetComponent<GameEventTriggerAccess>();
        AccessComponent<IGameManager>.RegisterReference(this);
    }

    public void EnsureInitialized() { }

    private void OnDestroy()
    {
        AccessComponent<IGameManager>.UnregisterReference(this);
    }

    public void HandlePlayStart()
    {
        _gameEventTriggerAccess.TriggerEventActions(GameEvent.GamePlayStart);
    }

    public void HandleFailure()
    {
        _gameEventTriggerAccess.TriggerEventActions(GameEvent.Failure);
    }

    public void HandleSuccess()
    {
        _gameEventTriggerAccess.TriggerEventActions(GameEvent.Success);
    }

    public void HandleSceneEnd()
    {
        _gameEventTriggerAccess.TriggerEventActions(GameEvent.SceneEnd);
    }

    public void HandleAcquireItem()
    {
        _gameEventTriggerAccess.TriggerEventActions(GameEvent.AcquireItem);
    }
}
