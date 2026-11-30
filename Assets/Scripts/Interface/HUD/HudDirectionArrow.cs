using UnityEngine;
using UnityEngine.UI;

// Seta voltada para a direita; a rotação do localizador fornece a direção real do destino.
[RequireComponent(typeof(CanvasRenderer), typeof(Outline))]
public sealed class HudDirectionArrow : MaskableGraphic
{
    protected override void Awake()
    {
        base.Awake();
        var outline = GetComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(1.2f, 1.2f);
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();var rect=rectTransform.rect;float size=Mathf.Min(rect.width,rect.height);
        Vector2 center=rect.center;Color tint=GameplayBackgroundSkin.Lime;
        mesh.AddVert(center+new Vector2(-.42f,-.09f)*size,tint,Vector2.zero);
        mesh.AddVert(center+new Vector2(.08f,-.09f)*size,tint,Vector2.zero);
        mesh.AddVert(center+new Vector2(.08f,.09f)*size,tint,Vector2.zero);
        mesh.AddVert(center+new Vector2(-.42f,.09f)*size,tint,Vector2.zero);
        mesh.AddTriangle(0,1,2);mesh.AddTriangle(0,2,3);
        mesh.AddVert(center+new Vector2(-.02f,-.32f)*size,tint,Vector2.zero);
        mesh.AddVert(center+new Vector2(.43f,0)*size,tint,Vector2.zero);
        mesh.AddVert(center+new Vector2(-.02f,.32f)*size,tint,Vector2.zero);
        mesh.AddTriangle(4,5,6);
    }
}
