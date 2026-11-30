using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class RoadsideEventVisual : MonoBehaviour
{
    RoadsideEvent roadside;GridManager grid;UrbanEventDirector director;
    TMP_Text label;HudParcelGraphic parcel;
    readonly System.Collections.Generic.List<RectTransform> unloading=new System.Collections.Generic.List<RectTransform>();
    public void Configure(RoadsideEvent value,GridManager map,UrbanEventDirector events)
    {
        roadside=value;grid=map;director=events;var root=(RectTransform)transform;
        root.anchoredPosition=value.Position;root.sizeDelta=Vector2.one*map.cellSize;
        root.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(value.Heading.y,value.Heading.x)*Mathf.Rad2Deg-90);
        var theme=UrbanVisualTheme.Current;float cell=map.cellSize;
        if(value.Kind==UrbanEventKind.UnloadingTruck)
        {
            Car(8,new Vector2(.225f,0),1,0);
            for(int i=0;i<2;i++)
            {
                var box=new GameObject("Descarga",typeof(RectTransform),typeof(HudParcelGraphic));box.layer=gameObject.layer;box.transform.SetParent(transform,false);
                box.GetComponent<HudParcelGraphic>().raycastTarget=false;var rect=(RectTransform)box.transform;rect.sizeDelta=Vector2.one*cell*.11f;unloading.Add(rect);
            }
        }
        else if(value.Kind==UrbanEventKind.CarAccident){Car(0,new Vector2(.225f,-.14f),.72f,-12);Car(1,new Vector2(.225f,.14f),.72f,12);}
        else if(value.Kind==UrbanEventKind.EmergencyWorks&&theme!=null)Picture("Obra",theme.roadworks,Vector2.zero,new Vector2(.7f,.65f));
        else if(value.Kind==UrbanEventKind.OptionalPickup)
        {
            var go=new GameObject("Pacote",typeof(RectTransform),typeof(HudParcelGraphic));go.layer=gameObject.layer;go.transform.SetParent(transform,false);
            var rect=(RectTransform)go.transform;rect.anchoredPosition=new Vector2(.5f,0)*cell;rect.sizeDelta=Vector2.one*cell*.24f;
            parcel=go.GetComponent<HudParcelGraphic>();parcel.raycastTarget=false;
        }
        var decoration=new GameObject("Sinalização",typeof(RectTransform),typeof(RoadIncidentDecoration));decoration.layer=gameObject.layer;
        decoration.transform.SetParent(transform,false);var d=decoration.GetComponent<RoadIncidentDecoration>();
        d.owner=this;d.kind=value.Kind;d.raycastTarget=false;((RectTransform)d.transform).sizeDelta=Vector2.one*cell;
        var coneArt=Resources.LoadAll<Sprite>("Icons/ConeUrbano");
        if(value.Kind!=UrbanEventKind.OptionalPickup&&coneArt.Length>0)
        {
            d.hideCones=true;float x=value.Kind==UrbanEventKind.EmergencyWorks?0:.225f;
            for(int j=0;j<2;j++)for(int k=0;k<2;k++)
            {
                var cone=Picture("Cone",coneArt[0],new Vector2(x+(k==0?-.11f:.11f),j==0?-.39f:.39f),new Vector2(.105f,.15f));
                cone.rectTransform.rotation=Quaternion.identity;
            }
        }
        var caption=new GameObject("Tempo",typeof(RectTransform),typeof(TextMeshProUGUI));caption.layer=gameObject.layer;caption.transform.SetParent(transform,false);
        label=caption.GetComponent<TextMeshProUGUI>();UrbanTypography.Apply(label,UrbanTypography.Role.Subtitle);
        label.fontSize=cell*.14f;label.color=new Color32(255,219,119,255);label.alignment=TextAlignmentOptions.Center;label.raycastTarget=false;
        label.rectTransform.anchoredPosition=new Vector2(0,.5f)*cell;label.rectTransform.sizeDelta=new Vector2(1,.22f)*cell;
    }
    void Car(int model,Vector2 point,float scale,float angle)
    {
        var theme=UrbanVisualTheme.Current;if(theme==null||theme.trafficCars==null||model>=theme.trafficCars.Length)return;
        var image=Picture("Veículo parado",theme.trafficCars[model],point,TrafficFleetCatalog.Size(model)*scale);
        image.rectTransform.localRotation=Quaternion.Euler(0,0,angle);
    }
    Image Picture(string name,Sprite sprite,Vector2 point,Vector2 size)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.layer=gameObject.layer;go.transform.SetParent(transform,false);
        var image=go.GetComponent<Image>();image.sprite=sprite;image.preserveAspect=true;image.raycastTarget=false;
        image.rectTransform.anchoredPosition=point*grid.cellSize;image.rectTransform.sizeDelta=size*grid.cellSize;return image;
    }
    public float Pulse=>GamePreferences.ReducedEffects?1:.75f+.25f*Mathf.Sin(director.Age*4);
    void LateUpdate()
    {
        if(roadside==null||roadside.Cell==null)return;
        if(parcel!=null)parcel.gameObject.SetActive(!roadside.PickupCollected);
        for(int i=0;i<unloading.Count;i++)
        {
            float t=GamePreferences.ReducedEffects?i*.5f:Mathf.Repeat(director.Age*.35f+i*.5f,1);
            unloading[i].anchoredPosition=new Vector2(Mathf.Lerp(.36f,.57f,t),-.08f+i*.16f+Mathf.Sin(t*Mathf.PI)*.035f)*grid.cellSize;
        }
        label.text=roadside.Kind==UrbanEventKind.OptionalPickup?(roadside.PickupCollected?"COLETADO":"COLETA")
            :Mathf.CeilToInt(director.RemainingSeconds)+" s";
        label.rectTransform.rotation=Quaternion.identity;
    }
}

