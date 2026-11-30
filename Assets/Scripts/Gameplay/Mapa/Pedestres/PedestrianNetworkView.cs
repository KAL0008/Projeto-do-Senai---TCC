using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class PedestrianNetworkView : MonoBehaviour
{
    public bool showNetwork,showSafetyMargins,showRoutes,showObstacles=true;
    GridManager grid;PedestrianNetwork network;RectTransform root;
    readonly System.Collections.Generic.List<Rect> pavementBands = new System.Collections.Generic.List<Rect>();
    readonly System.Collections.Generic.Dictionary<Vector2Int,System.Collections.Generic.List<Vector2>> pavementCorners = new System.Collections.Generic.Dictionary<Vector2Int,System.Collections.Generic.List<Vector2>>();
    Texture2D pavementMask; Material pavementMaterial;
    void OnDestroy(){if(pavementMask!=null)Destroy(pavementMask);if(pavementMaterial!=null)Destroy(pavementMaterial);}
    public void KeepAboveRoads(){if(root!=null)root.SetAsLastSibling();}
    public void HideForMapReset(){if(root!=null)root.gameObject.SetActive(false);}
    public void Configure(GridManager owner,PedestrianNetwork graph,TrafficRoadNetwork traffic)
    {
        grid=owner;network=graph;
        if(root!=null){root.gameObject.SetActive(false);Destroy(root.gameObject);}
        var obj=new GameObject("CalcadasAcessiveis",typeof(RectTransform));obj.layer=grid.gridParent.gameObject.layer;root=obj.GetComponent<RectTransform>();root.SetParent(grid.gridParent,false);root.anchorMin=root.anchorMax=root.pivot=Vector2.one*.5f;
        pavementBands.Clear();pavementCorners.Clear();
        var concrete = UrbanVisualTheme.Current.cityConcrete;
        if (concrete != null)
        {
            foreach (var band in graph.Bands) AddPavement(band.a, band.b, concrete);
            for (int row = 0; row < grid.rows; row++)
            for (int column = 0; column < grid.columns; column++)
            {
                var tile = grid.GetCell(row, column);
                var entrance = tile.ServiceOwner?.ServiceEntrance;
                if (entrance == null || Mathf.Abs(entrance.row - row) + Mathf.Abs(entrance.column - column) != 1)
                    continue;

                // Pedestrians avoid the driveway, but the curb remains paved.
                for (int side = 0; side < 4; side++)
                {
                    Vector2 normal = PedestrianNetwork.Direction(side);
                    var road = grid.GetCell(row + (int)normal.y, column + (int)normal.x);
                    if (road == null || (!TrafficRoadNetwork.IsNpcRoad(road.baseCellType) && !road.IsBlocked()))
                        continue;
                    Vector2 middle = ((RectTransform)tile.transform).anchoredPosition +
                        normal * graph.CellSize * PedestrianNetwork.SidewalkCenter;
                    Vector2 half = new Vector2(-normal.y, normal.x) * graph.CellSize * .5f;
                    AddPavement(middle - half, middle + half, concrete);
                }
            }
        }
        // O piso do abrigo pertence à mesma união geométrica da calçada.
        grid.GetComponent<CityActivities>()?.CollectWaitingPavements(pavementBands);
        RenderContinuousPavement();
        // Uma rua bloqueada pode deixar de ser uma interseção da rede. Limpa
        // também esses casos antes de habilitar apenas as travessias válidas.
        for(int r=0;r<grid.rows;r++)for(int c=0;c<grid.columns;c++)
        {
            var cell=grid.GetCell(r,c);if(cell==null||!TrafficRoadNetwork.IsNpcRoad(cell.baseCellType)&&!cell.IsBlocked())continue;
            foreach(var illustration in cell.GetComponentsInChildren<CityCellIllustration>(true))illustration.SetPedestrianCrossings(0);
        }
        if(traffic!=null)foreach(var junction in traffic.Nodes)
        {
            if(!junction.IsIntersection)continue;int mask=0;
            foreach(var edge in graph.Edges)if(edge.Intersection==junction.Id&&!edge.Blocked){var delta=(graph.Nodes[edge.A].Position+graph.Nodes[edge.B].Position)*.5f-junction.Position;int side=Mathf.Abs(delta.y)>Mathf.Abs(delta.x)?delta.y>0?0:2:delta.x>0?1:3;mask|=1<<side;}
            var cell=grid.GetCell(junction.Row,junction.Column);foreach(var illustration in cell.GetComponentsInChildren<CityCellIllustration>(true))illustration.SetPedestrianCrossings(mask);
        }
        grid.KeepDeliveryVisible();
    }
    void AddPavement(Vector2 a, Vector2 b, Sprite concrete)
    {
        void Register(Vector2 point, Vector2 direction)
        {
            var key=new Vector2Int(Mathf.RoundToInt(point.x/network.CellSize*1000),Mathf.RoundToInt(point.y/network.CellSize*1000));
            if(!pavementCorners.TryGetValue(key,out var directions)){directions=new System.Collections.Generic.List<Vector2>();pavementCorners[key]=directions;}
            direction.Normalize();if(!directions.Contains(direction))directions.Add(direction);
        }
        Register(a,b-a);Register(b,a-b);
        float half = network.CellSize * PedestrianNetwork.SidewalkWidth * .5f;
        pavementBands.Add(Rect.MinMaxRect(Mathf.Min(a.x,b.x)-half, Mathf.Min(a.y,b.y)-half,
            Mathf.Max(a.x,b.x)+half, Mathf.Max(a.y,b.y)+half));
    }
    void RenderContinuousPavement()
    {
        if(pavementBands.Count==0)return;
        if(pavementMask!=null)Destroy(pavementMask);
        if(pavementMaterial!=null)Destroy(pavementMaterial);
        float cell=network.CellSize;
        int samples=Mathf.Clamp(2048/Mathf.Max(grid.columns+2,grid.rows+2),16,64);
        int width=(grid.columns+2)*samples,height=(grid.rows+2)*samples;
        var bounds=new Rect(-cell*(grid.columns+2)*.5f,-cell*(grid.rows+2)*.5f,cell*(grid.columns+2),cell*(grid.rows+2));
        var horizontal=new float[width*height];var vertical=new float[width*height];
        bool IsRoad(int row,int column)
        {
            var tile=grid.GetCell(row,column);
            return tile!=null&&(TrafficRoadNetwork.IsNpcRoad(tile.baseCellType)||tile.IsBlocked());
        }
        bool IsPavedLot(int row,int column)
        {
            var tile=grid.GetCell(row,column);
            return tile!=null&&(tile.HasUrbanPavement||tile.ServiceOwner!=null||tile.IsDistributionCenter()||tile.IsWorkshop()||tile.IsFuelStation());
        }
        var urbanBorder=new bool[grid.rows,grid.columns];
        for(int row=0;row<grid.rows;row++)
        for(int column=0;column<grid.columns;column++)
        {
            bool paved=IsPavedLot(row,column);
            if(IsRoad(row,column))
                for(int dy=-1;dy<=1&&!paved;dy++)
                    for(int dx=-1;dx<=1&&!paved;dx++)
                        paved=IsPavedLot(row+dy,column+dx);
            urbanBorder[row,column]=paved;
        }
        foreach(var band in pavementBands)
        {
            int x0=Mathf.Clamp(Mathf.RoundToInt((band.xMin-bounds.xMin)/cell*samples),0,width);
            int x1=Mathf.Clamp(Mathf.RoundToInt((band.xMax-bounds.xMin)/cell*samples),0,width);
            int y0=Mathf.Clamp(Mathf.RoundToInt((band.yMin-bounds.yMin)/cell*samples),0,height);
            int y1=Mathf.Clamp(Mathf.RoundToInt((band.yMax-bounds.yMin)/cell*samples),0,height);
            for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++)horizontal[y*width+x]=1;
        }
        foreach(var corner in pavementCorners)
        {
            var directions=corner.Value;
            if(directions.Count!=2||Mathf.Abs(Vector2.Dot(directions[0],directions[1]))>.01f)continue;
            Vector2 point=(Vector2)corner.Key*(cell/1000f),a=directions[0],b=directions[1];
            float half=cell*PedestrianNetwork.SidewalkWidth*.5f,fillet=cell*.14f,extent=half+fillet;
            int x0=Mathf.Clamp(Mathf.FloorToInt((point.x-extent-bounds.xMin)/cell*samples),0,width-1);
            int x1=Mathf.Clamp(Mathf.CeilToInt((point.x+extent-bounds.xMin)/cell*samples),0,width-1);
            int y0=Mathf.Clamp(Mathf.FloorToInt((point.y-extent-bounds.yMin)/cell*samples),0,height-1);
            int y1=Mathf.Clamp(Mathf.CeilToInt((point.y+extent-bounds.yMin)/cell*samples),0,height-1);
            for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)
            {
                Vector2 offset=bounds.min+new Vector2(x+.5f,y+.5f)*(cell/samples)-point;
                float u=Vector2.Dot(offset,a),v=Vector2.Dot(offset,b);
                if(u<0&&v<0&&u>=-half&&v>=-half)
                    horizontal[y*width+x]=u*u+v*v<=half*half?1:0;
                if(u>=half&&v>=half&&u<=extent&&v<=extent)
                {
                    float dx=u-extent,dy=v-extent;
                    if(dx*dx+dy*dy>=fillet*fillet)horizontal[y*width+x]=1;
                }
            }
        }
        // The fillets already define the curves. Filter only the edge pixels so
        // the ends of narrow pavement strips keep their coverage.
        int radius=Mathf.Clamp(Mathf.RoundToInt(samples*.025f),1,2);float divisor=radius*2+1;
        for(int y=0;y<height;y++)
        {
            float sum=0;int row=y*width;
            for(int x=-radius;x<=radius;x++)sum+=horizontal[row+Mathf.Clamp(x,0,width-1)];
            for(int x=0;x<width;x++){vertical[row+x]=sum/divisor;sum+=horizontal[row+Mathf.Min(width-1,x+radius+1)]-horizontal[row+Mathf.Max(0,x-radius)];}
        }
        var alpha=new Color32[width*height];
        for(int x=0;x<width;x++)
        {
            float sum=0;for(int y=-radius;y<=radius;y++)sum+=vertical[Mathf.Clamp(y,0,height-1)*width+x];
            for(int y=0;y<height;y++)
            {
                float filtered=Mathf.Clamp01(sum/divisor);
                float feather=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.32f,.58f,filtered));
                float value=Mathf.Max(horizontal[y*width+x],feather);
                float wx=(x+.5f)/samples-(grid.columns+2)*.5f;
                float wy=(y+.5f)/samples-(grid.rows+2)*.5f;
                int column=Mathf.FloorToInt(wx+grid.columns*.5f),row=Mathf.FloorToInt(wy+grid.rows*.5f);
                // Rounded concrete has priority where its outline overlaps the
                // square road tile. Only the feather may fade into the asphalt.
                bool asphalt=false;
                if(horizontal[y*width+x]==0f&&IsRoad(row,column))
                {
                    float lx=wx-(column-(grid.columns-1)*.5f),ly=wy-(row-(grid.rows-1)*.5f);
                    bool ix=Mathf.Abs(lx)<PedestrianNetwork.AsphaltEdge,iy=Mathf.Abs(ly)<PedestrianNetwork.AsphaltEdge;
                    asphalt=ix&&iy || ix&&IsRoad(row+(ly>0?1:-1),column) || iy&&IsRoad(row,column+(lx>0?1:-1));
                }
                bool paved=row>=0&&row<grid.rows&&column>=0&&column<grid.columns&&urbanBorder[row,column];
                alpha[y*width+x]=new Color32(asphalt?(byte)255:(byte)0,(byte)Mathf.RoundToInt(filtered*255),paved?(byte)255:(byte)0,(byte)Mathf.RoundToInt(value*255));
                sum+=vertical[Mathf.Min(height-1,y+radius+1)*width+x]-vertical[Mathf.Max(0,y-radius)*width+x];
            }
        }
        pavementMask=new Texture2D(width,height,TextureFormat.RGBA32,false,true){name="ContornoContinuoDaCalcada",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
        pavementMask.SetPixels32(alpha);pavementMask.Apply(false,true);
        pavementMaterial=new Material(UrbanVisualTheme.Current.cityRoadMaterial){name="CalcadaComBordasSuaves",hideFlags=HideFlags.DontSave};
        pavementMaterial.SetTexture("_GardenGrassTex",UrbanVisualTheme.Current.cityGrass.texture);
        pavementMaterial.SetFloat("_SidewalkMask",1);
        pavementMaterial.SetVector("_MaskRepeat",new Vector4(bounds.width/(cell*.4f),bounds.height/(cell*.4f),0,0));
        var obj=new GameObject("PisoContinuoDaCalcada",typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage));
        obj.layer=root.gameObject.layer;obj.transform.SetParent(root,false);
        var image=obj.GetComponent<RawImage>();image.texture=pavementMask;image.material=pavementMaterial;image.raycastTarget=false;
        image.rectTransform.anchorMin=image.rectTransform.anchorMax=Vector2.one*.5f;
        image.rectTransform.anchoredPosition=bounds.center;image.rectTransform.sizeDelta=bounds.size;
    }
