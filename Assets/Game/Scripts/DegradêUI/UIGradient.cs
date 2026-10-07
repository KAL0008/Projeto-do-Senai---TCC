using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
[RequireComponent(typeof(Image))]
public class UIGradient : BaseMeshEffect
{
    [Header("Cores do degrade")]
    public Color topColor =
        new Color32(41, 17, 140, 255);

    public Color bottomColor =
        new Color32(22, 13, 53, 255);

    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive() || mesh.currentVertCount == 0)
        {
            return;
        }

        UIVertex vertex = UIVertex.simpleVert;

        float minimumY = float.PositiveInfinity;
        float maximumY = float.NegativeInfinity;

        for (int i = 0; i < mesh.currentVertCount; i++)
        {
            mesh.PopulateUIVertex(ref vertex, i);

            minimumY = Mathf.Min(
                minimumY, vertex.position.y
            );

            maximumY = Mathf.Max(
                maximumY, vertex.position.y
            );
        }

        for (int i = 0; i < mesh.currentVertCount; i++)
        {
            mesh.PopulateUIVertex(ref vertex, i);

            float position = Mathf.InverseLerp(
                minimumY,
                maximumY,
                vertex.position.y
            );

            vertex.color = Color.Lerp(
                bottomColor,
                topColor,
                position
            );

            mesh.SetUIVertex(vertex, i);
        }
    }

#if UNITY_EDITOR
    protected override void OnValidate()
    {
        base.OnValidate();

        if (graphic != null)
        {
            graphic.SetVerticesDirty();
        }
    }
#endif
}