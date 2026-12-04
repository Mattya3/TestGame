using UnityEngine;

public static class ComplexVector2
{
    public static Vector2 ComplexMultiply(this Vector2 left, Vector2 right)
    {
        return new Vector2(
            left.x * right.x - left.y * right.y,
            left.x * right.y + left.y * right.x
        );
    }
}
