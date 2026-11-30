using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
// Only loads authored PNG sprites. No mesh generation or runtime texture drawing.
public static class SpriteArt {
 static readonly Dictionary<string,Sprite> cache=new Dictionary<string,Sprite>();
 public static readonly HashSet<string> Missing=new HashSet<string>();
 public static Sprite Get(string key){if(!cache.TryGetValue(key,out var sprite)){sprite=Resources.Load<Sprite>("SpriteArt/"+key);cache[key]=sprite;if(sprite==null&&Missing.Add(key))Debug.LogError("Sprite asset missing: "+key);}return sprite;}
 public static string SurfaceKey(bool casing,float radius,float border,Color bottom,Color top,Color stroke)
 {
    string key="surface-"+(casing?"c":"p")+"-"+radius.ToString("0.##",CultureInfo.InvariantCulture)+"-"+border.ToString("0.##",CultureInfo.InvariantCulture)+"-"+ColorUtility.ToHtmlStringRGBA(bottom)+ColorUtility.ToHtmlStringRGBA(top)+ColorUtility.ToHtmlStringRGBA(stroke);
    return key=="surface-c-14-1.1-1A132BFF2B1E43FFCDF03CFF"
        ? "surface-c-14-1.1-1A132BFF2B1E43FF704F9EFF" : key;
 }
}
// Reuses native Image objects for animated sprite placement, lines and overlays.
public sealed class SpriteParts {
 readonly RectTransform parent;readonly List<Image> images=new List<Image>();int used;
 public SpriteParts(RectTransform owner){parent=owner;foreach(Transform child in owner)if(child.name.StartsWith("SpriteVisual")){var image=child.GetComponent<Image>();if(image!=null)images.Add(image);}}
 public void Begin(){used=0;}
 public void End(){for(int i=used;i<images.Count;i++)images[i].gameObject.SetActive(false);}
 public Image Put(Sprite sprite,Rect rect,Color tint,float angle=0){Image image;if(used==images.Count){var go=new GameObject("SpriteVisual"+used,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);image=go.GetComponent<Image>();image.raycastTarget=false;images.Add(image);}else image=images[used];used++;image.gameObject.SetActive(sprite!=null&&tint.a>0);image.sprite=sprite;image.color=tint;image.type=Image.Type.Simple;var rt=image.rectTransform;rt.anchorMin=rt.anchorMax=rt.pivot=Vector2.one*.5f;rt.sizeDelta=rect.size;rt.anchoredPosition=rect.center-parent.rect.center;rt.localRotation=Quaternion.Euler(0,0,angle);rt.localScale=Vector3.one;return image;}
 public Image Line(Vector2 a,Vector2 b,float width,Color tint){var delta=b-a;return Put(SpriteArt.Get("line"),new Rect((a+b)*.5f-new Vector2(delta.magnitude,width)*.5f,new Vector2(delta.magnitude,width)),tint,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);}
 public void Frame(Rect rect,float width,Color tint){var a=rect.min;var b=new Vector2(rect.xMin,rect.yMax);var c=rect.max;var d=new Vector2(rect.xMax,rect.yMin);Line(a,b,width,tint);Line(b,c,width,tint);Line(c,d,width,tint);Line(d,a,width,tint);}
}
