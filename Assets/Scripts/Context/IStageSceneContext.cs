public interface IStageSceneContext : IAccessTarget
{
    public bool AfterRestart { get; }
    public int NumCoins { get; }
    public bool IsAnyCheckPointReached { get; }
    public ulong TopPriorityReachedCheckPointId { get; }
    public bool IsCoinCollected(ulong coinId);
    public bool IsCheckPointReached(ulong checkPointId);

    public bool TryCollectCoin(Coin coin);
    public bool TryReachCheckPoint(CheckPoint checkPoint);

    /*
        必要に応じて、ステージシーンをまたいで共有されるべきデータや機能をここに追加
        ・現在のステージのIDや名前
        ・ステージがすでにクリアされているかどうか
        ・重要アイテム（スターメダル的な）の回収済みフラグ
        ・連続で失敗した回数（救済措置用）
        など
    */
}
