using UnityEngine;
using UnityEngine.UI;

// A cortina usa os pixels da própria fachada; a abertura não modifica o atlas compartilhado.
public sealed class CenterGarageDoor : MonoBehaviour
{
    Image facade,curtain;RectTransform aperture;Sprite crop;int orientation;Vector2 floorPoint;
    public Vector3 FloorWorldPosition=>aperture.TransformPoint(aperture.rect.min+Vector2.Scale(floorPoint,aperture.rect.size));
    public bool Ready=>aperture!=null&&facade!=null&&facade.sprite!=null;
    public void Configure(Image source,int turns)
    {
        if(facade==source&&orientation==turns&&crop!=null)return;
        facade=source;orientation=turns;if(facade==null||facade.sprite==null)return;
        Vector2[] corners=turns==0?new[]{new Vector2(.437f,.465f),new Vector2(.568f,.465f),new Vector2(.568f,.371f),new Vector2(.437f,.371f)}:
            turns==1?new[]{new Vector2(.563f,.655f),new Vector2(.603f,.626f),new Vector2(.603f,.482f),new Vector2(.563f,.509f)}:
            turns==2?new[]{new Vector2(.437f,.657f),new Vector2(.568f,.657f),new Vector2(.568f,.647f),new Vector2(.437f,.647f)}:
            new[]{new Vector2(.386f,.614f),new Vector2(.428f,.645f),new Vector2(.428f,.529f),new Vector2(.386f,.498f)};
        Vector2 min=corners[0],max=corners[0];foreach(var point in corners){min=Vector2.Min(min,point);max=Vector2.Max(max,point);}
        Rect door=Rect.MinMaxRect(min.x,min.y,max.x,max.y);
        floorPoint=Vector2.Scale((corners[2]+corners[3])*.5f-min,new Vector2(1/door.width,1/door.height));
        var sourceRect=facade.sprite.rect;
        if(crop!=null)Destroy(crop);
        crop=Sprite.Create(facade.sprite.texture,new Rect(sourceRect.x+door.x*sourceRect.width,sourceRect.y+door.y*sourceRect.height,door.width*sourceRect.width,door.height*sourceRect.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        crop.name="CortinaCentralDoCentro";crop.hideFlags=HideFlags.DontSave;
        if(aperture==null)
        {
            var root=new GameObject("AberturaDaPortaCentral",typeof(RectTransform),typeof(CenterDoorAperture),typeof(Mask));root.layer=gameObject.layer;
            root.transform.SetParent(transform,false);aperture=(RectTransform)root.transform;
            root.GetComponent<CenterDoorAperture>().raycastTarget=false;
            var floor=new GameObject("LuzNoInterior",typeof(RectTransform),typeof(Image));floor.layer=gameObject.layer;floor.transform.SetParent(aperture,false);
            var floorImage=floor.GetComponent<Image>();floorImage.color=new Color32(93,89,76,255);floorImage.raycastTarget=false;
            var fr=floorImage.rectTransform;fr.anchorMin=new Vector2(.12f,0);fr.anchorMax=new Vector2(.88f,.23f);fr.offsetMin=fr.offsetMax=Vector2.zero;
            var shutter=new GameObject("Cortina",typeof(RectTransform),typeof(Image));shutter.layer=gameObject.layer;shutter.transform.SetParent(aperture,false);
            curtain=shutter.GetComponent<Image>();curtain.raycastTarget=false;
        }
        aperture.anchorMin=aperture.anchorMax=Vector2.one*.5f;
        var shape=new Vector2[4];for(int i=0;i<4;i++)shape[i]=Vector2.Scale(corners[i]-min,new Vector2(1/door.width,1/door.height));
        aperture.GetComponent<CenterDoorAperture>().SetCorners(shape);
        var drawn=facade.rectTransform.rect;float ratio=sourceRect.width/sourceRect.height;
        Vector2 size=drawn.size;if(size.x/size.y>ratio)size.x=size.y*ratio;else size.y=size.x/ratio;
        aperture.anchoredPosition=drawn.center+Vector2.Scale(door.center-Vector2.one*.5f,size);aperture.sizeDelta=Vector2.Scale(door.size,size);
        curtain.sprite=crop;var cr=curtain.rectTransform;cr.anchorMin=cr.anchorMax=cr.pivot=Vector2.one*.5f;cr.sizeDelta=aperture.sizeDelta;
        SetOpen(0);
    }
    public void SetOpen(float progress)
    {
        if(curtain==null)return;
        // At rest the original pixels remain visible, avoiding any seam around the crop.
        aperture.gameObject.SetActive(progress>.001f);
        curtain.rectTransform.anchoredPosition=Vector2.up*aperture.rect.height*Mathf.Clamp01(progress);
    }
    void OnDestroy(){if(crop!=null)Destroy(crop);}
}

[RequireComponent(typeof(CanvasRenderer))]
public sealed class CenterDoorAperture : MaskableGraphic
{
    Vector2[] corners;
    public void SetCorners(Vector2[] value){corners=value;SetVerticesDirty();}
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();if(corners==null)return;var rect=rectTransform.rect;
        for(int i=0;i<4;i++)mesh.AddVert(rect.min+Vector2.Scale(corners[i],rect.size),new Color32(19,20,30,255),Vector2.zero);
        mesh.AddTriangle(0,1,2);mesh.AddTriangle(0,2,3);
    }
}
