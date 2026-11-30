using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class RouteSketchController : MonoBehaviour
{
    public GridManager grid;
    public Button drawButton,applyButton,clearButton,cancelButton,undoButton,generateButton;
    public GameObject toolbar;
    public TMP_Text instruction;
    public bool IsDrawing{get;private set;}
    readonly List<GridCell> path=new List<GridCell>();
    readonly List<GridCell[]> history=new List<GridCell[]>();
    GridCell origin;
    Vector2 lastPoint, strokeAnchor;
    RectTransform pencilTrail;
    SpriteParts pencilParts;
    bool strokeRecorded;
    bool stroke, restartStroke, clearArmed,generateArmed;
    float clearUntil,generateUntil,refreshAt;
    RouteDraftValidation validation;
    Texture2D pencilCursor;
    bool pencilVisible;
    public IReadOnlyList<GridCell> Draft=>path;
    public bool DraftIsValid=>validation!=null&&validation.valid;
    bool Available=>grid!=null&&grid.HasMap&&grid.Navigation!=null&&grid.Navigation.CanNavigate&&!grid.IsMoving()&&!grid.IsVehicleDisabled;
    void Start()
    {
        pencilCursor = Resources.Load<Texture2D>("Icons/RoutePencil");
        drawButton.onClick.AddListener(Begin);applyButton.onClick.AddListener(Apply);
        clearButton.onClick.AddListener(Clear);cancelButton.onClick.AddListener(Cancel);
        undoButton?.onClick.AddListener(Undo);generateButton?.onClick.AddListener(Generate);
        toolbar.SetActive(false);
    }
    void OnDisable()
    {
        EndStroke();
        SetDrawingCursor(false);
    }
    void OnApplicationFocus(bool focused)
    {
        if (!focused)
        {
            EndStroke();
            SetDrawingCursor(false);
        }
    }
    void SetDrawingCursor(bool visible)
    {
        visible &= pencilCursor != null;
        if (pencilVisible == visible) return;
        pencilVisible = visible;
        Cursor.SetCursor(visible ? pencilCursor : null, visible ? new Vector2(2, 28) : Vector2.zero, CursorMode.Auto);
    }
    void OnDestroy()
    {
        if(drawButton!=null)drawButton.onClick.RemoveListener(Begin);if(applyButton!=null)applyButton.onClick.RemoveListener(Apply);
        if(clearButton!=null)clearButton.onClick.RemoveListener(Clear);if(cancelButton!=null)cancelButton.onClick.RemoveListener(Cancel);
        if(undoButton!=null)undoButton.onClick.RemoveListener(Undo);if(generateButton!=null)generateButton.onClick.RemoveListener(Generate);
    }
    void Update()
    {
        drawButton.gameObject.SetActive(Available&&!IsDrawing&&
            (grid.LogisticsPlan==null||!grid.LogisticsPlan.HasConfirmedPlan)&&
            (!TrainingSession.Active||FirstDayTraining.AllowsSketch));
        if(IsDrawing&&(!grid.HasMap||grid.IsMoving()||grid.VehicleCell!=origin)){Cancel();return;}
        SetDrawingCursor(IsDrawing && Available && Application.isFocused && !GameplayPause.BlocksInput);
        if(!IsDrawing)return;
        SetToolbarVisible(Available);
        if(clearArmed&&Time.unscaledTime>clearUntil){clearArmed=false;Caption(clearButton,"Limpar");}
        if(generateArmed&&Time.unscaledTime>generateUntil){generateArmed=false;Caption(generateButton,"Gerar rota");}
        if(Available&&Time.unscaledTime>=refreshAt)RefreshDraft();
        applyButton.interactable=Available&&DraftIsValid;
        if(undoButton!=null)undoButton.interactable=Available&&history.Count>0;
        if(clearButton!=null)clearButton.interactable=Available&&path.Count>0;
        if(generateButton!=null)generateButton.interactable=Available&&
            (grid.deliveryManager.HasActiveDelivery()||grid.LogisticsPlan!=null&&grid.LogisticsPlan.OperationActive)&&
            (!TrainingSession.Active||FirstDayTraining.AllowsRouteGeneration);
    }
    static void Caption(Button button,string text){if(button!=null)button.GetComponentInChildren<TMP_Text>().text=text;}
    void Remember(){if(history.Count>=128)history.RemoveAt(0);history.Add(path.ToArray());}
    void Disarm(){clearArmed=generateArmed=false;Caption(clearButton,"Limpar");Caption(generateButton,"Gerar rota");}
    public void Begin()
    {
        if(!Available || grid.LogisticsPlan!=null&&grid.LogisticsPlan.HasConfirmedPlan ||
            TrainingSession.Active && !FirstDayTraining.AllowsSketch)return;
        origin=grid.VehicleCell;path.Clear();history.Clear();Disarm();
        if(grid.PlannedRoute!=null&&grid.ValidateSketch(grid.PlannedRoute,out _))path.AddRange(grid.PlannedRoute);
        IsDrawing=true;SetToolbarVisible(true);grid.routeInfoManager?.SetPlannerOpen(false);
        SetDrawingCursor(Application.isFocused);
        grid.Navigation.ShowCity();grid.PreviewSketch(path);RefreshDraft();
    }
    void SetToolbarVisible(bool visible)
    {
        if (toolbar.activeSelf == visible) return;
        toolbar.SetActive(visible);
        if (!visible) return;
        GameplayBackgroundSkin.ButtonSurface(undoButton, GameplayBackgroundSkin.Cyan);
        GameplayBackgroundSkin.ButtonSurface(clearButton, GameplayBackgroundSkin.Amber);
        GameplayBackgroundSkin.ButtonSurface(generateButton, GameplayBackgroundSkin.Cyan);
        GameplayBackgroundSkin.ButtonSurface(applyButton, GameplayBackgroundSkin.Lime);
        GameplayBackgroundSkin.ButtonSurface(cancelButton, GameplayBackgroundSkin.Cyan);
    }
    void RefreshDraft()
    {
        validation=grid.ValidateOperationDraft(path);refreshAt=Time.unscaledTime+.5f;
        string estimate="";
        if(path.Count>0){var e=grid.EstimateRoute(path);estimate=$"~{e.seconds:0.0} s · {e.cells} trechos · R$ {e.cost:0.00} · {e.co2:0.#} g CO₂\n";}
        instruction.text=estimate+validation.ProgressText+"\n"+(validation.valid?"<color=#B2D925>":"<color=#FFD54F>")+validation.reason+"</color>\nSegure o botão esquerdo no veículo ou na ponta da rota e arraste. Use o botão direito para mover o mapa.";
        applyButton.interactable=Available&&validation.valid;
    }
    public void Clear()
    {
        if(!IsDrawing||!Available||path.Count==0)return;
        if(!clearArmed||Time.unscaledTime>clearUntil){clearArmed=true;clearUntil=Time.unscaledTime+5;Caption(clearButton,"Confirmar limpeza");instruction.text="Limpar todo o traçado? Clique novamente em Confirmar limpeza. Desfazer recupera o desenho.";refreshAt=clearUntil;return;}
        Remember();path.Clear();EndStroke();Disarm();grid.PreviewSketch(path);RefreshDraft();
    }
    public void Undo()
    {
        if(!IsDrawing||!Available||history.Count==0)return;
        path.Clear();path.AddRange(history[history.Count-1]);history.RemoveAt(history.Count-1);
        EndStroke();Disarm();grid.PreviewSketch(path);RefreshDraft();TrainingSession.Signal("route.undone");
    }
    public void Generate()
    {
        if(!IsDrawing||!Available||TrainingSession.Active&&!FirstDayTraining.AllowsRouteGeneration)return;
        if(path.Count>0&&(!generateArmed||Time.unscaledTime>generateUntil))
        {generateArmed=true;generateUntil=Time.unscaledTime+5;Caption(generateButton,"Substituir traçado?");instruction.text="Gerar outro percurso substitui o desenho em edição. Clique novamente para confirmar; Desfazer recupera o anterior.";refreshAt=generateUntil;return;}
        if(!grid.TryGenerateOperationDraft(out var generated,out var reason)){instruction.text=reason;refreshAt=Time.unscaledTime+3;return;}
        Remember();path.Clear();path.AddRange(generated);Disarm();EndStroke();grid.PreviewSketch(path);RefreshDraft();
    }
    public void Cancel()
    {
        if(!IsDrawing)return;IsDrawing=false;SetDrawingCursor(false);EndStroke();toolbar.SetActive(false);path.Clear();history.Clear();Disarm();grid.RestoreRoutePreview();
    }
    public void Apply()
    {
        if(!IsDrawing||!Available)return;
        if(TrainingSession.Active&&!FirstDayTraining.AllowsRouteGeneration)return;
        if(!grid.ApplySketchedRoute(path,out var reason)){instruction.text=reason;refreshAt=Time.unscaledTime+3;return;}
        IsDrawing=false;SetDrawingCursor(false);EndStroke();toolbar.SetActive(false);path.Clear();history.Clear();Disarm();TrainingSession.Signal("route.reviewed.valid");
    }
    public void AppendClick(GridCell cell, PointerEventData data)
    {
        if (!Available || !Point(data.position, data.pressEventCamera, out var point)) return;
        Append(cell, point);
    }

    public bool Append(GridCell cell, Vector2? point = null)
    {
        int count = path.Count;
        bool accepted = TryAppend(cell, point);
        if (path.Count != count) RefreshStroke();
        return accepted;
    }

    bool TryAppend(GridCell cell, Vector2? point)
    {
        if (!IsDrawing) return false;
        if(cell!=null&&cell.ServiceOwner!=null)cell=cell.ServiceOwner;
        int length = restartStroke ? 0 : path.Count;
        var last = length > 0 ? path[length - 1] : origin;
        if(cell==last)return true;
        if(length>=4096){instruction.text="Traçado muito longo. Desfaça os trechos desnecessários.";return false;}
        var previous = length > 1 ? path[length - 2] : origin;
        bool returning = length > 0 && cell == previous;
        string rejection = null;
        if (!grid.CanSketchStep(last, cell)) rejection = "Siga ruas conectadas. Lotes e bloqueios não podem ser atravessados.";
        else if (point.HasValue && !grid.IsSketchLane(last, cell, point.Value, returning))
            rejection = "Escolha a faixa da direita no sentido da viagem.";
        else if (returning && !grid.CanSketchTurnaround(previous, last))
            rejection = "Faça a volta pelo quarteirão. Para apagar o trecho anterior, use Desfazer.";
        if (rejection != null)
        {
            instruction.text = "<color=#FFD54F>" + rejection + "</color>";
            refreshAt = Time.unscaledTime + 2;
            return false;
        }
        if (!stroke || !strokeRecorded) Remember();
        if (stroke) strokeRecorded = true;
        if (restartStroke)
        {
            path.Clear();
            restartStroke = false;
        }
        path.Add(cell);
        return true;
    }

    void RefreshStroke()
    {
        Disarm();grid.PreviewSketch(path);RefreshDraft();
        if (path.Count > 0) TrainingSession.Signal("route.stroke.valid");
    }
    bool Point(Vector2 screen,Camera camera,out Vector2 point)=>RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)grid.gridParent,screen,camera,out point);
    public void BeginStroke(PointerEventData e)
    {
        EndStroke();
        if(!IsDrawing||!Available||!Point(e.pressPosition,e.pressEventCamera,out lastPoint))return;
        var cell=grid.CellAtMapPosition(lastPoint);if(cell!=null&&cell.ServiceOwner!=null)cell=cell.ServiceOwner;
        var last=path.Count>0?path[path.Count-1]:origin;
        if(cell!=last && cell!=origin){instruction.text="Comece o arrasto no veículo ou no fim do traçado.";refreshAt=Time.unscaledTime+2;return;}
        // A complete draft may end at the same Centre where it started.
        restartStroke = cell == origin && path.Count > 0;
        strokeAnchor = lastPoint;
        stroke=true;ContinueStroke(e);
    }
    public void ContinueStroke(PointerEventData e)
    {
        if(!stroke)return;
        if (!Available ||
            !RectTransformUtility.RectangleContainsScreenPoint((RectTransform)grid.Navigation.transform, e.position, e.pressEventCamera) ||
            grid.Navigation.PointCoveredByInterface(e.position) ||
            !Point(e.position,e.pressEventCamera,out var point))
        {
            EndStroke();
            return;
        }
        var start=lastPoint;int samples=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(start,point)/(grid.cellSize*.18f)));
        int count = path.Count;
        bool replacing = restartStroke;
        bool accepted = false;
        for (int i = 1; i <= samples; i++)
        {
            var sample = Vector2.Lerp(start, point, i / (float)samples);
            // The pointer may cross the lane boundary before it reaches the
            // right half of the tile. Keep listening for a valid sample.
            var previousCount = path.Count;
            bool restarting = restartStroke;
            accepted = TryAppend(grid.CellAtMapPosition(sample), sample);
            if (accepted && (path.Count != previousCount || restarting && !restartStroke))
                strokeAnchor = sample;
        }
        if (path.Count != count || replacing && !restartStroke) RefreshStroke();
        DrawPencilTrail(point, accepted);
        lastPoint=point;e.eligibleForClick=false;
    }

    void DrawPencilTrail(Vector2 point, bool accepted)
    {
        if (!accepted || (point - strokeAnchor).sqrMagnitude < .001f)
        {
            if (pencilTrail != null) pencilTrail.gameObject.SetActive(false);
            return;
        }
        if (pencilTrail == null)
        {
            pencilTrail = new GameObject("Ponta do traçado", typeof(RectTransform)).GetComponent<RectTransform>();
            pencilTrail.gameObject.layer = grid.gridParent.gameObject.layer;
            pencilTrail.SetParent(grid.gridParent, false);
            pencilTrail.sizeDelta = Vector2.zero;
            pencilParts = new SpriteParts(pencilTrail);
        }
        pencilTrail.gameObject.SetActive(true);
        pencilTrail.SetAsLastSibling();
        pencilParts.Begin();
        float width = grid.cellSize * .025f;
        pencilParts.Line(strokeAnchor, point, width * 1.7f, new Color32(29, 39, 30, 255));
        pencilParts.Line(strokeAnchor, point, width, UrbanLinkPalette.Lime);
        pencilParts.End();
    }

    public void EndStroke()
    {
        stroke = restartStroke = strokeRecorded = false;
        if (pencilTrail != null) pencilTrail.gameObject.SetActive(false);
    }
}
