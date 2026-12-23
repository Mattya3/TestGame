using UnityEngine;

public class CoinCollector : MonoBehaviour, ICoinCollector
{
    public void CollectCoin(Coin coin)
    {
        // Implement coin collection logic here
        int amount = coin.Amount;
    }
}
