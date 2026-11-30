using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// All details use imported PNGs; the logical road grid and colliders stay untouched.
[DisallowMultipleComponent]
public sealed class CityCellIllustration : MonoBehaviour
{
    Image building;
    CityBuildingShadow houseShadow;
    CityFrontagePath frontagePath;
    CityCourtyardWalk courtyardWalk;
    Image[] verge;
    RectMask2D lotClip;
    Image[] crossings;
    Image[] laneDashes;
    int allowedCrossings=-1,lastRoadMask;bool lastAvenue;
    public void SetPedestrianCrossings(int mask){allowedCrossings=mask;if(lastRoadMask!=0)ShowRoad(lastRoadMask,lastAvenue);}
    readonly static Dictionary<int,Material> roadMaterials=new Dictionary<int,Material>();
    static readonly Dictionary<Sprite, Material> entranceMaterials = new Dictionary<Sprite, Material>();
    static float wetness;
    static readonly int Wetness=Shader.PropertyToID("_Wetness");
    static readonly int Edges=Shader.PropertyToID("_Edges"),Junction=Shader.PropertyToID("_Junction");
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetCache(){foreach(var material in roadMaterials.Values)if(material!=null)Object.Destroy(material);roadMaterials.Clear();foreach(var material in entranceMaterials.Values)if(material!=null)Object.Destroy(material);entranceMaterials.Clear();wetness=0;}
    Image Layer(string name)
    {
        var obj=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));obj.layer=gameObject.layer;obj.transform.SetParent(transform,false);
        var image=obj.GetComponent<Image>();image.raycastTarget=false;return image;
    }
    public void Hide(){if(courtyardWalk!=null)courtyardWalk.gameObject.SetActive(false);if(houseShadow!=null)houseShadow.gameObject.SetActive(false);if(verge!=null)foreach(var image in verge)image.gameObject.SetActive(false);if(frontagePath!=null)frontagePath.gameObject.SetActive(false);if(lotClip!=null)lotClip.enabled=false;if(building!=null)building.gameObject.SetActive(false);if(crossings!=null)foreach(var image in crossings)if(image!=null)image.gameObject.SetActive(false);if(laneDashes!=null)foreach(var image in laneDashes)image.gameObject.SetActive(false);}
    void OnDestroy(){if(crossings!=null)foreach(var image in crossings)if(image!=null)Destroy(image.gameObject);}
    public void ShowLot(Sprite sprite,int turns,bool connectsToStreet=true,bool natural=false,bool sharedWalk=false,float walkStart=-.5f,float walkEnd=.5f,bool walkNorth=false,bool walkSouth=false)
    {
        if(courtyardWalk!=null)courtyardWalk.gameObject.SetActive(sharedWalk);
        if(sharedWalk)
        {
            if(courtyardWalk==null)
            {
                var obj=new GameObject("PassagemDaPraca",typeof(RectTransform),typeof(CanvasRenderer),typeof(CityCourtyardWalk));
                obj.layer=gameObject.layer;obj.transform.SetParent(transform,false);courtyardWalk=obj.GetComponent<CityCourtyardWalk>();
                var walkRect=courtyardWalk.rectTransform;walkRect.anchorMin=Vector2.zero;walkRect.anchorMax=Vector2.one;walkRect.offsetMin=walkRect.offsetMax=Vector2.zero;
            }
            courtyardWalk.Configure(UrbanVisualTheme.Current.cityConcrete,walkStart,walkEnd,walkNorth,walkSouth);courtyardWalk.transform.SetAsFirstSibling();
        }
        if(building==null){building=Layer("ConteudoDoLote");building.transform.SetSiblingIndex(1);}
        if(lotClip==null)lotClip=GetComponent<RectMask2D>()??gameObject.AddComponent<RectMask2D>();
        lotClip.enabled=true;lotClip.padding=Vector4.zero;lotClip.softness=Vector2Int.zero;
        var rect=(RectTransform)transform;float size=rect.rect.width;
        var cell=GetComponentInParent<GridCell>();
        var palette = UrbanVisualTheme.Current;
        bool urban=CityUrbanCatalog.IsUrban(sprite);
        bool residential=urban||sprite!=null&&palette.cityResidential!=null&&System.Array.IndexOf(palette.cityResidential,sprite)>=0;
        int gardenSeed=cell!=null?Mathf.Abs(cell.row*31+cell.column*17):0;
        float lateral=residential?((gardenSeed%5)-2)*.012f:0;
        if(cell!=null)
        {
            var legacy=cell.transform.parent.Find("CaminhosLigadosAsRuas");
            if(legacy!=null&&legacy.gameObject.activeSelf){legacy.gameObject.SetActive(false);Destroy(legacy.gameObject);}
        }
        if(connectsToStreet&&!natural&&sprite!=null)
        {
            if(frontagePath==null)
            {
                var obj=new GameObject("AcessoContinuoDaCasa",typeof(RectTransform),typeof(CanvasRenderer),typeof(CityFrontagePath));
                obj.layer=gameObject.layer;obj.transform.SetParent(transform,false);frontagePath=obj.GetComponent<CityFrontagePath>();
                var pathRect=frontagePath.rectTransform;pathRect.anchorMin=Vector2.zero;pathRect.anchorMax=Vector2.one;pathRect.offsetMin=pathRect.offsetMax=Vector2.zero;
            }
            frontagePath.transform.SetSiblingIndex(1);building.transform.SetSiblingIndex(2);
            float doorOffset=residential?(turns==1?-.27f:turns==3?.27f:0):0;
            frontagePath.gameObject.SetActive(true);frontagePath.Configure(palette.cityConcrete,turns,lateral+doorOffset);
        }
        var vergeSprites=UrbanVisualTheme.Current.cityVerge;
        if(connectsToStreet&&!natural&&sprite!=null&&vergeSprites!=null&&vergeSprites.Length>0)
        {
            if(verge==null)verge=new[]{Layer("VegetacaoDaCalcadaA"),Layer("VegetacaoDaCalcadaB"),Layer("VegetacaoCompartilhadaA"),Layer("VegetacaoCompartilhadaB")};
            Vector2 normal=Quaternion.Euler(0,0,90*turns)*Vector2.down,tangent=new Vector2(-normal.y,normal.x);
            int seed=cell!=null?Mathf.Abs(cell.row*31+cell.column*17):0;
            for(int i=0;i<verge.Length;i++)
            {
                var image=verge[i];image.gameObject.SetActive(palette.cityUrbanPlazas?!residential&&i<2&&seed%3==0:residential||i<2);image.sprite=vergeSprites[(seed+i*3+i/2)%vergeSprites.Length];image.preserveAspect=true;
                var plant=image.rectTransform;plant.anchorMin=plant.anchorMax=Vector2.one*.5f;
                float side=(i%2==0?-1:1),depth=i<2?.29f:-.11f;
                float width=residential?(.21f+(seed+i*7)%4*.025f):.16f;
                plant.anchoredPosition=(normal*(depth+(seed%3)*.012f)+tangent*(side*(i<2?.27f:.39f)))*size;
                plant.sizeDelta=new Vector2(width,width*.75f)*size;
                plant.localRotation=Quaternion.Euler(0,0,90*turns+(seed%3-1)*9);
                image.color=new Color(.96f,1,.96f,1);
                image.transform.SetSiblingIndex(i<2?transform.childCount-1:1);
            }
        }
        building.gameObject.SetActive(sprite!=null);building.sprite=sprite;building.preserveAspect=true;
        building.color=urban?CityUrbanCatalog.Tint(cell):Color.white;
        var r=building.rectTransform;r.anchorMin=r.anchorMax=Vector2.one*.5f;
        float sidewalkInnerEdge = .5f - PedestrianNetwork.SidewalkWidth * .5f;
        float footprint = connectsToStreet ? .89f : .96f;
        r.sizeDelta = Vector2.one * size * footprint;
        r.anchoredPosition = Vector2.zero;
        if(residential)
        {
            // Architecture and vegetation share the same continuous lawn; no baked garden islands.
            float houseScale=.92f+(gardenSeed%4)*.006f;
            r.sizeDelta=Vector2.one*size*houseScale;
            Vector2 outward=Quaternion.Euler(0,0,turns*90)*Vector2.down;
            Vector2 side=new Vector2(-outward.y,outward.x);
            r.anchoredPosition=(outward*(-.035f+(gardenSeed%3)*.016f)+side*lateral)*size;
        }
        else if(sprite!=null&&connectsToStreet)
        {
            float ratio=sprite.rect.width/Mathf.Max(1,sprite.rect.height);
            Vector2 drawn=new Vector2(Mathf.Min(1,ratio),Mathf.Min(1,1/ratio))*size*footprint;
            float halfFront=(turns%2==0?drawn.y:drawn.x)*.5f;
            Vector2 outward=Quaternion.Euler(0,0,turns*90)*Vector2.down;
            // Keep the entrance drawn on the sprite aligned with the sidewalk,
            // including models with two paths or an off-center entrance.
            const float entranceOverlap = .075f;
            r.anchoredPosition = outward * (size * (sidewalkInnerEdge + entranceOverlap) - halfFront);
        }
        if(residential&&!urban&&houseShadow==null)
        {
            var shadowObject=new GameObject("SombraDeContatoDaCasa",typeof(RectTransform),typeof(CanvasRenderer),typeof(CityBuildingShadow));
            shadowObject.layer=gameObject.layer;shadowObject.transform.SetParent(transform,false);
            houseShadow=shadowObject.GetComponent<CityBuildingShadow>();houseShadow.raycastTarget=false;
        }
        if(houseShadow!=null)
        {
            houseShadow.gameObject.SetActive(residential&&!urban);
            houseShadow.rectTransform.anchorMin=houseShadow.rectTransform.anchorMax=Vector2.one*.5f;
            houseShadow.rectTransform.sizeDelta=r.sizeDelta;houseShadow.rectTransform.anchoredPosition=r.anchoredPosition;
            houseShadow.transform.SetSiblingIndex(building.transform.GetSiblingIndex());
            building.transform.SetSiblingIndex(houseShadow.transform.GetSiblingIndex()+1);
        }
        building.material = null;
        if (connectsToStreet && !natural && !residential && sprite != null && !sprite.name.StartsWith("ServicoUrbano_") && palette.lotGrassMaterial != null && palette.cityConcrete != null)
        {
            if (!entranceMaterials.TryGetValue(sprite, out var material) || material == null)
            {
                material = new Material(palette.lotGrassMaterial) { name = "EntradaIntegrada_" + sprite.name, hideFlags = HideFlags.DontSave };
                var uv = UnityEngine.Sprites.DataUtility.GetOuterUV(sprite);
                var pavingSprite = palette.cityConcrete;
                var pavement = UnityEngine.Sprites.DataUtility.GetOuterUV(pavingSprite);
                material.SetVector("_EntranceUV", new Vector4(uv.x, uv.y, uv.z-uv.x, uv.w-uv.y));
                material.SetTexture("_PavementTex", pavingSprite.texture);
                material.SetVector("_PavementUV", new Vector4(pavement.x, pavement.y, pavement.z-pavement.x, pavement.w-pavement.y));
                material.SetFloat("_EntranceTurn", turns);
                material.SetFloat("_BlendEntrance", 1);
                entranceMaterials[sprite] = material;
            }
            building.material = material;
        }
        if(cell!=null&&cell.HasResidentialAddress&&connectsToStreet&&!natural&&sprite!=null)
        {
            if(urban&&CityUrbanCatalog.IsShop(CityUrbanCatalog.Index(sprite)))
            {
                var entrance=cell.GetComponent<CityShopEntrance>()??cell.gameObject.AddComponent<CityShopEntrance>();
                entrance.ConfigureUrban(building,turns);
            }
            var theme=UrbanVisualTheme.Current;
            foreach(int model in new[]{4,5,6,7,10})if(theme.CityLot(model,turns)==sprite)
            {
                var entrance=cell.GetComponent<CityShopEntrance>()??cell.gameObject.AddComponent<CityShopEntrance>();
                entrance.Configure(building,turns,model);break;
            }
        }
        var motion=building.GetComponent<CityNatureMotion>();
        if(natural)
        {
            if(motion==null)motion=building.gameObject.AddComponent<CityNatureMotion>();
            var nature=UrbanVisualTheme.Current.cityNature;
            int kind=System.Array.IndexOf(nature,sprite);
            motion.Configure(kind,size);
        }
        else if(motion!=null)motion.Clear();
        var buildingLife=building.GetComponent<CityBuildingLife>();
        if(urban){if(buildingLife==null)buildingLife=building.gameObject.AddComponent<CityBuildingLife>();buildingLife.Configure(CityUrbanCatalog.Index(sprite),gardenSeed);}
        else if(buildingLife!=null)buildingLife.Clear();
    }
    public static Material RoadMaterial(int mask)
    {
        var template=UrbanVisualTheme.Current.cityRoadMaterial;if(template==null)return null;
        if(!roadMaterials.TryGetValue(mask,out var material)||material==null)
        {
            material=new Material(template){name="RuaIlustrada_"+mask,hideFlags=HideFlags.DontSave};
            int count=0;for(int i=0;i<4;i++)if((mask&(1<<i))!=0)count++;
            material.SetFloat("_LotPaving",mask==32?1:0);material.SetFloat(Wetness,wetness);material.SetFloat(Junction,count>=3?1:0);material.SetVector(Edges,new Vector4((mask&1)!=0?1:0,(mask&2)!=0?1:0,(mask&4)!=0?1:0,(mask&8)!=0?1:0));roadMaterials[mask]=material;
        }
        return material;
    }
    public static void EnsureBackdrop(RectTransform parent,float size,int columns,int rows,GridManager grid=null)
    {
        var theme=UrbanVisualTheme.Current;if(theme==null||!theme.useCityOverhaul||theme.cityGrass==null)return;
        var found=parent.Find("TerrenoAoRedorDaCidade");Image image;
        if(found==null){var obj=new GameObject("TerrenoAoRedorDaCidade",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));obj.layer=parent.gameObject.layer;obj.transform.SetParent(parent,false);image=obj.GetComponent<Image>();}else image=found.GetComponent<Image>();
        image.sprite=theme.cityUrbanPlazas?theme.cityConcrete:theme.cityGrass;image.color=theme.cityUrbanPlazas?Color.white:theme.cityGrassTint;image.type=theme.cityUrbanPlazas?Image.Type.Simple:Image.Type.Tiled;image.pixelsPerUnitMultiplier=theme.cityGrass.rect.width/size;image.raycastTarget=false;
        if(theme.cityUrbanPlazas)CityPavementUv.Apply(image,grid);
        var rect=image.rectTransform;rect.anchorMin=rect.anchorMax=Vector2.one*.5f;rect.anchoredPosition=Vector2.zero;rect.sizeDelta=new Vector2(columns+16,rows+16)*size;rect.SetAsFirstSibling();
    }
    public static void SetWeather(bool rain)
    {
        float next=Mathf.MoveTowards(wetness,rain?1:0,Time.deltaTime*.6f);if(Mathf.Abs(next-wetness)<.0001f)return;wetness=next;
        foreach(var material in roadMaterials.Values)if(material!=null)material.SetFloat(Wetness,wetness);
    }

    // Reuse one imported paint sprite. The half-cell cadence matches across tile boundaries.
    void ShowLanePaint(int mask,int count,bool avenue)
    {
        var theme=UrbanVisualTheme.Current;
        if(laneDashes==null){laneDashes=new Image[4];for(int i=0;i<4;i++){laneDashes[i]=Layer("TracoCentral_"+i);laneDashes[i].transform.SetAsFirstSibling();}}
        foreach(var dash in laneDashes){dash.gameObject.SetActive(false);dash.color=Color.white;}
        if(theme.cityLaneDash==null||count>=3||count==0)return;
        float size=((RectTransform)transform).rect.width;
        bool vertical=mask==5,horizontal=mask==10;
        if(avenue&&horizontal)
        {
            var cell=GetComponentInParent<GridCell>();
            float left=NextToJunction(cell,0,-1)?.08f:0,right=NextToJunction(cell,0,1)?.08f:0;
            for(int i=0;i<2;i++){Paint(i,new Vector2((left-right)*.5f,i==0?-.04f:.04f),90,1-left-right,size);laneDashes[i].color=new Color32(241,202,92,255);}
            return;
        }
        if(vertical||horizontal)
        {
            for(int i=0;i<2;i++)Paint(i,(vertical?Vector2.up:Vector2.right)*(i==0?-.25f:.25f),vertical?0:90,.22f,size);
            return;
        }
        if(count==2)
        {
            // A quarter circle joins the two connected road arms, tangent to both straights.
            // The base arc connects south-west (mask 12); rotate around the cell center.
            int turn=mask==12?0:mask==9?1:mask==3?2:3;
            var rotation=Quaternion.Euler(0,0,-90*turn);
            Vector2 center=Vector2.one*.5f;
            for(int i=0;i<3;i++)
            {
                float angle=(195+i*30)*Mathf.Deg2Rad;
                Vector2 point=new Vector2(.5f+.5f*Mathf.Cos(angle),.5f+.5f*Mathf.Sin(angle));
                point=center+(Vector2)(rotation*(point-center));
                Paint(i,point,(195+i*30)-90*turn,.17f,size);
            }
            return;
        }
        for(int i=0;i<4;i++)if((mask&(1<<i))!=0)Paint(0,Quaternion.Euler(0,0,-90*i)*Vector2.up*.25f,-90*i,.22f,size);
    }
    static bool NextToJunction(GridCell cell,int dr,int dc)
    {
        if(cell==null||cell.Owner==null)return false;var grid=cell.Owner;int r=cell.row+dr,c=cell.column+dc;
        var next=grid.GetCell(r,c);if(next==null)return false;int neighbours=0;
        for(int i=0;i<4;i++){var dir=PedestrianNetwork.Direction(i);var neighbour=grid.GetCell(r+(int)dir.y,c+(int)dir.x);if(neighbour!=null&&(TrafficRoadNetwork.IsNpcRoad(neighbour.baseCellType)||neighbour.IsBlocked()))neighbours++;}
        return neighbours>=3;
    }
    void Paint(int index,Vector2 position,float angle,float length,float size)
    {
        var image=laneDashes[index];image.gameObject.SetActive(true);image.sprite=UrbanVisualTheme.Current.cityLaneDash;image.material=UrbanVisualTheme.Current.cityCrosswalkMaterial;
        var rect=image.rectTransform;rect.anchorMin=rect.anchorMax=Vector2.one*.5f;rect.anchoredPosition=position*size;rect.localRotation=Quaternion.Euler(0,0,angle);rect.sizeDelta=new Vector2(size*.022f,size*length);
    }

    public void ShowRoad(int mask,bool avenue=false)
    {
        lastRoadMask=mask;lastAvenue=avenue;
        int count=0;for(int i=0;i<4;i++)if((mask&(1<<i))!=0)count++;
        ShowLanePaint(mask,count,avenue);
        if(count<3)return;
        var owner=GetComponentInParent<GridCell>()?.Owner;
        if(crossings==null)
        {
            crossings=new Image[4];
            var paint=owner!=null?(owner.GetComponent<CityCrosswalkLayer>()??owner.gameObject.AddComponent<CityCrosswalkLayer>()):null;
            for(int i=0;i<4;i++){crossings[i]=Layer("FaixaDePedestres_"+i);if(paint!=null)paint.Attach(crossings[i]);}
        }
        float size=((RectTransform)transform).rect.width;
        Vector2 center=owner!=null?(Vector2)owner.gridParent.InverseTransformPoint(transform.position):Vector2.zero;
        for(int i=0;i<4;i++)
        {
            var image=crossings[i];image.gameObject.SetActive((mask&(1<<i))!=0&&(allowedCrossings<0||(allowedCrossings&(1<<i))!=0));image.sprite=UrbanVisualTheme.Current.cityCrosswalk;image.material=UrbanVisualTheme.Current.cityCrosswalkMaterial;
            var rect=image.rectTransform;rect.anchorMin=rect.anchorMax=Vector2.one*.5f;rect.anchoredPosition=center+(Vector2)(Quaternion.Euler(0,0,-i*90)*Vector2.up*size*.50f);rect.localRotation=Quaternion.Euler(0,0,-i*90);rect.sizeDelta=new Vector2(size*.81f,size*.105f);
        }
        owner?.KeepDeliveryVisible();
    }
}





