using UnityEngine;

public class ProgressDataPerStageSession
{
    private int _numCoins = 0;
    private int _restartCount = 0;

    public int NumCoins => _numCoins;
    public int RestartCount => _restartCount;

    public ProgressDataPerStageSession(ProgressDataPerGameMode dataPerGameMode)
    {
        _numCoins = dataPerGameMode.NumCoins;
        _restartCount = 0;
    }

    public void Commit(ProgressDataPerAttempt dataPerAttempt)
    {
        _numCoins = dataPerAttempt.NumCoins;
    }

    public void OnFailure()
    {
        _restartCount++;
    }
}
