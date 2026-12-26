using UnityEngine;

public static class VectorExtension
{
    public static Vector2 XY(this Vector3 vector)
    {
        return new Vector2(vector.x, vector.y);
    }

    public static Vector2 XZ(this Vector3 vector)
    {
        return new Vector2(vector.x, vector.z);
    }

    public static Vector2 YX(this Vector3 vector)
    {
        return new Vector2(vector.y, vector.x);
    }

    public static Vector2 YZ(this Vector3 vector)
    {
        return new Vector2(vector.y, vector.z);
    }

    public static Vector2 ZX(this Vector3 vector)
    {
        return new Vector2(vector.z, vector.x);
    }

    public static Vector2 ZY(this Vector3 vector)
    {
        return new Vector2(vector.z, vector.y);
    }

    public static ulong ToIntegerKey(this Vector2 vector, float scaler = 100f)
    {
        Vector2Int intVector = new((int)(vector.x * scaler), (int)(vector.y * scaler));
        ulong x = (uint)intVector.x;
        ulong y = (uint)intVector.y;
        return (x << 32) | y;
    }
}
