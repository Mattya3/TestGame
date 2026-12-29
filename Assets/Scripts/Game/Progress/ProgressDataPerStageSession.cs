using System.Collections.Generic;
using UnityEngine;

public class ProgressDataPerStageSession
{
    private int _numCoins = 0;
    private int _restartCount = 0;
    private HashSet<ulong> _collectedCoinIds = new HashSet<ulong>();
    private HashSet<ulong> _reachedCheckPointIds = new HashSet<ulong>();
    private ulong _topPriorityReachedCheckPointId = ulong.MaxValue;
    private int _topPriorityReachedCheckPointPriority = int.MinValue;

    public int NumCoins => _numCoins;
    public int RestartCount => _restartCount;
    public IReadOnlyCollection<ulong> CollectedCoinIds => _collectedCoinIds;
    public bool IsAnyCheckPointReached => _topPriorityReachedCheckPointId != ulong.MaxValue;

    public bool IsCheckPointReached(ulong checkPointId) =>
        _reachedCheckPointIds.Contains(checkPointId);

    public ulong TopPriorityReachedCheckPointId => _topPriorityReachedCheckPointId;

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

        if (
            _topPriorityReachedCheckPointId == ulong.MaxValue
            || checkPoint.Priority > _topPriorityReachedCheckPointPriority
        )
        {
            _topPriorityReachedCheckPointId = checkPoint.Id;
            _topPriorityReachedCheckPointPriority = checkPoint.Priority;
        }

        return true;
    }
}
