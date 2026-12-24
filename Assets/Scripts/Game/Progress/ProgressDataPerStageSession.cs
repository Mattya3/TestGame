using UnityEngine;

public class ProgressDataPerStageSession
{
    private int _numCoins = 0;

    public int NumCoins => _numCoins;

    public ProgressDataPerStageSession(ProgressDataPerGameMode dataPerGameMode)
    {
        _numCoins = dataPerGameMode.NumCoins;
    }

    public void Commit(ProgressDataPerAttempt dataPerAttempt)
    {
        _numCoins = dataPerAttempt.NumCoins;
    }
}
