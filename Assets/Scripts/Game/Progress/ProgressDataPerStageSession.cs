using System.Collections.Generic;
using UnityEngine;

public class ProgressDataPerStageSession
{
    private int _numCoins = 0;
    private int _restartCount = 0;
    private HashSet<ulong> _collectedCoinIds = new HashSet<ulong>();
    private HashSet<ulong> _reachedCheckPointIds = new HashSet<ulong>();
    private CheckPoint _topPriorityReachedCheckPoint = null;

    public int NumCoins => _numCoins;
    public int RestartCount => _restartCount;
    public IReadOnlyCollection<ulong> CollectedCoinIds => _collectedCoinIds;
    public IReadOnlyCollection<ulong> ReachedCheckPointIds => _reachedCheckPointIds;
    public bool IsCheckPointReached(ulong checkPointId) => _reachedCheckPointIds.Contains(checkPointId);

    public ProgressDataPerStageSession(ProgressDataPerGameMode dataPerGameMode)
    {
        _numCoins = dataPerGameMode.NumCoins;
    }

    public void Commit(ProgressDataPerAttempt dataPerAttempt)
    {
        _numCoins = dataPerAttempt.NumCoins;
        foreach (var coinId in dataPerAttempt.CollectedCoinIds)
            _collectedCoinIds.Add(coinId);
    }

    public void OnFailure()
    {
        _restartCount++;
    }

    public bool TryReachCheckPoint(CheckPoint checkPoint)
    {
        if (!_reachedCheckPointIds.Add(checkPoint.Id))
            return false;

        if (_topPriorityReachedCheckPoint == null || checkPoint.Priority > _topPriorityReachedCheckPoint.Priority)
            _topPriorityReachedCheckPoint = checkPoint;

        return true;
    }
}
