using UnityEngine;

[RequireComponent(typeof(StageSceneContextMutableAccess))]
[RequireComponent(typeof(CharacterEffectsPlayer))]
public class PlayerCoinCollector : MonoBehaviour, ICoinCollector
{
    private CharacterEffectsPlayer _characterEffectsPlayer;
    private StageSceneContextMutableAccess _stageSceneContextAccess;

    private void Awake()
    {
        _characterEffectsPlayer = GetComponent<CharacterEffectsPlayer>();
        _stageSceneContextAccess = GetComponent<StageSceneContextMutableAccess>();
    }

    public void CollectCoin(Coin coin)
    {
        // コイン加算
        _stageSceneContextAccess.AddCoins(coin.Amount);

        // エフェクト
        string effectKey = coin.AcquisitionEffectKey;
        if (!string.IsNullOrEmpty(effectKey))
            _characterEffectsPlayer.Play(effectKey, coin.transform.position);
    }
}
