using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class DeliveryPlanningSceneSetup
{
    public static void Install()
    {
        if(EditorApplication.isPlaying)throw new System.InvalidOperationException("Saia do modo de jogo antes de editar o tablet.");
        var dashboard=Object.FindAnyObjectByType<CenterDashboardView>(FindObjectsInactive.Include);
        if(dashboard==null||dashboard.panel==null||dashboard.tabs==null)throw new System.InvalidOperationException("Abra a cena Game com o tablet configurado.");
        var grid=dashboard.panel.gridManager;var dm=dashboard.panel.deliveryManager;
        var model=grid.GetComponent<DeliveryPlanning>()??grid.gameObject.AddComponent<DeliveryPlanning>();
        model.grid=grid;model.deliveries=dm;model.routes=grid.routeInfoManager;
        var tabs=new SerializedObject(dashboard.tabs);
        var page=(GameObject)tabs.FindProperty("pages").GetArrayElementAtIndex(2).objectReferenceValue;
        if(dashboard.planning!=null)Object.DestroyImmediate(dashboard.planning.gameObject);
        var background=Resources.Load<Sprite>("SpriteArt/surface-p-14-1.1-1A132BFF160F26FF704F9EFF");
        if(background==null)throw new System.InvalidOperationException("Sprite da superfície do tablet não encontrado.");
        var font=dashboard.phaseDescription!=null?dashboard.phaseDescription.font:dm.orderPreviewText.font;
        RectTransform Rect(Transform parent,string name,float x0,float y0,float x1,float y1)
        {
            var rt=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rt.SetParent(parent,false);rt.gameObject.layer=page.layer;
            rt.anchorMin=new Vector2(x0,y0);rt.anchorMax=new Vector2(x1,y1);rt.offsetMin=rt.offsetMax=Vector2.zero;return rt;
        }
        Image Box(Transform parent,string name,float x0,float y0,float x1,float y1,Color color)
        {
            var rt=Rect(parent,name,x0,y0,x1,y1);var img=rt.gameObject.AddComponent<Image>();img.sprite=background;img.type=Image.Type.Sliced;img.color=color;return img;
        }
        TMP_Text Text(Transform parent,string name,string value,float x0,float y0,float x1,float y1,int size,bool bold=false)
        {
            var rt=Rect(parent,name,x0,y0,x1,y1);var text=rt.gameObject.AddComponent<TextMeshProUGUI>();text.font=font;text.text=value;text.fontSize=size;text.enableAutoSizing=true;text.fontSizeMin=size-2;text.fontSizeMax=size;text.color=UrbanLinkPalette.SoftWhite;text.fontStyle=bold?FontStyles.Bold:FontStyles.Normal;text.raycastTarget=false;text.margin=new Vector4(4,3,4,3);return text;
        }
        Button Button(Transform parent,string name,string value,float x0,float y0,float x1,float y1)
        {
            var img=Box(parent,name,x0,y0,x1,y1,UrbanLinkPalette.Purple);var button=img.gameObject.AddComponent<Button>();button.targetGraphic=img;
            var label=Text(img.transform,"Texto",value,.03f,.05f,.97f,.95f,18,true);label.alignment=TextAlignmentOptions.Center;
            img.gameObject.AddComponent<ButtonSound>();UrbanButtonStyle.Apply(button);return button;
        }
        var root=Box(page.transform,"PlanejamentoDaCarga",.02f,.09f,.98f,.78f,Color.white);
        var view=root.gameObject.AddComponent<DeliveryPlanningView>();view.planning=model;
        foreach(var text in page.GetComponentsInChildren<TMP_Text>(true))
        {
            if(text.text=="Pedidos e cargas"){view.pageTitle=text;view.originalTitle=text.text;}
            if(text.text.StartsWith("Escolha uma carga compatível e confira")){view.pageSubtitle=text;view.originalSubtitle=text.text;}
        }
        view.heading=Text(root.transform,"Cabeçalho","ORGANIZE AS ENTREGAS",.015f,.905f,.985f,.99f,24,true);
        Text(root.transform,"Instruções","Arraste para ordenar. O prazo é compartilhado pela carga. Localizar mostra o endereço.",.015f,.835f,.60f,.91f,19);
        var list=Rect(root.transform,"ListaDeParadas",.015f,.17f,.60f,.835f);
        view.rows=new DeliveryPlanningRow[5];
        for(int i=0;i<view.rows.Length;i++)
        {
            float top=1-i*.2f;var image=Box(list,"Parada"+(i+1),0,top-.187f,1,top,Color.white);
            var row=image.gameObject.AddComponent<DeliveryPlanningRow>();row.owner=view;row.surface=image;
            row.select=Button(image.transform,"Selecionar","",.008f,.04f,.675f,.96f);
            row.caption=row.select.GetComponentInChildren<TMP_Text>();row.caption.alignment=TextAlignmentOptions.MidlineLeft;row.caption.fontStyle=FontStyles.Normal;row.caption.fontSizeMin=18;row.caption.fontSizeMax=23;
            row.locate=Button(image.transform,"Localizar","Localizar",.69f,.11f,.87f,.89f);
            row.up=Button(image.transform,"Subir","",.885f,.52f,.99f,.95f);
            row.down=Button(image.transform,"Descer","",.885f,.05f,.99f,.48f);
            foreach(var pair in new[]{(row.up,90f),(row.down,-90f)})
            {
                var rt=Rect(pair.Item1.transform,"Ícone",.28f,.12f,.72f,.88f);rt.localRotation=Quaternion.Euler(0,0,pair.Item2);
                var icon=rt.gameObject.AddComponent<CenterIcon>();icon.kind=CenterIcon.Kind.Arrow;icon.color=CenterIcon.IconColor;
            }
            view.rows[i]=row;
        }
        var estimates=Box(root.transform,"ResumoEstimado",.62f,.17f,.985f,.90f,Color.white);
        view.summary=Text(estimates.transform,"Estimativas","",.035f,.24f,.965f,.96f,23);
        view.notice=Text(estimates.transform,"Avisos","",.035f,.015f,.965f,.23f,19);
        view.notice.color=CenterIcon.IconColor;
        view.suggest=Button(root.transform,"SugerirOrdem","Sugerir ordem",.015f,.025f,.295f,.14f);
        view.viewMap=Button(root.transform,"VerDestino","Localizar selecionada",.315f,.025f,.60f,.14f);
        Text(root.transform,"NotaDaEtapa","Sugestão inicial de percurso. Esta organização não inicia nem confirma a rota.",.62f,.025f,.985f,.14f,17);
        root.gameObject.SetActive(false);dashboard.planning=view;
        EditorUtility.SetDirty(dashboard);EditorUtility.SetDirty(model);
        EditorSceneManager.MarkSceneDirty(page.scene);
    }
}
