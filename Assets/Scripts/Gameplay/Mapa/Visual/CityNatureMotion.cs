using UnityEngine;
using UnityEngine.UI;

// Apenas transforma sprites importados. O terreno, as rotas e os colisores não mudam.
public sealed class CityNatureMotion : MonoBehaviour
{
    RectTransform rect;
    Image ripple;
    int kind=-1;
    float offset;
    public void Configure(int natureKind,float size)
    {
        rect=(RectTransform)transform;kind=natureKind;
        var cell=GetComponentInParent<GridCell>();
        offset=cell!=null?(cell.row*13+cell.column*7)*.37f:0;
        bool water=UrbanVisualTheme.Current.cityUrbanPlazas?kind==5:kind==1||kind==2||kind==6;
        if(water&&ripple==null)
        {
            var obj=new GameObject("OndulacaoDaAgua",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
            obj.layer=gameObject.layer;obj.transform.SetParent(transform,false);
            ripple=obj.GetComponent<Image>();ripple.raycastTarget=false;ripple.preserveAspect=true;
        }
        if(ripple!=null)
        {
            var rt=ripple.rectTransform;rt.anchorMin=rt.anchorMax=rt.pivot=Vector2.one*.5f;
            rt.sizeDelta=new Vector2(.25f,.20f)*size;
            rt.anchoredPosition=new Vector2(kind==1?.02f:0,kind==6?-.03f:0)*size;
            ripple.gameObject.SetActive(water);
        }
    }
    public void Tick(float clock,bool reduced)
    {
        if(rect==null||kind<0)return;
        bool urban=UrbanVisualTheme.Current.cityUrbanPlazas;
        bool sway=!urban&&(kind==0||kind==4||kind==5||kind==7);
        float wave=Mathf.Sin(clock*1.15f+offset);
        rect.localRotation=Quaternion.Euler(0,0,!reduced&&sway?wave*.65f:0);
        rect.localScale=!reduced&&sway?new Vector3(1+wave*.0035f,1+Mathf.Sin(clock*.9f+offset)*.004f,1):Vector3.one;
        if(ripple==null)return;
        var frames=UrbanVisualTheme.Current.waterRippleFrames;
        bool visible=!reduced&&(urban?kind==5:kind==1||kind==2||kind==6)&&frames!=null&&frames.Length==4;
        ripple.gameObject.SetActive(visible);
        if(visible)
        {
            ripple.sprite=frames[Mathf.FloorToInt(clock*5+offset)%4];
            ripple.color=new Color(.72f,.90f,1,.20f+.10f*Mathf.Sin(clock*2+offset));
        }
    }
    public void ResetVisual()
    {
        if(rect!=null){rect.localRotation=Quaternion.identity;rect.localScale=Vector3.one;}
        if(ripple!=null)ripple.gameObject.SetActive(false);
    }
    public void Clear(){ResetVisual();kind=-1;}
    void OnDisable(){ResetVisual();}
}
