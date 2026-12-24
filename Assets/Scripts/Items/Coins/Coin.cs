using UnityEngine;

public class Coin : MonoBehaviour
{
    [SerializeField, Min(1)]
    private int _amount = 1;

    [SerializeField]
    private string _acquisitionEffectKey;

    public int Amount => _amount;
    public string AcquisitionEffectKey => _acquisitionEffectKey;

    private void OnTriggerEnter2D(Collider2D other)
    {
        ICoinCollector collector = other.GetComponentInParent<ICoinCollector>();
        if (collector != null)
        {
            collector.CollectCoin(this);
            Destroy(gameObject);
        }
    }
}
