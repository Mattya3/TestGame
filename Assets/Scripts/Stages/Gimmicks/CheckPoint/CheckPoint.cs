using UnityEngine;

public class CheckPoint : MonoBehaviour
{
    [SerializeField]
    private int _priority;

    [SerializeField]
    private string _reachEffectKey;

    private ulong _id;
    private bool _isReached = false;

    public int Priority => _priority;
    public string ReachEffectKey => _reachEffectKey;
    public ulong Id => _id;

    private void Awake()
    {
        _id = transform.position.XY().ToIntegerKey();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_isReached)
            return;
        
        Player player = other.GetComponentInParent<Player>();
        if (player == null)
            return;
        
        if (!player.TryReachCheckPoint(this))
            return;

        _isReached = true;

        // TODO: エフェクト追加・スプライトの変更
    }
}
