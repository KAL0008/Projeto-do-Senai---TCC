using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[DefaultExecutionOrder(100)]
[RequireComponent(typeof(GridManager),typeof(TrafficRoadNetworkView))]
[DisallowMultipleComponent]
public class UrbanTrafficManager : MonoBehaviour
{
    [Header("Simulação")]
    [SerializeField] private TrafficSettings settings = new TrafficSettings();
    [Header("Interface da camada de trânsito")]
    public Button trafficLayerButton;
    public TMP_Text trafficLayerLabel;
    public TMP_Text trafficStatusText;
    [SerializeField] private bool showTrafficLayer;
    [Header("Debug — somente na Scene do Editor")]
    [SerializeField] private bool showAgentRoutes;
    private GridManager grid;
    private TrafficRoadNetworkView roadView;
    private TrafficSimulation simulation;
    private RectTransform visualRoot;
    private CityPeopleLayer streetDepth;
    private GridCell vehicleVisualMap;
    private Image[] images;
    private TrafficOverlayGraphic overlay;
    TrafficSignalVisuals signals;
    [Header("Infrações na condução manual")]
    [Min(0)] public float redLightFine = 30f;
    [Min(0)] public float wrongWayFine = 10f;
    [Min(1)] public float wrongWayFineInterval = 8f;
    [Min(0)] public float collisionPenalty = 15f;
    [Range(0,100)] public int collisionWear = 5;
    [Min(0)] public float lightCollisionPenalty=5f;
    [Range(0,100)] public int lightCollisionWear=1;
    float nextWrongWayFine;
    bool PracticeProtection=>grid!=null&&grid.GetComponent<ManualDrivingPractice>()!=null&&grid.GetComponent<ManualDrivingPractice>().ProtectionActive;
    readonly System.Collections.Generic.HashSet<int> collisionContacts = new System.Collections.Generic.HashSet<int>();
    public bool BlockManualCollision(Vector2 position,Vector2 step,float impactStrength, out bool newImpact, bool registerImpact = true)
    {
        newImpact = false;
        if (simulation == null || grid == null || grid.ManualDriver == null || !grid.ManualDriver.ManualEnabled) return false;
        float cell=grid.cellSize;
        grid.GetDeliveryTrafficPose(out _, out var heading, out _);
        if (heading.sqrMagnitude < .5f) heading = step.normalized;
        Vector2 body = grid.DeliveryFootprint * cell;
        collisionContacts.RemoveWhere(id => !simulation.Agents[id].Active ||
            TrafficSimulation.VehicleOverlapDepth(simulation.Agents[id], position, heading, body, cell) < -cell * .06f);
        if (step.sqrMagnitude < .000001f) return false;
        foreach(var car in simulation.Agents)
        {
            if(!car.Active)continue;
            if ((car.Position-position).sqrMagnitude > cell*cell) continue;
            float after = TrafficSimulation.VehicleOverlapDepth(car, position + step, registerImpact ? step.normalized : heading, body, cell);
            float before = TrafficSimulation.VehicleOverlapDepth(car, position, heading, body, cell);
            if (!TrafficSimulation.BlocksContact(before,after,position-car.Position,position+step-car.Position,cell)) continue;
            if (!registerImpact) return true;
            newImpact = collisionContacts.Add(car.Id);
            var delivery=grid.deliveryManager;
            if (newImpact && !TrainingSession.Active && delivery != null && delivery.moneyManager != null)
            {
                bool heavy=impactStrength>=.65f;
                int damage=PracticeProtection||grid.maintenanceManager!=null&&!grid.maintenanceManager.WearEnabled?0:heavy?collisionWear:lightCollisionWear;
                float amount=PracticeProtection?0:Mathf.Max(0,heavy?collisionPenalty:lightCollisionPenalty);
                delivery.moneyManager.AddMoney(-amount);
                delivery.costManager?.AddCollisionCost(amount);
                grid.maintenanceManager?.AddCollisionWear(damage);
                GameAudio.Play(GameSound.Critical);
                delivery.ShowPenaltyNotice(PracticeProtection?"Colisão no treino: sem cobrança e sem dano. Afaste o veículo e tente passar com cuidado.":(heavy?"Colisão":"Toque leve")+" • Penalidade: R$ "+amount.ToString("N2",System.Globalization.CultureInfo.GetCultureInfo("pt-BR"))+(damage>0?" • Desgaste: +"+damage+"%":"")+".\nAfaste o veículo com cuidado. O impacto entrou nos custos da fase.");
            }
            return true;
        }
        return false;
    }
    public bool CanDriveStep(Vector2 position,Vector2 step)=>simulation==null||simulation.CanDriveStep(position,step);
    public bool CanDriveManualStep(Vector2 position,Vector2 step)=>simulation==null||simulation.CanDriveStep(position,step,true);
    public void RecordManualMovement(Vector2 from,Vector2 to)
    {
        if(TrainingSession.Active||grid==null||grid.ManualDriver==null||!grid.ManualDriver.ManualEnabled)return;
        if(grid.vehicleManager!=null&&grid.vehicleManager.currentVehicle==VehicleManager.VehicleType.Bicycle)return;
        int count=simulation!=null?simulation.RecordManualCrossing(from,to):0;
        bool wrongWay=simulation!=null&&simulation.RecordManualWrongWay(from,to);
        if(PracticeProtection)return;
        if(wrongWay&&Time.time<nextWrongWayFine)wrongWay=false;
        if(wrongWay)nextWrongWayFine=Time.time+Mathf.Max(1,wrongWayFineInterval);
        var delivery=grid.deliveryManager;
        if((count==0&&!wrongWay)||delivery==null||delivery.moneyManager==null)return;
        float amount=Mathf.Max(0,redLightFine)*count+(wrongWay?Mathf.Max(0,wrongWayFine):0);
        delivery.moneyManager.AddMoney(-amount);
        if(delivery.costManager!=null)delivery.costManager.AddTrafficFineCost(amount);
        GameAudio.Play(GameSound.Warning);
        string reason=count>0?(wrongWay?"Sinal vermelho e contramão":"Sinal vermelho avançado"):"Condução na contramão";
        delivery.ShowPenaltyNotice(reason+" • Multa: R$ "+amount.ToString("N2",System.Globalization.CultureInfo.GetCultureInfo("pt-BR"))+".\nValor descontado do saldo e incluído nos custos da fase.");
    }
    private int revision=-1,phase=-1;
    private float uiTimer,refreshTimer;
    readonly CitySimulationBudget simulationBudget=new CitySimulationBudget();
    CityAmbientLife ambientLife;CityActivities cityActivities;
    public double SimulationBacklog=>simulationBudget.PendingSeconds;
    public float PresentationBlend=>Mathf.Clamp01((float)simulationBudget.PendingSeconds/settings.simulationStep);
    public double ProcessedCityTime=>simulationBudget.ProcessedSeconds;
    public bool SimulationOverloaded=>simulationBudget.Overloaded;
    private bool pendingRefresh;
    bool useDistrictTraffic;
    static readonly float[] PhaseDemand={.35f,.85f,1,1.15f,1.3f};
    public TrafficSettings Settings=>settings;
    public TrafficSimulation Simulation=>simulation;
    public float EventDemandMultiplier {get;private set;}=1;
    public void SetEventDemand(float multiplier){EventDemandMultiplier=Mathf.Clamp(multiplier,.5f,1.4f);}
    public bool OverlayVisible=>showTrafficLayer;
    public bool CanPlaceRoadblock(GridCell cell)=>simulation==null||phase!=grid.FaseAtual||!simulation.IsRoadInUse(cell.row,cell.column);
    public int VisualCount=>images!=null?images.Length:0;
    public void KeepVehiclesVisible()
    {
        if(visualRoot!=null)visualRoot.SetAsLastSibling();
        KeepSignalsVisible();
    }
    public void KeepSignalsVisible(){signals?.KeepAboveVehicles();}
    public bool TryReserveDeliveryTurn(Vector2 center,Vector2 incoming,float duration)
        =>simulation==null||simulation.TryReserveDeliveryTurn(center,incoming,duration);
    public float DeliveryTurnClearance(Vector2 center,float halfLength)
        =>simulation!=null?simulation.DeliveryTurnClearance(center,halfLength):(grid!=null?grid.cellSize:70)*.18f;
    public void EndDeliveryTurn(){if(simulation!=null)simulation.EndDeliveryTurn();}
    public void BeginDeliveryRoute(TrafficDeliveryPath path){if(simulation!=null)simulation.BeginDeliveryPath(path);}
    public void EndDeliveryRoute(){if(simulation!=null){simulation.EndDeliveryTurn();simulation.EndDeliveryPath();}}
    public float AdvanceDelivery(float progress,float speed,float dt,float halfLength,out bool waiting)
    {
        waiting=false;
        return simulation!=null ? simulation.AdvanceDelivery(progress,speed,dt,halfLength,out waiting) : speed*dt;
    }
    public float EstimateDeliveryQueueDelay(TrafficDeliveryPath path,float speed)
        =>simulation!=null ? simulation.EstimateDeliveryQueueDelay(path,speed) : 0;
    public TrafficRoadNetwork PrepareDeliveryNetwork()
    {
        if(grid==null||!grid.HasMap)return null;
        var network=roadView.Network;
        if(network!=null)SynchronizeNetwork(network);
        return network;
    }
    void SynchronizeNetwork(TrafficRoadNetwork network)
    {
        if(simulation!=null&&revision==roadView.Revision&&images!=null&&images.Length==settings.maxVehicles)return;
        bool reset=simulation==null||phase!=grid.FaseAtual||images==null||images.Length!=settings.maxVehicles;
        if(reset&&useDistrictTraffic&&grid.UsesCityDistricts)
            settings.regions=new[]{
                new TrafficRegion{name="Residencial",cells=new RectInt(0,0,grid.columns/2,grid.rows),capacity=1.2f,entryDemand=.8f},
                new TrafficRegion{name="Comércio",cells=new RectInt(grid.columns/2,0,grid.columns-grid.columns/2,grid.rows),capacity=1f,entryDemand=1.15f},
                new TrafficRegion{name="Eixo principal",cells=new RectInt(0,grid.rows/2,grid.columns,1),capacity=1.35f,entryDemand=1.15f}};
        if(simulation==null||images==null||images.Length!=settings.maxVehicles){simulation=new TrafficSimulation(settings);collisionContacts.Clear();}
        if(reset){collisionContacts.Clear();nextWrongWayFine=0;}
        simulation.SignalsEnabled=true;simulation.Rebuild(network,reset);revision=roadView.Revision;phase=grid.FaseAtual;
        // Arrival rate alone eventually filled even the introductory map while
        // the player was reading. Size the live fleet to the available streets.
        simulation.VehicleLimit=GetVehicleLimit(grid.FaseAtual,network.Nodes.Count,settings.maxVehicles);
        EnsureVisuals();visualRoot.SetAsLastSibling();grid.KeepDeliveryVisible();ApplyLevels();ApplyOverlay();
        if(reset)simulationBudget.Reset();
    }
    void Awake(){grid=GetComponent<GridManager>();roadView=GetComponent<TrafficRoadNetworkView>();settings.Validate();useDistrictTraffic=settings.regions==null||settings.regions.Length==0;}
    public static int GetVehicleLimit(int phase,int roadCells,int capacity)
        =>Mathf.Min(capacity,phase<=1?8:Mathf.Max(12,Mathf.RoundToInt(roadCells*.35f)));
    void OnEnable(){if(trafficLayerButton!=null)trafficLayerButton.onClick.AddListener(ToggleOverlay);if(visualRoot!=null)visualRoot.gameObject.SetActive(true);}
    void OnDisable()
    {
        if (trafficLayerButton != null) trafficLayerButton.onClick.RemoveListener(ToggleOverlay);
        if (visualRoot != null) visualRoot.gameObject.SetActive(false);
        if (images != null)
            foreach (Image image in images)
                if (image != null) image.gameObject.SetActive(false);
    }
    void OnValidate(){if(settings==null)settings=new TrafficSettings();settings.Validate();}
    public float GetSpeedMultiplier(GridCell cell)=>simulation!=null?simulation.SpeedMultiplier(cell.row,cell.column):1;
    public void SetIntensity(float value){settings.intensity=Mathf.Clamp(value,0,3);}
    public void ToggleOverlay()
    {
        if(GameOptions.BlocksInput)return;
        showTrafficLayer=!showTrafficLayer;
        ApplyOverlay();
        if(showTrafficLayer)TrainingSession.Signal("traffic.inspected");
    }
    public void SetOverlay(bool visible){showTrafficLayer=visible;ApplyOverlay();}
    void ApplyOverlay()
    {
        if(overlay!=null){overlay.enabled=showTrafficLayer;overlay.SetVerticesDirty();}
        if(trafficLayerLabel!=null)trafficLayerLabel.text=showTrafficLayer?"Trânsito: visível [T]":"Trânsito: oculto [T]";
        if(trafficLayerButton!=null&&trafficLayerButton.targetGraphic!=null)trafficLayerButton.targetGraphic.color=showTrafficLayer?new Color32(71,56,101,255):new Color32(49,35,82,255);
    }
    void Update()
    {
#if ENABLE_INPUT_SYSTEM
        if(Keyboard.current!=null&&Keyboard.current.tKey.wasPressedThisFrame)ToggleOverlay();
#elif ENABLE_LEGACY_INPUT_MANAGER
        if(Input.GetKeyDown(KeyCode.T))ToggleOverlay();
#endif
        if(grid==null||!grid.HasMap)return;
        var network=roadView.Network;if(network==null)return;
        SynchronizeNetwork(network);
        grid.GetDeliveryTrafficPose(out var deliveryPosition,out var deliveryHeading,out bool deliveryPresent);
        var footprint = grid.DeliveryFootprint;
        simulation.SetDeliveryPose(deliveryPosition, deliveryHeading, deliveryPresent, footprint.y * .5f, footprint.x);
        var delivery=grid.deliveryManager;
        bool running=delivery!=null&&delivery.HasPhaseStarted()&&!delivery.IsPhaseCompleted()
            &&(delivery.instructionsPanel==null||!delivery.instructionsPanel.activeInHierarchy)
            &&!GameOptions.BlocksInput&&!GameplayPause.BlocksInput;
        if (grid.GameplaySuspended) simulationBudget.DiscardPending();
        if(running&&!grid.GameplaySuspended&&Time.timeScale>0)
        {
            simulation.Demand=PhaseDemand[Mathf.Clamp(grid.FaseAtual-1,0,4)]*EventDemandMultiplier;simulation.TutorialFlow=grid.FaseAtual==1;
            simulationBudget.Add(Time.deltaTime);
            if(ambientLife==null)ambientLife=GetComponent<CityAmbientLife>();
            if(cityActivities==null)cityActivities=GetComponent<CityActivities>();
            int steps=0;
            while(steps++<8&&simulationBudget.Consume(settings.simulationStep))
            {
                simulation.BeginPedestrianOccupancyFrame();
                ambientLife?.Simulate(settings.simulationStep);
                cityActivities?.Simulate(settings.simulationStep);
                simulation.Step(settings.simulationStep);
                if(simulation.LevelsChanged){ApplyLevels();pendingRefresh=true;}
            }
        }
        refreshTimer+=Time.deltaTime;
        if(pendingRefresh&&refreshTimer>=1.5f){pendingRefresh=false;refreshTimer=0;grid.RefreshTrafficPlanning();}
        if(signals==null)signals=new TrafficSignalVisuals(grid);signals.Render(simulation,network);
        grid.KeepPlayerVehicleVisible();
        RenderAgents();uiTimer+=Time.unscaledDeltaTime;if(uiTimer>=.5f){uiTimer=0;UpdateStatus();}
    }
    void EnsureVisuals()
    {
        if(visualRoot==null)
        {
            var obj=new GameObject("VeiculosDoTransito",typeof(RectTransform),typeof(RectMask2D));obj.layer=5;visualRoot=obj.GetComponent<RectTransform>();visualRoot.SetParent(grid.gridParent,false);
            visualRoot.anchorMin=Vector2.zero;visualRoot.anchorMax=Vector2.one;visualRoot.offsetMin=visualRoot.offsetMax=Vector2.zero;
            obj.GetComponent<RectMask2D>().softness=new Vector2Int(5,5);
            var heat=new GameObject("CondicoesDasVias",typeof(RectTransform),typeof(CanvasRenderer),typeof(TrafficOverlayGraphic));heat.layer=5;heat.transform.SetParent(visualRoot,false);
            var rect=heat.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;overlay=heat.GetComponent<TrafficOverlayGraphic>();overlay.Manager=this;overlay.raycastTarget=false;
        }
        var currentMap = grid.GetCell(0, 0);
        if (images != null && images.Length == settings.maxVehicles && vehicleVisualMap == currentMap) return;
        streetDepth = grid.GetComponent<CityPeopleLayer>() ?? grid.gameObject.AddComponent<CityPeopleLayer>();
        if (images != null)
            foreach (Image old in images)
                if (old != null)
                {
                    old.gameObject.SetActive(false);
                    streetDepth.Remove(old);
                }
        vehicleVisualMap = currentMap;
        motionEffects.Clear();
        bodyMotions=null;
        images=new Image[settings.maxVehicles];
        for(int i=0;i<images.Length;i++)
        {
            var obj=new GameObject("CarroNPC_"+i,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));obj.layer=5;obj.transform.SetParent(visualRoot,false);var image=obj.GetComponent<Image>();image.raycastTarget=false;image.preserveAspect=true;
            image.rectTransform.anchorMin=image.rectTransform.anchorMax=new Vector2(.5f,.5f);images[i]=image;obj.SetActive(false);
            streetDepth.Register(image);
        }
    }
    void ApplyLevels()
    {
        for(int r=0;r<grid.rows;r++)for(int c=0;c<grid.columns;c++)grid.GetCell(r,c).SetTrafficLevel(simulation.Level(r,c));
        if(overlay!=null)overlay.SetVerticesDirty();
    }
    readonly Dictionary<Image, VehicleMotionEffects> motionEffects = new Dictionary<Image, VehicleMotionEffects>();
    VehicleBodyMotion[] bodyMotions;
    float[] drawnHeadings,headingVelocities;
    bool[] poseReady;

    void RenderAgents()
    {
        var theme=UrbanVisualTheme.Current;if(theme==null||theme.trafficCars==null||theme.trafficCars.Length==0)return;
        bool wet=grid.weatherManager!=null&&grid.weatherManager.IsRaining();
        if(bodyMotions==null||bodyMotions.Length!=images.Length){bodyMotions=new VehicleBodyMotion[images.Length];drawnHeadings=new float[images.Length];headingVelocities=new float[images.Length];poseReady=new bool[images.Length];for(int n=0;n<images.Length;n++)bodyMotions[n]=new VehicleBodyMotion();}
        for(int i=0;i<images.Length;i++)
        {
            var car=simulation.Agents[i];var image=images[i];if(image.gameObject.activeSelf!=car.Active)image.gameObject.SetActive(car.Active);
            if(!car.Active)
            {
                if(motionEffects.TryGetValue(image,out var inactiveEffects))inactiveEffects.Reset();
                bodyMotions[i].Reset();poseReady[i]=false;image.rectTransform.localScale=Vector3.one;
                continue;
            }
            int model = car.Model % theme.trafficCars.Length;
            Sprite sprite=theme.trafficCars[model];if(image.sprite!=sprite)image.sprite=sprite;
            float blend=Mathf.Clamp01((float)simulationBudget.PendingSeconds/settings.simulationStep);TrafficSimulation.RenderPose(car,blend,out var position,out var heading);
            bool variedFleet=theme.trafficCars.Length==TrafficFleetCatalog.Count;
            float desiredHeading=Mathf.Atan2(heading.y,heading.x)*Mathf.Rad2Deg-90;
            if(!poseReady[i]||GamePreferences.ReducedEffects){drawnHeadings[i]=desiredHeading;headingVelocities[i]=0;poseReady[i]=true;}
            else if(Time.deltaTime>0)drawnHeadings[i]=Mathf.SmoothDampAngle(drawnHeadings[i],desiredHeading,ref headingVelocities[i],.055f,1080,Mathf.Min(Time.deltaTime,.05f));
            var motion=bodyMotions[i];bool twoWheels=variedFleet&&model==TrafficFleetCatalog.MotorcycleModel;
            motion.Tick(car.Speed/grid.cellSize,Mathf.Clamp(headingVelocities[i]/180,-1,1),car.State==TrafficDrivingState.SlowingDown,twoWheels,grid.GameplaySuspended?0:Time.deltaTime,car.Id,GamePreferences.ReducedEffects);
            image.rectTransform.anchoredPosition=position+Vector2.up*(motion.Bounce*grid.cellSize);
            image.rectTransform.localRotation=Quaternion.Euler(0,0,drawnHeadings[i]+motion.Angle);
            image.rectTransform.localScale=new Vector3(motion.Scale.x,motion.Scale.y,1);
            image.rectTransform.sizeDelta=grid.cellSize*(variedFleet?TrafficFleetCatalog.Size(car.Model):new Vector2(.20f,.36f));image.color=new Color(1,1,1,car.Alpha);
            float signal=simulation.TurnSignal(car);
            bool braking=car.State==TrafficDrivingState.SlowingDown||car.State==TrafficDrivingState.Waiting;
            bool doorsOpen=car.BusDwellRemaining>0;
            var brakeMount = variedFleet ? TrafficFleetCatalog.BrakeMount(model) : default;
            if(!motionEffects.TryGetValue(image,out var effects))
            {
                if(!wet&&!braking&&!doorsOpen&&signal==0&&!brakeMount.IsDefined)continue;
                motionEffects.Add(image,effects=new VehicleMotionEffects(image.rectTransform));
            }
            Vector2 size=image.rectTransform.rect.size;
            if(sprite!=null)
                size=sprite.rect.size*Mathf.Min(size.x/sprite.rect.width,size.y/sprite.rect.height);
            effects.Render(new Rect(-size*.5f,size),signal,braking,wet,car.Speed/grid.cellSize,car.Alpha,doorsOpen,twoWheels: variedFleet && model == TrafficFleetCatalog.MotorcycleModel, brakeMount: brakeMount);
        }
    }
    void UpdateStatus()
    {
        if(trafficStatusText==null||simulation==null)return;int slow=0;foreach(var state in simulation.States)if(state.Level>0)slow++;
        trafficStatusText.text=slow>0 ? slow+" trechos lentos"+(showTrafficLayer?" · 1–4 traços":" · Veja [T]")
            : "Trânsito fluindo · "+simulation.ActiveCount+" carros";
    }
#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if(!showAgentRoutes||simulation==null||grid==null)return;
        foreach(var car in simulation.Agents)if(car.Active)
        {
            Gizmos.color=car.State==TrafficDrivingState.Recovering?Color.red:car.State==TrafficDrivingState.Waiting?Color.yellow:Color.cyan;
            for(int i=car.SampleIndex+1;i<car.Samples.Count;i++)Gizmos.DrawLine(grid.gridParent.TransformPoint(car.Samples[i-1].Position),grid.gridParent.TransformPoint(car.Samples[i].Position));
            UnityEditor.Handles.Label(grid.gridParent.TransformPoint(car.Position),car.Id+" "+car.State);
        }
    }
#endif
}
