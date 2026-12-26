using UnityEngine;
using TMPro;

[RequireComponent(typeof(TMP_Text))]
[RequireComponent(typeof(StageSceneContextReadonlyAccess))]
public class CoinsCountDisplay : MonoEventReactingBehaviour
{
    private TMP_Text _text;
    private StageSceneContextReadonlyAccess _contextAccess;

    private void Awake()
    {
        _text = GetComponent<TMP_Text>();
        _contextAccess = GetComponent<StageSceneContextReadonlyAccess>();
    }

    private void Start()
    {
        _SetCoinsCount(_contextAccess.NumCoins);
    }

    protected override void OnAcquireItem()
    {
        base.OnAcquireItem();
        _SetCoinsCount(_contextAccess.NumCoins);
    }
    
    private void _SetCoinsCount(int count)
    {
        _text.SetText("{0}", count);
    }
}
