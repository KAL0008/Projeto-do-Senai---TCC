using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class RouteDraftSceneSetup
{
    public static void Install()
    {
        if(EditorApplication.isPlaying)throw new System.InvalidOperationException("Saia do modo de jogo antes de editar a cena.");
        var sketch=Object.FindAnyObjectByType<RouteSketchController>(FindObjectsInactive.Include);
        if(sketch==null||sketch.toolbar==null)throw new System.InvalidOperationException("Editor de rotas ausente na cena.");
        Button Clone(Button existing,string name)
        {
            var obj=Object.Instantiate(existing.gameObject,sketch.toolbar.transform,false);obj.name=name;return obj.GetComponent<Button>();
        }
        if(sketch.undoButton==null)sketch.undoButton=Clone(sketch.clearButton,"DesfazerTrecho");
        if(sketch.generateButton==null)sketch.generateButton=Clone(sketch.clearButton,"GerarPercursoCompleto");
        void Place(RectTransform rt,float x0,float y0,float x1,float y1)
        {rt.anchorMin=new Vector2(x0,y0);rt.anchorMax=new Vector2(x1,y1);rt.offsetMin=rt.offsetMax=Vector2.zero;}
        Place((RectTransform)sketch.toolbar.transform,.10f,.02f,.80f,.24f);
        var buttons=new[]{sketch.undoButton,sketch.clearButton,sketch.generateButton,sketch.applyButton,sketch.cancelButton};
        var captions=new[]{"Desfazer","Limpar","Gerar rota","Revisar rota","Cancelar"};
        for(int i=0;i<buttons.Length;i++)
        {
            Place((RectTransform)buttons[i].transform,.015f+i*.197f,.045f,.190f+i*.197f,.33f);
            var label=buttons[i].GetComponentInChildren<TMP_Text>(true);label.text=captions[i];label.enableAutoSizing=true;label.fontSizeMin=14;label.fontSizeMax=22;
        }
        Place(sketch.instruction.rectTransform,.02f,.38f,.98f,.97f);
        sketch.instruction.enableAutoSizing=true;sketch.instruction.fontSizeMin=14;sketch.instruction.fontSizeMax=22;
        sketch.instruction.alignment=TextAlignmentOptions.MidlineLeft;sketch.instruction.margin=new Vector4(7,5,7,5);
        sketch.toolbar.SetActive(false);EditorUtility.SetDirty(sketch);
        var routes=sketch.grid.routeInfoManager;
        Button PlanningButton(string name,string caption)
        {
            var obj=Object.Instantiate(routes.applyTourButton.gameObject,routes.planningPanel.transform,false);obj.name=name;
            obj.GetComponentInChildren<TMP_Text>(true).text=caption;return obj.GetComponent<Button>();
        }
        if(routes.confirmPlanButton==null)routes.confirmPlanButton=PlanningButton("ConfirmarPlanejamento","Confirmar plano e liberar saída");
        if(routes.replanButton==null)routes.replanButton=PlanningButton("ReplanejarOperacao","Replanejar rota");
        Place((RectTransform)routes.confirmPlanButton.transform,.06f,.005f,.94f,.08f);
        Place((RectTransform)routes.replanButton.transform,.06f,.005f,.94f,.08f);
        Place((RectTransform)routes.applyTourButton.transform,.06f,.18f,.94f,.25f);
        routes.applyTourButton.GetComponentInChildren<TMP_Text>(true).text="Gerar percurso para revisar";
        Place((RectTransform)routes.nextPriorityButton.transform,.06f,.27f,.48f,.33f);
        Place((RectTransform)routes.reverseTourButton.transform,.52f,.27f,.94f,.33f);
        Place((RectTransform)routes.shortestRouteButton.transform,.06f,.09f,.48f,.16f);
        Place((RectTransform)routes.trafficAwareRouteButton.transform,.52f,.09f,.94f,.16f);
        foreach(var button in routes.planningPanel.GetComponentsInChildren<Button>(true))
        {
            var label=button.GetComponentInChildren<TMP_Text>(true);
            if(label!=null&&label.text.StartsWith("Trânsito:"))Place((RectTransform)button.transform,.06f,.35f,.47f,.41f);
        }
        routes.confirmPlanButton.gameObject.SetActive(false);routes.replanButton.gameObject.SetActive(false);EditorUtility.SetDirty(routes);
        InstallReport(sketch.grid);
        EditorSceneManager.MarkSceneDirty(sketch.gameObject.scene);
    }
    static void InstallReport(GridManager grid)
    {
        var model=grid.LogisticsPlan;
        if(model.reportView!=null)
        {
            model.reportView.previousPlan.targetGraphic.color=UrbanButtonStyle.Surface;model.reportView.nextPlan.targetGraphic.color=UrbanButtonStyle.Surface;
            model.reportView.closeButton.targetGraphic.color=UrbanLinkPalette.Lime;EditorUtility.SetDirty(model.reportView);return;
        }
        var canvas=grid.routeInfoManager.planningPanel.GetComponentInParent<Canvas>().rootCanvas;
        var font=grid.RouteSketch.instruction.font;
        RectTransform Rect(Transform parent,string name,float x0,float y0,float x1,float y1)
        {
            var rt=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rt.SetParent(parent,false);rt.gameObject.layer=canvas.gameObject.layer;
            rt.anchorMin=new Vector2(x0,y0);rt.anchorMax=new Vector2(x1,y1);rt.offsetMin=rt.offsetMax=Vector2.zero;return rt;
        }
        TMP_Text Text(Transform parent,string name,string caption,float x0,float y0,float x1,float y1,int size)
        {
            var rt=Rect(parent,name,x0,y0,x1,y1);var label=rt.gameObject.AddComponent<TextMeshProUGUI>();label.font=font;label.text=caption;label.fontSize=size;label.enableAutoSizing=true;label.fontSizeMin=size-3;label.fontSizeMax=size;label.color=UrbanLinkPalette.SoftWhite;label.raycastTarget=false;label.margin=new Vector4(7,3,7,3);label.alignment=TextAlignmentOptions.MidlineLeft;return label;
        }
        Button Button(Transform parent,string name,string caption,float x0,float y0,float x1,float y1)
        {
            var go=Object.Instantiate(grid.routeInfoManager.applyTourButton.gameObject,parent,false);go.name=name;
            var rt=(RectTransform)go.transform;rt.anchorMin=new Vector2(x0,y0);rt.anchorMax=new Vector2(x1,y1);rt.offsetMin=rt.offsetMax=Vector2.zero;
            go.GetComponentInChildren<TMP_Text>(true).text=caption;return go.GetComponent<Button>();
        }
        var root=Rect(canvas.transform,"ResultadoDaOperacao",0,0,1,1);
        var dim=root.gameObject.AddComponent<Image>();dim.sprite=SpriteArt.Get("line");dim.color=new Color(0,0,0,.72f);
        var report=root.gameObject.AddComponent<OperationReportView>();
        var panel=Rect(root,"Painel",.14f,.12f,.86f,.88f);var surface=panel.gameObject.AddComponent<Image>();surface.sprite=Resources.Load<Sprite>("SpriteArt/surface-p-14-1.1-1A132BFF160F26FF704F9EFF");surface.type=Image.Type.Sliced;
        report.title=Text(panel,"Titulo","Resultado da operação",.04f,.87f,.96f,.98f,40);
        report.context=Text(panel,"Contexto","",.04f,.79f,.96f,.87f,22);
        Text(panel,"Indicador","INDICADOR",.05f,.70f,.42f,.78f,22);
        report.plannedHeading=Text(panel,"Planejado","PLANO ORIGINAL",.44f,.70f,.70f,.78f,22);
        Text(panel,"Realizado","REALIZADO",.73f,.70f,.96f,.78f,22);
        var names=new[]{"Tempo total","Distância","Custos da operação","Pontualidade","Emissões de CO₂","Desgaste acumulado"};
        report.planned=new TMP_Text[6];report.actual=new TMP_Text[6];
        for(int i=0;i<6;i++)
        {
            float top=.70f-i*.073f;Text(panel,"Indicador"+i,names[i],.05f,top-.067f,.42f,top,24);
            report.planned[i]=Text(panel,"Previsto"+i,"",.44f,top-.067f,.70f,top,25);
            report.actual[i]=Text(panel,"Real"+i,"",.73f,top-.067f,.96f,top,25);report.actual[i].color=UrbanLinkPalette.Lime;
        }
        report.analysis=Text(panel,"Analise","",.05f,.10f,.95f,.25f,20);
        report.previousPlan=Button(panel,"PlanoAnterior","Plano anterior",.05f,.02f,.32f,.09f);
        report.nextPlan=Button(panel,"ProximoPlano","Próximo plano",.35f,.02f,.62f,.09f);
        report.closeButton=Button(panel,"Continuar","Continuar",.70f,.02f,.95f,.09f);
        root.gameObject.SetActive(false);model.reportView=report;EditorUtility.SetDirty(model);
    }
}
