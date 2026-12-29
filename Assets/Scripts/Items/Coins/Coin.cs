using UnityEngine;

[RequireComponent(typeof(StageSceneContextReadonlyAccess))]
public class Coin : MonoBehaviour
{
    [SerializeField, Min(1)]
    private int _amount = 1;

    [SerializeField]
    private string _acquisitionEffectKey;

    private ulong _id;
    private bool _collected = false;
    private StageSceneContextReadonlyAccess _stageSceneContextAccess;

    public int Amount => _amount;
    public string AcquisitionEffectKey => _acquisitionEffectKey;
    public ulong Id => _id;

    private void Awake()
    {
        _id = transform.position.XY().ToIntegerKey();
        _stageSceneContextAccess = GetComponent<StageSceneContextReadonlyAccess>();
    }

    private void Start()
    {
        // ステージ開始時にすでに回収済みのコインであれば破棄
        if (_stageSceneContextAccess.IsCoinCollected(Id))
        {
            _collected = true;
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_collected)
            return;

        ICoinCollector collector = other.GetComponentInParent<ICoinCollector>();
        if (collector != null)
        {
            if (!collector.TryCollectCoin(this))
                return;
            Destroy(gameObject);
            _collected = true;
        }
    }
}
