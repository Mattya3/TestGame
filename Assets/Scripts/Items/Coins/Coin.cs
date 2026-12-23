using UnityEngine;

public class Coin : MonoBehaviour
{
    [SerializeField, Min(1)]
    private int _amount = 1;

    public int Amount => _amount;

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
