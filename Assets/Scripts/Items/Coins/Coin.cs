using UnityEngine;

public class Coin : MonoBehaviour
{
    [SerializeField, Min(1)]
    private int _amount = 1;

    [SerializeField]
    private string _acquisitionEffectKey;

    private bool _collected = false;

    public int Amount => _amount;
    public string AcquisitionEffectKey => _acquisitionEffectKey;
    public ulong Id => transform.position.XY().ToIntegerKey();

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_collected)
            return;

        ICoinCollector collector = other.GetComponentInParent<ICoinCollector>();
        if (collector != null)
        {
            _collected = true;
            collector.AcquireCoin(this);
            Destroy(gameObject);
        }
    }
}