[RequireComponent(typeof(CanvasRenderer))]
public sealed class RoadIncidentDecoration : MaskableGraphic
{
    public UrbanEventKind kind;public RoadsideEventVisual owner;public bool hideCones;
    void Update(){if(owner!=null&&!GamePreferences.ReducedEffects)SetVerticesDirty();}
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();float s=rectTransform.rect.width;
        if(kind==UrbanEventKind.OptionalPickup)return;
        var orange=new Color(1,.55f,.08f,owner!=null?owner.Pulse:1);
        float x=kind==UrbanEventKind.EmergencyWorks?0:.225f;
        for(int j=0;j<2&&!hideCones;j++)
        {
            float y=j==0?-.39f:.39f;
            Cone(mesh,new Vector2(x-.11f,y)*s,s*.07f,orange);Cone(mesh,new Vector2(x+.11f,y)*s,s*.07f,orange);
        }
        if(kind==UrbanEventKind.EmergencyWorks)
            for(int i=0;i<7;i++)Quad(mesh,new Vector2(-.35f+i*.1f,-.38f)*s,new Vector2(.085f,.06f)*s,i%2==0?orange:new Color32(35,26,43,255));
    }
    static void Quad(VertexHelper m,Vector2 p,Vector2 size,Color c)
    {int n=m.currentVertCount;m.AddVert(p,c,Vector2.zero);m.AddVert(p+Vector2.right*size.x,c,Vector2.zero);m.AddVert(p+size,c,Vector2.zero);m.AddVert(p+Vector2.up*size.y,c,Vector2.zero);m.AddTriangle(n,n+1,n+2);m.AddTriangle(n,n+2,n+3);}
    static void Cone(VertexHelper m,Vector2 p,float radius,Color c)
    {
        Quad(m,p-new Vector2(radius,radius),new Vector2(radius*2,radius*.5f),new Color32(36,28,43,255));
        int n=m.currentVertCount;m.AddVert(p+Vector2.up*radius,c,Vector2.zero);m.AddVert(p+new Vector2(-radius,-radius),c,Vector2.zero);m.AddVert(p+new Vector2(radius,-radius),c,Vector2.zero);m.AddTriangle(n,n+1,n+2);
        Quad(m,p-new Vector2(radius*.45f,radius*.25f),new Vector2(radius*.9f,radius*.3f),Color.white);
    }
}
