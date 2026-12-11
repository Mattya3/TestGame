using UnityEngine;

public class UniformLinearMove : MonoEventReactingBehaviour
{
    [SerializeField]
    private float _moveSpeed;

    [SerializeField]
    private Vector3 _direction = Vector3.right;

    private void FixedUpdate()
    {
        transform.Translate(_direction * _moveSpeed * Time.fixedDeltaTime);
    }

    protected override void OnFailure()
    {
        enabled = false;
    }

    protected override void OnSuccess()
    {
        enabled = false;
    }
}
