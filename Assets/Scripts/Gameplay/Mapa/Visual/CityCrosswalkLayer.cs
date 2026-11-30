using UnityEngine;
using UnityEngine.UI;

// A pintura não fica presa à ordem de desenho de cada célula da rua.
[RequireComponent(typeof(GridManager)),DisallowMultipleComponent]
public sealed class CityCrosswalkLayer : MonoBehaviour
{
    GridManager grid;GridCell identity;RectTransform root;
    void OnEnable(){grid=GetComponent<GridManager>();grid.RoadLayoutChanged+=MapChanged;}
    void OnDisable(){if(grid!=null)grid.RoadLayoutChanged-=MapChanged;}
    void MapChanged(){if(root!=null&&identity!=grid.GetCell(0,0))root.gameObject.SetActive(false);}
    public void Attach(Image image)
    {
        if(grid==null)grid=GetComponent<GridManager>();
        if(root!=null&&identity!=grid.GetCell(0,0)){root.gameObject.SetActive(false);Destroy(root.gameObject);root=null;}
        if(root==null)
        {
            var obj=new GameObject("FaixasDePedestres",typeof(RectTransform));obj.layer=grid.gridParent.gameObject.layer;
            root=obj.GetComponent<RectTransform>();root.SetParent(grid.gridParent,false);root.anchorMin=root.anchorMax=root.pivot=Vector2.one*.5f;identity=grid.GetCell(0,0);
        }
        image.rectTransform.SetParent(root,false);
    }
    public void KeepAboveRoads(){if(root!=null)root.SetAsLastSibling();}
    void OnDestroy(){if(root!=null)Destroy(root.gameObject);}
}