#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        if(!showNetwork||network==null||grid==null||grid.gridParent==null)return;
        Vector3 World(Vector2 p)=>grid.gridParent.TransformPoint(p);
        foreach(var edge in network.Edges){Gizmos.color=edge.Blocked?Color.red:edge.Intersection>=0?Color.cyan:Color.green;Gizmos.DrawLine(World(network.Nodes[edge.A].Position),World(network.Nodes[edge.B].Position));}
        foreach(var node in network.Nodes){Gizmos.color=node.Component<0?Color.red:Color.yellow;Gizmos.DrawWireSphere(World(node.Position),network.CellSize*(showSafetyMargins?PedestrianNetwork.FootRadius+PedestrianNetwork.SafetyMargin:.012f)*Mathf.Abs(grid.gridParent.lossyScale.x));}
        if(showObstacles)foreach(var obstacle in network.Obstacles){Gizmos.color=Color.red;Gizmos.DrawLine(World(obstacle.min),World(new Vector2(obstacle.xMax,obstacle.yMin)));Gizmos.DrawLine(World(new Vector2(obstacle.xMax,obstacle.yMin)),World(obstacle.max));Gizmos.DrawLine(World(obstacle.max),World(new Vector2(obstacle.xMin,obstacle.yMax)));Gizmos.DrawLine(World(new Vector2(obstacle.xMin,obstacle.yMax)),World(obstacle.min));}
        if(showRoutes){var life=GetComponent<CityAmbientLife>();if(life!=null)life.DrawRoutes(World);}
        grid.Traffic?.Simulation?.DrawPedestrianGizmos(grid.gridParent);
    }
#endif
}








