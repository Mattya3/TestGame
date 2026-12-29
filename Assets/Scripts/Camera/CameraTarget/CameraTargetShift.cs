using System;
using UnityEngine;

[Serializable]
public class CameraTargetShift
{
    [SerializeField]
    private Vector2 _velocityCoeff;

    [SerializeField, Min(0)]
    private float _deltaSmoothTime;

    [SerializeField]
    private Vector2 _maxShiftAmount;

    [SerializeField]
    private Vector2 _initialShift;

    private Vector3 _smoothedDelta = Vector3.zero;
    private Vector3 _deltaVelocity = Vector3.zero;
    private Vector3 _shift = Vector3.zero;
    private Vector3 _prevTargetPos = Vector3.zero;

    private const float VELOCITY_SCALE_FACTOR = 0.9f;
    private const float EPSILON = 1e-3f;

    public void Awake()
    {
        if (_velocityCoeff.x < 0 || _velocityCoeff.y < 0)
        {
            Debug.LogError("velocityCoeffの値は負の値であってはなりません");
            _velocityCoeff = Vector2.Max(_velocityCoeff, Vector2.zero);
        }
        if (_maxShiftAmount.x < 0 || _maxShiftAmount.y < 0)
        {
            Debug.LogError("maxShiftAmountの値は負の値であってはなりません");
            _maxShiftAmount = Vector2.Max(_maxShiftAmount, Vector2.zero);
        }
    }

    public void Start(Vector3 targetPos)
    {
        _prevTargetPos = targetPos;
        _shift = new Vector3(_initialShift.x, _initialShift.y, 0);
    }

    public void FixedUpdate(Vector3 targetPos, Vector2 damp)
    {
        var dampedMaxShiftAmount = _DampMaxShiftAmount(damp);

        var delta = targetPos - _prevTargetPos;
        _smoothedDelta = Vector3.SmoothDamp(
            _smoothedDelta,
            delta,
            ref _deltaVelocity,
            _deltaSmoothTime,
            Mathf.Infinity,
            Time.fixedDeltaTime
        );

        var velocityScale = _CalculateVelocityScale(dampedMaxShiftAmount);
        var scaledDelta = Vector3.Scale(
            new Vector3(_velocityCoeff.x * velocityScale.x, _velocityCoeff.y * velocityScale.y, 0),
            _smoothedDelta
        );

        _shift += scaledDelta;
        _shift = _ClipShift(_shift, dampedMaxShiftAmount);

        _prevTargetPos = targetPos;
    }

    public Vector3 Get()
    {
        return _shift;
    }

    private Vector2 _DampMaxShiftAmount(Vector2 damp)
    {
        return Vector2.Scale(_maxShiftAmount, damp);
    }

    private Vector3 _ClipShift(Vector3 shift, Vector2 dampedMaxShiftAmount)
    {
        return new Vector3(
            Mathf.Clamp(shift.x, -dampedMaxShiftAmount.x, dampedMaxShiftAmount.x),
            Mathf.Clamp(shift.y, -dampedMaxShiftAmount.y, dampedMaxShiftAmount.y),
            shift.z
        );
    }

    // シフト量がクリッピング境界に近づくほど、速度を減衰させるスケールを計算
    // これにより、シフトが最大値に達する前に速度が減少し、滑らかな動きになる
    // 進行方向から一瞬だけ切り返したときに、シフトが急激に反転するのを防止する効果もある
    private Vector2 _CalculateVelocityScale(Vector2 dampedShiftAmount)
    {
        var normalizedShift = new Vector2(
            Mathf.Abs(_shift.x) / Mathf.Max(dampedShiftAmount.x, EPSILON),
            Mathf.Abs(_shift.y) / Mathf.Max(dampedShiftAmount.y, EPSILON)
        );
        return Vector2.one - Vector2.Min(Vector2.one, normalizedShift) * VELOCITY_SCALE_FACTOR;
    }
}
