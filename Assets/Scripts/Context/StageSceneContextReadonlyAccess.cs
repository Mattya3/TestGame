using UnityEngine;

public class StageSceneContextReadonlyAccess : AccessComponent<IStageSceneContext>
{
    public bool AfterRestart => Reference != null && Reference.AfterRestart;
    public int NumCoins => Reference != null ? Reference.NumCoins : 0;
    public bool IsAnyCheckPointReached => Reference != null && Reference.IsAnyCheckPointReached;
    public ulong TopPriorityReachedCheckPointId =>
        Reference != null ? Reference.TopPriorityReachedCheckPointId : ulong.MaxValue;

    public bool IsCoinCollected(ulong coinId) =>
        Reference != null && Reference.IsCoinCollected(coinId);

    public bool IsCheckPointReached(ulong checkPointId) =>
        Reference != null && Reference.IsCheckPointReached(checkPointId);
}
