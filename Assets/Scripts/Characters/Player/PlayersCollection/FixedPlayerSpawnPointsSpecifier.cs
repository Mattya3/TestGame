using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;

public class FixedPlayerSpawnPointsSpecifier : MonoBehaviour, IPlayerSpawnPointsSpecifier
{
    [SerializeField]
    private List<Transform> _spawnPoints = new List<Transform>();

    private ReadOnlyCollection<Transform> _spawnPointsReadOnly;

    private void Awake()
    {
        if (Application.isEditor)
            _ValidateSpawnPoints();
    }

    public ReadOnlyCollection<Transform> GetPlayerSpawnPoints()
    {
        _EnsureReadOnlyCollection();
        return _spawnPointsReadOnly;
    }

    private void _EnsureReadOnlyCollection()
    {
        if (_spawnPointsReadOnly == null)
        {
            _spawnPointsReadOnly = new ReadOnlyCollection<Transform>(_spawnPoints);
        }
    }

    private void _ValidateSpawnPoints()
    {
        var checkPointsInScene = FindObjectsByType<CheckPoint>(FindObjectsSortMode.None);
        if (checkPointsInScene.Length != 0)
        {
            Debug.LogWarning(
                $"シーン内にチェックポイントが存在します({checkPointsInScene.Length})が、固定スポーンポイント指定ではチェックポイントは使用されません。",
                this
            );
        }
    }
}
