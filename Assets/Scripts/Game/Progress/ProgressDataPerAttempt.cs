using System.Collections.Generic;
using UnityEngine;

public class ProgressDataPerAttempt
{
    private int _numCoins = 0;
    private HashSet<ulong> _collectedCoinIds = new HashSet<ulong>();

    public int NumCoins => _numCoins;
    public IReadOnlyCollection<ulong> CollectedCoinIds => _collectedCoinIds;

    public bool IsCoinCollected(ulong coinId) => _collectedCoinIds.Contains(coinId);

    public ProgressDataPerAttempt(ProgressDataPerStageSession dataPerStageSession)
    {
        _numCoins = dataPerStageSession.NumCoins;
        _collectedCoinIds = new HashSet<ulong>(dataPerStageSession.CollectedCoinIds);
    }

    public void CollectCoin(Coin coin)
    {
        _numCoins += coin.Amount;
        _collectedCoinIds.Add(coin.Id);
    }
}
