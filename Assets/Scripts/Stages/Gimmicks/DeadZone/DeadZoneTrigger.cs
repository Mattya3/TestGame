using UnityEngine;
using static Constants;

[RequireComponent(typeof(Collider2D))]
public class DeadZoneTrigger : MonoBehaviour
{
    [SerializeField]
    private DeathReason _deathReason;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        var player = collision.GetComponentInParent<Player>();
        if (player != null)
        {
            player.Die(_deathReason);
        }
    }
}
