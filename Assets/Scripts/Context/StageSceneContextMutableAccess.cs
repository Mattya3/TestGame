using UnityEngine;

public class StageSceneContextMutableAccess : AccessComponent<IStageSceneContext>
{
    public void CollectCoin(Coin coin)
    {
        Reference?.CollectCoin(coin);
    }
}
