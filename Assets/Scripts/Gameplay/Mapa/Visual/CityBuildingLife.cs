using UnityEngine;
using UnityEngine.UI;

// Equipamentos do telhado se movem; a estrutura e os acessos permanecem imóveis.
public sealed class CityBuildingLife : MonoBehaviour
{
    CityRoofEquipment equipment;int model,seed;bool configured;
    public void Configure(int value,int variation)
    {
        model=value;seed=variation;configured=true;
        if(equipment==null)
        {
            var go=new GameObject("VentilacaoDoEdificio",typeof(RectTransform),typeof(CanvasRenderer),typeof(CityRoofEquipment));
            go.layer=gameObject.layer;go.transform.SetParent(transform,false);equipment=go.GetComponent<CityRoofEquipment>();equipment.raycastTarget=false;
            var r=equipment.rectTransform;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;
        }
    }
    public void Tick(float clock,bool visible)
    {
        if(equipment==null)return;
        bool show=configured&&visible&&!GamePreferences.ReducedEffects;
        if(equipment.gameObject.activeSelf!=show)equipment.gameObject.SetActive(show);
        if(show)equipment.Animate(clock,seed,model);
    }
    public void Clear(){configured=false;Tick(0,false);}
    void OnDisable(){Tick(0,false);}
}

public sealed class CityRoofEquipment : MaskableGraphic
{
    float angle;int model;
    public void Animate(float clock,int seed,int kind)
    {angle=clock*(kind==10?1.7f:2.2f)+seed*.43f;model=kind;SetVerticesDirty();}
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();var r=rectTransform.rect;float size=Mathf.Min(r.width,r.height);
        // Pequeno exaustor no plano do telhado, com quatro pás e aro metálico fixo.
        Vector2 mount=model==9||model==15?new Vector2(.04f,.41f):model==12?new Vector2(-.20f,.30f):new Vector2(.10f,.25f);
        Vector2 center=r.center+mount*size;
        float radius=size*.021f;
        Color housing=new Color(.16f,.19f,.20f,.96f),rim=new Color(.43f,.47f,.48f,.96f),blade=new Color(.52f,.56f,.56f,1);
        Vector2 plate=new Vector2(radius*1.55f,radius*1.10f);
        Quad(center+new Vector2(-plate.x,-plate.y-radius*.16f),center+new Vector2(plate.x,-plate.y-radius*.16f),center+new Vector2(plate.x,plate.y),center+new Vector2(-plate.x,plate.y),new Color(.17f,.19f,.20f,.95f));
        Quad(center-plate,center+new Vector2(plate.x,-plate.y),center+plate,center+new Vector2(-plate.x,plate.y),new Color(.36f,.39f,.40f,1));
        Disk(center,radius*1.17f,rim);Disk(center,radius,housing);
        for(int n=0;n<4;n++)
        {
            float a=angle+n*Mathf.PI*.5f;
            Vector2 direction=new Vector2(Mathf.Cos(a),Mathf.Sin(a)*.72f),side=new Vector2(-Mathf.Sin(a),Mathf.Cos(a)*.72f);
            Quad(center+direction*radius*.13f,center+direction*radius*.86f-side*radius*.23f,
                center+direction*radius*.86f+side*radius*.23f,center+side*radius*.18f,blade);
        }
        Disk(center,radius*.16f,rim);
        if(model==2||model==6)
        {
            // Reflexo lento e suave sobre uma pequena lâmina de vidro do telhado.
            float glow=.025f+.035f*(.5f+.5f*Mathf.Sin(angle*.23f));
            Vector2 c=center+Vector2.left*size*.19f;
            Quad(c+new Vector2(-.045f,-.014f)*size,c+new Vector2(.045f,-.014f)*size,c+new Vector2(.045f,.014f)*size,c+new Vector2(-.045f,.014f)*size,new Color(.65f,.87f,1,glow));
        }
        void Disk(Vector2 c,float radiusValue,Color tint)
        {
            const int segments=16;
            for(int n=0;n<segments;n++){float a=n*Mathf.PI*2/segments,b=(n+1)*Mathf.PI*2/segments;int i=mesh.currentVertCount;
                mesh.AddVert(c,tint,Vector2.zero);mesh.AddVert(c+new Vector2(Mathf.Cos(a),Mathf.Sin(a)*.72f)*radiusValue,tint,Vector2.zero);mesh.AddVert(c+new Vector2(Mathf.Cos(b),Mathf.Sin(b)*.72f)*radiusValue,tint,Vector2.zero);mesh.AddTriangle(i,i+1,i+2);}
        }
        void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color tint)
        {int i=mesh.currentVertCount;mesh.AddVert(a,tint,Vector2.zero);mesh.AddVert(b,tint,Vector2.zero);mesh.AddVert(c,tint,Vector2.zero);mesh.AddVert(d,tint,Vector2.zero);mesh.AddTriangle(i,i+1,i+2);mesh.AddTriangle(i,i+2,i+3);}
    }
}
