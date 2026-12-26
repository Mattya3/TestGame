using UnityEngine;

public class StageSceneContextMutableAccess : AccessComponent<IStageSceneContext>
{
    public void AddCoins(int amount)
    {
        Reference?.AddCoins(amount);
    }
}
