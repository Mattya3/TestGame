using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using static Constants;

[RequireComponent(typeof(GameEventRegistrationAccess))]
public abstract class MonoEventReactingBehaviour : MonoBehaviour
{
    private GameEventRegistrationAccess _eventRegistrationAccess;

    private readonly Dictionary<GameEvent, (string MethodName, Action Handler)> _eventHandlers;

    protected MonoEventReactingBehaviour()
    {
        _eventHandlers = new Dictionary<GameEvent, (string, Action)>
        {
            { GameEvent.GamePlayStart, (nameof(OnGamePlayStart), OnGamePlayStart) },
            { GameEvent.Success, (nameof(OnSuccess), OnSuccess) },
            { GameEvent.Failure, (nameof(OnFailure), OnFailure) },
            { GameEvent.SceneEnd, (nameof(OnSceneEnd), OnSceneEnd) },
            { GameEvent.AcquireItem, (nameof(OnAcquireItem), OnAcquireItem) },
        };
    }

    protected virtual void OnEnable()
    {
        RegisterEventActions();
    }

    protected virtual void OnDisable()
    {
        UnregisterEventActions();
    }

    protected virtual void OnGamePlayStart() { }

    protected virtual void OnSuccess() { }

    protected virtual void OnFailure() { }

    protected virtual void OnSceneEnd() { }

    protected virtual void OnAcquireItem() { }

    protected virtual void OnGameEvent(GameEvent gameEvent) { }

    // オーバーライドするが，イベントを登録したくない場合はfalseを返すように実装
    protected virtual bool _ShouldSubscribe(GameEvent gameEvent) => true;

    protected void RegisterEventActions()
    {
        _GetEventRegistrationAccess();

        foreach (var kvp in _eventHandlers)
        {
            var gameEvent = kvp.Key;
            var (methodName, handler) = kvp.Value;
            if (_IsOverridden(methodName) && _ShouldSubscribe(gameEvent))
                _eventRegistrationAccess?.RegisterEventAction(gameEvent, handler);
        }
        if (_IsOverridden(nameof(OnGameEvent)))
            _eventRegistrationAccess?.RegisterArgumentedEventAction(OnGameEvent);
    }

    protected void UnregisterEventActions()
    {
        _GetEventRegistrationAccess();

        foreach (var kvp in _eventHandlers)
        {
            var gameEvent = kvp.Key;
            var (methodName, handler) = kvp.Value;
            if (_IsOverridden(methodName) && _ShouldSubscribe(gameEvent))
                _eventRegistrationAccess?.UnregisterEventAction(gameEvent, handler);
        }
        if (_IsOverridden(nameof(OnGameEvent)))
            _eventRegistrationAccess?.UnregisterArgumentedEventAction(OnGameEvent);
    }

    private void _GetEventRegistrationAccess()
    {
        if (_eventRegistrationAccess == null)
            _eventRegistrationAccess = GetComponent<GameEventRegistrationAccess>();
    }

    private bool _IsOverridden(string methodName)
    {
        var method = GetType()
            .GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public
            );

        return method != null && method.DeclaringType != typeof(MonoEventReactingBehaviour);
    }
}
