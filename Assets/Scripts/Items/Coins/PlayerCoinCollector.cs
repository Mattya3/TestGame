using UnityEngine;


[RequireComponent(typeof(CharacterEffectsPlayer))]
public class PlayerCoinCollector : MonoBehaviour, ICoinCollector
{
    private CharacterEffectsPlayer _characterEffectsPlayer;

    private void Awake()
    {
        _characterEffectsPlayer = GetComponent<CharacterEffectsPlayer>();
    }

    public void CollectCoin(Coin coin)
    {
        // Implement coin collection logic here
        int amount = coin.Amount;

        // エフェクト
        string effectKey = coin.AcquisitionEffectKey;
        if (!string.IsNullOrEmpty(effectKey))
            _characterEffectsPlayer.Play(effectKey, coin.transform.position);
    }
}
