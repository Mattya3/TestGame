using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;

[RequireComponent(typeof(StageSceneContextReadonlyAccess))]
public class CheckPointPlayerSpawnPointsSpecifier : MonoBehaviour, IPlayerSpawnPointsSpecifier
{
    [SerializeField]
    private List<Transform> _initialSpawnPoints = new List<Transform>();

    [SerializeField]
    private List<CheckPoint> _checkPoints = new List<CheckPoint>();

    private bool _isInitialized = false;
    private List<Transform> _spawnPoints = new List<Transform>();
    private ReadOnlyCollection<Transform> _spawnPointsReadOnly;
    private StageSceneContextReadonlyAccess _stageSceneContextAccess;

    private void Awake()
    {
        _stageSceneContextAccess = GetComponent<StageSceneContextReadonlyAccess>();
        _spawnPointsReadOnly = new ReadOnlyCollection<Transform>(_spawnPoints);
    }

    private void Start()
    {
        if (!_isInitialized)
            _Initialize();
    }

    public ReadOnlyCollection<Transform> GetPlayerSpawnPoints()
    {
        if (!_isInitialized)
            _Initialize();
        return _spawnPointsReadOnly;
    }

    private void _Initialize()
    {
        if (!_stageSceneContextAccess.IsAnyCheckPointReached)
        {
            _spawnPoints.AddRange(_initialSpawnPoints);
        }
        else
        {
            var targetCheckPointId = _stageSceneContextAccess.TopPriorityReachedCheckPointId;
            var targetCheckPoint = _checkPoints.Find(cp => cp.Id == targetCheckPointId);
            if (targetCheckPoint != null)
                _spawnPoints.AddRange(targetCheckPoint.SpawnPoints);
            else
            {
                _spawnPoints.AddRange(_initialSpawnPoints);
                Debug.LogWarning($"指定されたチェックポイントが見つかりませんでした: {targetCheckPointId}", this);
            }
        }

        _isInitialized = true;
    }
}
