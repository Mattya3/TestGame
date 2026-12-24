using UnityEngine;

public class ProgressDataPerGameMode
{
    private int _numCoins = 0;

    public int NumCoins => _numCoins;

    public void Commit(ProgressDataPerStageSession dataPerStageSession)
    {
        _numCoins = dataPerStageSession.NumCoins;
    }
}
