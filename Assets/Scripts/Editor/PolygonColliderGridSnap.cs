using UnityEngine;
using UnityEditor;

public static class PolygonColliderGridSnap
{
    [MenuItem(
        "CONTEXT/PolygonCollider2D/Snap Points to World Grid")]
    private static void SnapPoints(MenuCommand command)
    {
        var collider = (PolygonCollider2D)command.context;
        var transform = collider.transform;

        // Unity Editorのグリッド間隔を取得
        Vector3 gridSize = EditorSnapSettings.gridSize;

        Undo.RecordObject(collider, "Snap Collider Points");

        for (int p = 0; p < collider.pathCount; p++)
        {
            Vector2[] points = collider.GetPath(p);

            for (int i = 0; i < points.Length; i++)
            {
                // ローカル座標 → ワールド座標
                Vector3 world = transform.TransformPoint(
                    points[i] + collider.offset);

                // ワールド座標でスナップ
                world.x = Snap(world.x, gridSize.x);
                world.y = Snap(world.y, gridSize.y);

                // ワールド座標 → ローカル座標
                points[i] =
                    (Vector2)transform.InverseTransformPoint(world)
                    - collider.offset;
            }

            collider.SetPath(p, points);
        }

        PrefabUtility.RecordPrefabInstancePropertyModifications(
            collider);

        EditorUtility.SetDirty(collider);
        SceneView.RepaintAll();
    }

    private static float Snap(float value, float interval)
    {
        if (interval <= 0f)
            return value;

        return Mathf.Round(value / interval) * interval;
    }
}