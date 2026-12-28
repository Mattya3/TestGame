using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using UnityEngine;
using static Constants;

[RequireComponent(typeof(GameManagerMutableAccess))]
public class PlayersCollection : MonoBehaviour, IPlayersCollection
{
    private List<Player> _players = new();
    private List<Player> _sortedPlayers = new();
    private GameManagerMutableAccess _gameManagerAccess;

    private List<Vector3> _positionsList = new List<Vector3>();
    private ReadOnlyCollection<Vector3> _positionsReadOnly;

    private List<Bounds> _boundsList = new List<Bounds>();
    private ReadOnlyCollection<Bounds> _boundsReadOnly;

    private List<Vector2> _inputDirectionsList = new List<Vector2>();
    private ReadOnlyCollection<Vector2> _inputDirectionsReadOnly;

    private List<bool> _aliveFlagsList = new List<bool>();
    private ReadOnlyCollection<bool> _aliveFlagsReadOnly;

    private IPlayerPrefabsSpecifier _playerPrefabsSpecifier;
    private IPlayerSpawnPointsSpecifier _playerSpawnPointsSpecifier;

    private bool _isInitialized = false;

    private bool _areAllPlayersAlive = true;

    private void Awake()
    {
        _gameManagerAccess = GetComponent<GameManagerMutableAccess>();
        _playerPrefabsSpecifier = GetComponent<IPlayerPrefabsSpecifier>();
        _playerSpawnPointsSpecifier = GetComponent<IPlayerSpawnPointsSpecifier>();

        _positionsReadOnly = new ReadOnlyCollection<Vector3>(_positionsList);
        _boundsReadOnly = new ReadOnlyCollection<Bounds>(_boundsList);
        _inputDirectionsReadOnly = new ReadOnlyCollection<Vector2>(_inputDirectionsList);
        _aliveFlagsReadOnly = new ReadOnlyCollection<bool>(_aliveFlagsList);

        if (_playerPrefabsSpecifier == null)
        {
            Debug.LogError("IPlayerPrefabsSpecifierが見つかりません。");
            enabled = false;
            return;
        }
        if (_playerSpawnPointsSpecifier == null)
        {
            Debug.LogError("IPlayerSpawnPointsSpecifierが見つかりません。");
            enabled = false;
            return;
        }

        AccessComponent<IPlayersCollection>.RegisterReference(this);
    }

    public void EnsureInitialized()
    {
        if (_isInitialized)
            return;

        _CreatePlayers();
        _EnsurePlayersInitialized();

        _isInitialized = true;
    }

    private void _CreatePlayers()
    {
        var playerPrefabs = _playerPrefabsSpecifier.GetPlayerPrefabs();
        if (playerPrefabs.Count == 0)
        {
            Debug.LogError("プレイヤのPrefabが指定されていません。");
            enabled = false;
            return;
        }
        var spawnPoints = _playerSpawnPointsSpecifier.GetPlayerSpawnPoints();
        if (spawnPoints.Count < playerPrefabs.Count)
        {
            Debug.LogError("プレイヤのSpawnPointが足りません。");
            enabled = false;
            return;
        }
        if (PlayerInputSetup.AreInputDevicesAvailable(playerPrefabs.Count) == false)
        {
            Debug.LogError("プレイヤの入力デバイスが足りません。");
            enabled = false;
            // TODO: シーンを終了する処理を追加
            return;
        }
        // 先にプレイヤ全員分の検証を行い、問題がなければプレイヤを生成する
        for (int i = 0; i < playerPrefabs.Count; i++)
        {
            var prefab = playerPrefabs[i];
            if (prefab == null)
            {
                Debug.LogError($"プレイヤのPrefabがnullです。インデックス: {i}");
                enabled = false;
                return;
            }
            if (spawnPoints[i] == null)
            {
                Debug.LogError($"プレイヤのSpawnPointがnullです。インデックス: {i}");
                enabled = false;
                return;
            }
            if (prefab.GetComponent<Player>() == null)
            {
                Debug.LogError(
                    $"プレイヤのPrefabにPlayerコンポーネントがアタッチされていません。インデックス: {i}"
                );
                enabled = false;
                return;
            }
        }
        for (int i = 0; i < playerPrefabs.Count; i++)
        {
            var playerInstance = Instantiate(
                playerPrefabs[i],
                spawnPoints[i].position,
                spawnPoints[i].rotation
            );
            var playerComponent = playerInstance.GetComponent<Player>();
            playerComponent.SetupPlayerInput(i);
            _RegisterPlayer(playerComponent);
        }
    }

