using UnityEngine;
using System.Collections.Generic;

public class ProgressDataPerStageSession
{
    private int _numCoins = 0;
    private int _restartCount = 0;
    private HashSet<ulong> _collectedCoinIds = new HashSet<ulong>();

    public int NumCoins => _numCoins;
    public int RestartCount => _restartCount;
    public IReadOnlyCollection<ulong> CollectedCoinIds => _collectedCoinIds;

    public ProgressDataPerStageSession(ProgressDataPerGameMode dataPerGameMode)
    {
        _numCoins = dataPerGameMode.NumCoins;
        _restartCount = 0;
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
}
