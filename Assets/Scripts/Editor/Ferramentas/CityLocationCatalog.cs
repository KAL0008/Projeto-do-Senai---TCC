using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Classificação de edição derivada do mapa real, sem duplicar configurações de gameplay.
public static class CityLocationCatalog
{
    public enum Category { Services, Delivery, Address, Simulation, Scenery, Navigation }
    public static readonly string[] Names={"Interação · serviços","Interação · entrega ativa","Endereço possível de entrega","Uso pelos pedestres","Somente cenário","Circulação e trânsito"};
    public static HashSet<GridCell> DeliveryLots(GridManager grid)
    {
        var result=new HashSet<GridCell>();if(grid==null)return result;
        for(int r=0;r<grid.rows;r++)for(int c=0;c<grid.columns;c++)
        {
            var cell=grid.GetCell(r,c);
            if(cell!=null&&cell.cellType==GridCell.CellType.Destination&&cell.DeliveryAddressLot!=null)result.Add(cell.DeliveryAddressLot);
        }
        return result;
    }
    public static Category Classify(GridCell cell,HashSet<GridCell> deliveries,out string title,out string detail)
    {
        var service=cell.ServiceOwner!=null?cell.ServiceOwner:cell;
        if(service.IsDistributionCenter()||service.IsWorkshop()||service.IsFuelStation())
        {
            title=service.IsDistributionCenter()?"Centro de distribuição":service.IsWorkshop()?"Oficina":"Posto de abastecimento";
            detail=cell!=service?"Parte do terreno do serviço; edite o objeto principal.":service.IsDistributionCenter()?"Receber cargas e administrar veículos e pedidos.":service.IsWorkshop()?"Manutenção do veículo do jogador.":"Abastecimento e energia do veículo do jogador.";
            return Category.Services;
        }
        if(cell.cellType==GridCell.CellType.Destination||(deliveries!=null&&deliveries.Contains(cell)))
        {title=cell.cellType==GridCell.CellType.Destination?"Ponto de parada da entrega":"Imóvel da entrega ativa";detail="Participa de um pedido atual. Preserve o acesso e a ligação com a rua.";return Category.Delivery;}
        if(cell.HasResidentialAddress)
        {title=cell.HasCommercialArtwork?"Comércio · endereço disponível":"Residência · endereço disponível";detail="Pode receber pedidos; a interação fica ativa quando há uma entrega aqui.";if(cell.GetComponent<CityShopEntrance>()!=null)detail+=" Também possui entrada usada pelos pedestres.";return Category.Address;}
        if(cell.GetComponent<CityShopEntrance>()!=null)
        {title="Comércio usado pelos pedestres";detail="Entrada da simulação dos NPCs; não é um serviço acionado pelo jogador.";return Category.Simulation;}
        if(cell.baseCellType!=GridCell.CellType.Empty&&cell.baseCellType!=GridCell.CellType.ServiceGround)
        {title=cell.IsBlocked()?"Rua com bloqueio":"Rua / acesso";detail="Circulação, desenho de rota e trânsito. Não é decoração removível.";return Category.Navigation;}
        title=cell.IsCourtyardBuilding?"Edificação do pátio · cenário":cell.IsCourtyardAccess?"Passagem para a área comum":cell.HasUrbanPavement?"Praça / pátio / decoração urbana":"Jardim / decoração do lote";
        detail="Composição visual do cenário, sem serviço ou endereço de entrega identificado.";return Category.Scenery;
    }
    public static Sprite Artwork(GridCell cell)
    {
        var service=cell.ServiceOwner!=null?cell.ServiceOwner:cell;
        if(service.IsDistributionCenter()||service.IsWorkshop()||service.IsFuelStation())return UrbanVisualTheme.Current.Service(service.baseCellType,service.EntranceTurns);
        foreach(var image in cell.GetComponentsInChildren<Image>(true))if(image.name=="ConteudoDoLote"&&image.sprite!=null)return image.sprite;
        return null;
    }
}

