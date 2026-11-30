using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Walkers and street furniture share a layer sorted by screen-space ground contact.
[DefaultExecutionOrder(300),DisallowMultipleComponent]
public sealed class CityPeopleLayer : MonoBehaviour
{
    sealed class Entry {public Image Image;public int Id,Depth;}
    readonly List<Entry> people=new List<Entry>(48),visible=new List<Entry>(48);
    RectTransform roadMarkLayer;
    RectTransform root;GridManager grid;GridCell identity;int nextId;
    public void Register(Image image)
    {
        EnsureRoot();
        image.rectTransform.SetParent(root,false);people.Add(new Entry{Image=image,Id=nextId++});
    }
    public void RegisterRoadMark(Graphic graphic)
    {
        EnsureRoot();
        if(roadMarkLayer==null)
        {
            var obj=new GameObject("MarcasPintadasNoPavimento",typeof(RectTransform));obj.layer=root.gameObject.layer;
            roadMarkLayer=obj.GetComponent<RectTransform>();roadMarkLayer.SetParent(root,false);
            roadMarkLayer.anchorMin=roadMarkLayer.anchorMax=roadMarkLayer.pivot=Vector2.one*.5f;
        }
        graphic.rectTransform.SetParent(roadMarkLayer,false);roadMarkLayer.SetAsFirstSibling();
    }
    void EnsureRoot()
    {
        if(grid==null)grid=GetComponent<GridManager>();
        if(root==null||identity!=grid.GetCell(0,0))
        {
            if(root!=null){root.gameObject.SetActive(false);Destroy(root.gameObject);}people.Clear();roadMarkLayer=null;identity=grid.GetCell(0,0);
            var obj=new GameObject("PessoasOrdenadasPorProfundidade",typeof(RectTransform));obj.layer=grid.gridParent.gameObject.layer;
            root=obj.GetComponent<RectTransform>();root.SetParent(grid.gridParent,false);root.anchorMin=root.anchorMax=root.pivot=Vector2.one*.5f;
        }
    }
    public void Remove(Image image){for(int i=people.Count-1;i>=0;i--)if(people[i].Image==image)people.RemoveAt(i);if(image!=null)Destroy(image.gameObject);}
    public void RemoveRoadMark(Graphic graphic){if(graphic!=null)Destroy(graphic.gameObject);}
    public void KeepAbovePaint(){if(root!=null)root.SetAsLastSibling();}
    void LateUpdate()
    {
        visible.Clear();var canvas=root!=null?root.GetComponentInParent<Canvas>():null;
        Camera camera=canvas!=null&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
        for(int i=people.Count-1;i>=0;i--)
        {
            var entry=people[i];if(entry.Image==null){people.RemoveAt(i);continue;}if(!entry.Image.gameObject.activeInHierarchy)continue;
            entry.Depth=Mathf.RoundToInt(RectTransformUtility.WorldToScreenPoint(camera,entry.Image.transform.position).y*4);visible.Add(entry);
        }
        // Small population, stable insertion sort and no frame allocations.
        for(int i=1;i<visible.Count;i++)
        {
            var item=visible[i];int j=i-1;
            while(j>=0&&(visible[j].Depth<item.Depth||visible[j].Depth==item.Depth&&visible[j].Id>item.Id)){visible[j+1]=visible[j];j--;}
            visible[j+1]=item;
        }
        int sibling=root!=null?root.childCount-1:-1;
        for(int i=visible.Count-1;i>=0;i--,sibling--)
        {
            var item=visible[i].Image.transform;
            if(item.GetSiblingIndex()!=sibling)item.SetSiblingIndex(sibling);
        }
        if(roadMarkLayer!=null)roadMarkLayer.SetAsFirstSibling();
    }
}
