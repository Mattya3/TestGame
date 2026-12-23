using UnityEngine;

public class PlayerCoinCollector : MonoBehaviour, ICoinCollector
{
    public void CollectCoin(Coin coin)
    {
        // Implement coin collection logic here
        int amount = coin.Amount;
    }
}