public sealed class CityLocationCatalogWindow : EditorWindow
{
    GridManager grid;Vector2 scroll;int filter;string search="";bool refresh=true;
    readonly List<GridCell> cells=new List<GridCell>();
    readonly int[] counts=new int[6];HashSet<GridCell> deliveries;
    [MenuItem("UrbanLink/Mapa/Classificação dos locais")]
    static void Open(){GetWindow<CityLocationCatalogWindow>("Locais do mapa");}
    void OnEnable(){EditorApplication.playModeStateChanged+=OnPlayMode;EditorApplication.hierarchyChanged+=Invalidate;}
    void OnDisable(){EditorApplication.playModeStateChanged-=OnPlayMode;EditorApplication.hierarchyChanged-=Invalidate;}
    void OnPlayMode(PlayModeStateChange state){Invalidate();}
    void Invalidate(){refresh=true;Repaint();}
    void Rebuild()
    {
        cells.Clear();System.Array.Clear(counts,0,counts.Length);deliveries=CityLocationCatalog.DeliveryLots(grid);
        if(grid!=null)for(int r=0;r<grid.rows;r++)for(int c=0;c<grid.columns;c++)
        {var cell=grid.GetCell(r,c);if(cell==null)continue;cells.Add(cell);counts[(int)CityLocationCatalog.Classify(cell,deliveries,out _,out _)]++;}
        refresh=false;
    }
    void OnGUI()
    {
        EditorGUILayout.LabelField("Identificação dos locais",EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Abra a cena Game e entre em Play para listar o mapa gerado. A classificação acompanha a fase e os pedidos atuais. Estas informações aparecem apenas no editor.",MessageType.Info);
        var chosen=(GridManager)EditorGUILayout.ObjectField("Mapa",grid,typeof(GridManager),true);
        if(chosen!=grid){grid=chosen;refresh=true;}
        if(grid==null){grid=Object.FindAnyObjectByType<GridManager>();refresh=true;}
        if(GUILayout.Button("Atualizar classificação"))refresh=true;
        if(refresh)Rebuild();
        var options=new string[7];options[0]="Todos ("+cells.Count+")";
        for(int i=0;i<6;i++)options[i+1]=CityLocationCatalog.Names[i]+" ("+counts[i]+")";
        filter=EditorGUILayout.Popup("Mostrar",filter,options);search=EditorGUILayout.TextField("Buscar",search);
        scroll=EditorGUILayout.BeginScrollView(scroll);
        foreach(var cell in cells)
        {
            if(cell==null)continue;var category=CityLocationCatalog.Classify(cell,deliveries,out var title,out var detail);
            if(filter>0&&(int)category!=filter-1)continue;
            string heading=$"{title} · linha {cell.row}, coluna {cell.column}";
            if(!string.IsNullOrEmpty(search)&&(heading+detail+CityLocationCatalog.Names[(int)category]).IndexOf(search,System.StringComparison.OrdinalIgnoreCase)<0)continue;
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField(heading,EditorStyles.boldLabel);EditorGUILayout.LabelField(CityLocationCatalog.Names[(int)category],EditorStyles.miniLabel);
            EditorGUILayout.LabelField(detail,EditorStyles.wordWrappedLabel);
            using(new EditorGUI.DisabledScope(true))EditorGUILayout.ObjectField("Sprite utilizado",CityLocationCatalog.Artwork(cell),typeof(Sprite),false);
            if(GUILayout.Button("Selecionar local na Hierarchy")){Selection.activeGameObject=cell.gameObject;EditorGUIUtility.PingObject(cell.gameObject);}
            var sprite=CityLocationCatalog.Artwork(cell);
            if(sprite!=null&&GUILayout.Button("Localizar imagem no Project"))
            {Selection.activeObject=AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GetAssetPath(sprite));EditorGUIUtility.PingObject(Selection.activeObject);}
            EditorGUILayout.EndVertical();
        }
        EditorGUILayout.EndScrollView();
    }
}

[CustomEditor(typeof(GridCell))]
public sealed class GridCellClassificationEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var cell=(GridCell)target;
        var category=CityLocationCatalog.Classify(cell,CityLocationCatalog.DeliveryLots(cell.Owner),out var title,out var detail);
        EditorGUILayout.LabelField("Classificação do local",EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(CityLocationCatalog.Names[(int)category]+"\n"+title+"\n"+detail,MessageType.Info);
        using(new EditorGUI.DisabledScope(true))EditorGUILayout.ObjectField("Sprite utilizado",CityLocationCatalog.Artwork(cell),typeof(Sprite),false);
        EditorGUILayout.Space();DrawDefaultInspector();
    }
}
