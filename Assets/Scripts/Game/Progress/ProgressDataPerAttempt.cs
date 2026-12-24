using UnityEngine;

public class ProgressDataPerAttempt
{
    private int _numCoins = 0;

    public int NumCoins => _numCoins;

    public ProgressDataPerAttempt(ProgressDataPerStageSession dataPerStageSession)
    {
        _numCoins = dataPerStageSession.NumCoins;
    }

    public void AddCoins(int amount)
    {
        _numCoins += amount;
    }
}
