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

#if UNITY_EDITOR
    [ContextMenu("現在のシーンのCheckPointを収集")]
    private void _CollectCheckPointsInScene()
    {
        var scene = gameObject.scene;
        if (!scene.IsValid() || !scene.isLoaded || Application.isPlaying)
            return;

        var checkPoints = new List<CheckPoint>();
        foreach (var root in scene.GetRootGameObjects())
            checkPoints.AddRange(root.GetComponentsInChildren<CheckPoint>(true));

        UnityEditor.Undo.RecordObject(this, "Collect CheckPoints In Scene");
        _checkPoints = checkPoints;
        UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(this);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
    }
#endif

    private void Awake()
    {
        _stageSceneContextAccess = GetComponent<StageSceneContextReadonlyAccess>();
        _spawnPointsReadOnly = new ReadOnlyCollection<Transform>(_spawnPoints);

        if (Application.isEditor)
        {
            _CheckForDuplicateCheckPoints();
            _ValidateCheckPoints();
            _ValidateSpawnPoints();
        }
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
            var targetCheckPoint = _checkPoints.Find(cp =>
                cp != null && cp.Id == targetCheckPointId
            );
            if (targetCheckPoint != null)
                _spawnPoints.AddRange(targetCheckPoint.SpawnPoints);
            else
            {
                _spawnPoints.AddRange(_initialSpawnPoints);
                Debug.LogWarning(
                    $"指定されたチェックポイントが見つかりませんでした: {targetCheckPointId}",
                    this
                );
            }
        }

        _isInitialized = true;
    }

    private void _ValidateCheckPoints()
    {
        var checkPointsInScene = FindObjectsByType<CheckPoint>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );
        HashSet<CheckPoint> checkPointsSet = new(_checkPoints);
        foreach (var checkPoint in checkPointsInScene)
        {
            if (!checkPointsSet.Contains(checkPoint))
            {
                Debug.LogWarning(
                    $"シーン内に設定されていないチェックポイントが存在します: {checkPoint.name}",
                    this
                );
            }
        }
    }

    private void _CheckForDuplicateCheckPoints()
    {
        var checkPointsSet = new HashSet<CheckPoint>();
        foreach (var checkPoint in _checkPoints)
        {
            if (checkPoint != null && !checkPointsSet.Add(checkPoint))
            {
                Debug.LogWarning(
                    $"重複しているチェックポイントが存在します: {checkPoint.name}",
                    this
                );
            }
        }
    }

    private void _ValidateSpawnPoints()
    {
        var playerPrefabsSpecifier = GetComponent<IPlayerPrefabsSpecifier>();
        if (playerPrefabsSpecifier == null)
        {
            Debug.LogError("IPlayerPrefabsSpecifier コンポーネントが見つかりません。", this);
            return;
        }
        var expectedPlayersCount = playerPrefabsSpecifier.PlayersCount;

        if (_initialSpawnPoints.Count != expectedPlayersCount)
        {
            Debug.LogError(
                $"初期スポーンポイントの数({_initialSpawnPoints.Count})が期待されるプレイヤー数({expectedPlayersCount})と一致しません。",
                this
            );
            return;
        }

        foreach (var checkPoint in _checkPoints)
        {
            if (checkPoint == null)
            {
                Debug.LogError("チェックポイントが設定されていません。", this);
                return;
            }
            if (checkPoint.SpawnPoints.Count != expectedPlayersCount)
            {
                Debug.LogError(
                    $"スポーンポイントの数({checkPoint.SpawnPoints.Count})が期待されるプレイヤー数({expectedPlayersCount})と一致しません。",
                    this
                );
                return;
            }
            foreach (var spawnPoint in checkPoint.SpawnPoints)
            {
                if (spawnPoint == null)
                {
                    Debug.LogError("スポーンポイントが設定されていません。", this);
                    return;
                }
            }
        }
    }
}
