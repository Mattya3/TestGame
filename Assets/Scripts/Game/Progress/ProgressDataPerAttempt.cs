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

    public bool TryCollectCoin(Coin coin)
    {
        if (_numCoins >= Constants.MAX_NUM_COINS)
            return false;
        if (!_collectedCoinIds.Add(coin.Id))
            return false;

        _numCoins += coin.Amount;
        if (_numCoins > Constants.MAX_NUM_COINS)
            _numCoins = Constants.MAX_NUM_COINS;
        return true;
    }
}
