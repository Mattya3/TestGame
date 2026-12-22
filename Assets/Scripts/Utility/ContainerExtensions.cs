using System.Collections.Generic;

public static class ContainerExtensions
{
    public static bool KeySetEquals<TKey, TValue1, TValue2>(
        this Dictionary<TKey, TValue1> a,
        Dictionary<TKey, TValue2> b
    )
    {
        if (a.Count != b.Count)
            return false;

        foreach (var key in a.Keys)
        {
            if (!b.ContainsKey(key))
                return false;
        }

        return true;
    }

    public static void CopyFrom<TKey, TValue>(
        this Dictionary<TKey, TValue> destination,
        Dictionary<TKey, TValue> source
    )
    {
        if (ReferenceEquals(destination, source))
            return;

        destination.Clear();

        foreach (var pair in source)
        {
            destination.Add(pair.Key, pair.Value);
        }
    }
}
