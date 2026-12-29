using UnityEngine;

public class StageSceneContextMutableAccess : AccessComponent<IStageSceneContext>
{
    public bool TryCollectCoin(Coin coin)
    {
        return Reference?.TryCollectCoin(coin) ?? false;
    }

    public bool TryReachCheckPoint(CheckPoint checkPoint)
    {
        return Reference?.TryReachCheckPoint(checkPoint) ?? false;
    }
}
