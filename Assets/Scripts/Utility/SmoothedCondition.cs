using UnityEngine;

public class SmoothedCondition
{
    private float _smoothedValue;
    private float _smoothingTime;
    private float _threshold;

    public SmoothedCondition(
        float smoothingTime = 0.1f,
        float threshold = 0.9f,
        bool initialValue = false
    )
    {
        _smoothingTime = smoothingTime;
        _threshold = threshold;
        _smoothedValue = initialValue ? 1f : 0f;
    }

    public void Update(bool condition, float deltaTime)
    {
        float targetValue = condition ? 1f : 0f;
        float alpha = deltaTime / (_smoothingTime + 1e-6f);
        _smoothedValue = Mathf.Lerp(_smoothedValue, targetValue, alpha);
    }

    public bool IsSatisfied => _smoothedValue >= _threshold;
}
