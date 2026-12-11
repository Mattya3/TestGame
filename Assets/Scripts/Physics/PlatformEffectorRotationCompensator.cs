using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(PlatformEffector2D))]
public class PlatformEffectorRotationCompensator : MonoBehaviour
{
    private PlatformEffector2D _effector;

    private void OnEnable()
    {
        _effector = GetComponent<PlatformEffector2D>();
        _ApplyRotation();
    }

    private void Update()
    {
        if (!Application.IsPlaying(gameObject))
            _ApplyRotation();
    }

    private void FixedUpdate()
    {
        if (Application.IsPlaying(gameObject))
            _ApplyRotation();
    }

    private void _ApplyRotation()
    {
        float offset = Mathf.DeltaAngle(transform.eulerAngles.z, 0f);

        if (!Mathf.Approximately(_effector.rotationalOffset, offset))
        {
            _effector.rotationalOffset = offset;
        }
    }
}
