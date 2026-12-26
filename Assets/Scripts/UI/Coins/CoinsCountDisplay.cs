using System;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
[RequireComponent(typeof(StageSceneContextReadonlyAccess))]
public class CoinsCountDisplay : MonoEventReactingBehaviour
{
    [SerializeField]
    private float _mspace = 0.6f;

    private bool _isInitialized = false;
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
        _isInitialized = true;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (_isInitialized)
            _SetCoinsCount(_contextAccess.NumCoins);
    }

    protected override void OnAcquireItem()
    {
        base.OnAcquireItem();
        _SetCoinsCount(_contextAccess.NumCoins);
    }

    private void _SetCoinsCount(int count)
    {
        _text.SetText(
            FormattableString.Invariant($"<mspace={_mspace:F3}em>{count}</mspace>")
        );
    }
}
