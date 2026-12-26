using UnityEngine;

public class StageSceneContextReadonlyAccess : AccessComponent<IStageSceneContext>
{
    public bool AfterRestart => Reference != null && Reference.AfterRestart;
    public int NumCoins => Reference != null ? Reference.NumCoins : 0;

    public bool IsCoinCollected(ulong coinId) =>
        Reference != null && Reference.IsCoinCollected(coinId);
}