    private void _EnsurePlayersInitialized()
    {
        foreach (var player in _players)
        {
            if (player.isActiveAndEnabled)
                player.EnsureInitialized();
        }
    }

    private void OnDestroy()
    {
        AccessComponent<IPlayersCollection>.UnregisterReference(this);
    }

    private void FixedUpdate()
    {
        // プレイヤのExplictFixedUpdateを呼び出すことで、プレイヤのFixedUpdateを制御
        // 上にいるプレイヤほど先にFixedUpdateが呼ばれるようにする
        _sortedPlayers.Clear();
        _sortedPlayers.AddRange(_players);
        _sortedPlayers.Sort(
            (a, b) =>
            {
                float aDepth = Vector2.Dot(a.RigidbodyPosition, a.NormalizedGravity);
                float bDepth = Vector2.Dot(b.RigidbodyPosition, b.NormalizedGravity);
                return aDepth.CompareTo(bDepth);
            }
        );

        foreach (var player in _sortedPlayers)
        {
            if (player.isActiveAndEnabled)
                player.ExplicitFixedUpdate();
        }
    }

    private void _RegisterPlayer(Player player)
    {
        if (_players.Contains(player))
            return;

        _players.Add(player);
        player.OnDied += (reason) =>
        {
            _HandlePlayerDeath(player, reason);
        };
        player.OnGoal += (player) =>
        {
            _HandlePlayerGoal(player);
        };
    }

    private void _HandlePlayerDeath(Player deadPlayer, DeathReason deathReason)
    {
        if (!_areAllPlayersAlive)
            return;
        _areAllPlayersAlive = false;

        _FreezeAllPlayers();
        _gameManagerAccess.HandleFailure();
    }

    private void _HandlePlayerGoal(Player player)
    {
        if (!_areAllPlayersAlive)
            return;

        if (!_AllPlayersReachedGoal())
            return;

        _gameManagerAccess.HandleSuccess();
    }

    private void _FreezeAllPlayers()
    {
        foreach (var player in _players)
        {
            player.Freeze();
        }
    }

    private bool _AllPlayersReachedGoal()
    {
        return _players.Count > 0 && _players.All(player => player.IsInGoalState);
    }

    public int Count => _players.Count;

    public ReadOnlyCollection<Vector3> Positions
    {
        get
        {
            _positionsList.Clear();
            foreach (var player in _players)
            {
                _positionsList.Add(player.transform.position);
            }
            return _positionsReadOnly;
        }
    }

    public ReadOnlyCollection<Bounds> BoundsList
    {
        get
        {
            _boundsList.Clear();
            foreach (var player in _players)
            {
                _boundsList.Add(player.Bounds);
            }
            return _boundsReadOnly;
        }
    }

    public ReadOnlyCollection<Vector2> InputDirections
    {
        get
        {
            _inputDirectionsList.Clear();
            foreach (var player in _players)
            {
                _inputDirectionsList.Add(player.InputDirection);
            }
            return _inputDirectionsReadOnly;
        }
    }

    public ReadOnlyCollection<bool> AliveFlags
    {
        get
        {
            _aliveFlagsList.Clear();
            foreach (var player in _players)
            {
                _aliveFlagsList.Add(player.IsAlive);
            }
            return _aliveFlagsReadOnly;
        }
    }

    public IExternalEffectTarget CreatePlayerExternalEffectTarget(int index)
    {
        if (index < 0 || index >= _players.Count)
            throw new System.ArgumentOutOfRangeException(nameof(index));

        return new Player.PlayerExternalEffectTarget(_players[index]);
    }

    public void SetExternalEffect(int index, IExternalEffect externalEffect)
    {
        if (index < 0 || index >= _players.Count)
            throw new System.ArgumentOutOfRangeException(nameof(index));

        _players[index].SetExternalEffect(externalEffect);
    }
}
