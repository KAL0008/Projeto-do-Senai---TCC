using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Apresentação do resgate. Não altera carga, dinheiro, consumo nem coordenadas lógicas.
public class VehicleRecoveryVisuals : MonoBehaviour
{
    public GameObject progressPanel;
    public TMP_Text stageText;
    public TMP_Text detailText;
    public TMP_Text progressText;
    public Image progressFill;
    public Image truckPreview;
    private GridManager grid;
    private RectTransform truck;
    private Image truckImage, beacon, carriedVehicle;
    private RectTransform servicePulse;
    private RectTransform marker;
    private TMP_Text markerText;
    private readonly List<Vector2> route = new List<Vector2>();
    private float[] distances;
    private float totalDistance, size, heading;
    private bool local, active;
    readonly VehicleBodyMotion bodyMotion=new VehicleBodyMotion();
    private int previousStage = -1, previousPercent = -1;
    public bool IsAnimating => active;
    public RectTransform TruckTransform => truck;
    public bool VehicleIsLoaded => carriedVehicle != null && carriedVehicle.gameObject.activeSelf;

    public bool Begin(GridManager manager, bool workshop, bool onSite)
    {
        End();
        bodyMotion.Reset();
        grid = manager;
        local = onSite;
        Sprite sprite = UrbanVisualTheme.Current != null ? UrbanVisualTheme.Current.recoveryTruck : null;
        if (grid == null || progressPanel == null || sprite == null || stageText == null
            || detailText == null || progressText == null || progressFill == null || truckPreview == null) return false;
        route.Clear();
        if (local) route.Add(grid.RecoveryVehiclePosition);
        else route.AddRange(grid.GetRecoveryWaypoints(workshop));
        // Falha de arte ou de caminho mantém o fluxo de atendimento anterior, sem atravessar prédios.
        if (route.Count == 0) return false;
        size = grid.cellSize;
        distances = new float[route.Count];
        totalDistance = 0;
        for (int i = 1; i < route.Count; i++) distances[i] = totalDistance += Vector2.Distance(route[i - 1], route[i]);
        CreateMapVisuals(sprite);
        truck.SetParent(grid.gridParent, false);
        truck.sizeDelta = new Vector2(size * .33f, size * .675f);
        truck.gameObject.SetActive(!local);
        servicePulse.SetParent(grid.gridParent, false);
        servicePulse.anchoredPosition = grid.RecoveryVehiclePosition;
        servicePulse.gameObject.SetActive(local);
        marker.SetParent(grid.gridParent, false);
        marker.sizeDelta = new Vector2(size, size * .27f);
        markerText.text = local ? "SERVIÇO" : "RESGATE";
        marker.gameObject.SetActive(true);
        truckPreview.sprite = UrbanVisualTheme.Current.recoveryTruckSide != null ? UrbanVisualTheme.Current.recoveryTruckSide : sprite;
        truckPreview.preserveAspect = true;
        active = true;
        previousStage = previousPercent = -1;
        progressPanel.SetActive(true);
        progressPanel.transform.SetAsLastSibling();
        RenderProgress(0f);
        return true;
    }

    void CreateMapVisuals(Sprite sprite)
    {
        if (truck == null)
        {
            truck = NewImage("ReboqueAnimado", transform, out truckImage);
            truckImage.preserveAspect = true;
            var light = NewImage("SinalizadorAmbar", truck, out beacon);
            light.anchoredPosition = new Vector2(0, size * .32f);
            light.sizeDelta = new Vector2(size * .22f, size * .055f);
            var cargo = NewImage("VeiculoNaPlataforma", truck, out carriedVehicle);
            cargo.sizeDelta = new Vector2(size * .22f, size * .36f);
            carriedVehicle.preserveAspect = true;
            servicePulse = new GameObject("AtendimentoNoLocal", typeof(RectTransform), typeof(CanvasRenderer), typeof(MapVehicleHalo)).GetComponent<RectTransform>();
            var halo = servicePulse.GetComponent<MapVehicleHalo>();
            halo.raycastTarget = false;
            halo.color = new Color32(255, 202, 75, 180);
            Image plate;
            marker = NewImage("IdentificacaoDoResgate", transform, out plate);
            plate.color = new Color32(35, 23, 60, 245);
            var label = new GameObject("TextoDoResgate", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            label.transform.SetParent(marker, false);
            markerText = label.GetComponent<TMP_Text>();
            markerText.font = stageText.font;
            markerText.fontSizeMin = 14; markerText.fontSizeMax = 18; markerText.enableAutoSizing = true;
            markerText.color = new Color32(206, 240, 91, 255);
            markerText.alignment = TextAlignmentOptions.Center;
            markerText.raycastTarget = false;
            markerText.rectTransform.anchorMin = Vector2.zero; markerText.rectTransform.anchorMax = Vector2.one;
            markerText.rectTransform.offsetMin = markerText.rectTransform.offsetMax = Vector2.zero;
        }
        truckImage.sprite = sprite;
        carriedVehicle.sprite = UrbanVisualTheme.Current.Vehicle((int)grid.vehicleManager.currentVehicle, false);
        carriedVehicle.rectTransform.localRotation = Quaternion.Euler(0,0,
            UrbanVisualTheme.Current.reverseVanTop && grid.vehicleManager.currentVehicle != VehicleManager.VehicleType.Bicycle ? 180 : 0);
        carriedVehicle.gameObject.SetActive(false);
        carriedVehicle.rectTransform.sizeDelta = new Vector2(size * .135f, size * .225f);
        beacon.rectTransform.anchoredPosition = new Vector2(0, size * .1725f);
        beacon.rectTransform.sizeDelta = new Vector2(size * .09f, size * .02625f);
    }

    static RectTransform NewImage(string name, Transform parent, out Image image)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        image = go.GetComponent<Image>();
        image.sprite = UrbanVisualTheme.Current != null ? UrbanVisualTheme.Current.buttonSurface : SpriteArt.Get("line");
        image.type = Image.Type.Sliced;
        image.raycastTarget = false;
        return rect;
    }

    public void RenderProgress(float progress)
    {
        if (!active) return;
        float p = Mathf.Clamp01(progress);
        int stage = local ? 3 : p < .30f ? 0 : p < .45f ? 1 : p < .90f ? 2 : 3;
        if (stage != previousStage)
        {
            previousStage = stage;
            stageText.text = local ? "Atendimento no local" : stage == 0 ? "Reboque a caminho"
                : stage == 1 ? "Embarcando veículo" : stage == 2 ? "A caminho do serviço" : "Recuperando veículo";
            detailText.text = stage == 0 ? "A equipe está chegando pelas ruas da cidade."
                : stage == 1 ? "Seu veículo está sendo colocado na plataforma."
                : stage == 2 ? "Transporte seguro. A carga e os destinos estão preservados."
                : "Reposição de energia e manutenção em andamento.";
        }
        int percent = Mathf.RoundToInt(p * 100);
        if (percent != previousPercent)
        {
            previousPercent = percent;
            progressText.text = percent + "% concluído";
            progressFill.rectTransform.anchorMax = new Vector2(p, 1);
        }
        float pulse = GamePreferences.ReducedEffects ? .5f : .5f + .5f * Mathf.Sin(p * Mathf.PI * 36f);
        beacon.color = new Color(1f, .66f, .13f, .25f + .55f * pulse);
        if (local)
        {
            servicePulse.sizeDelta = Vector2.one * size * (1.08f + pulse * .08f);
            marker.anchoredPosition = grid.RecoveryVehiclePosition + Vector2.up * size * .9f;
            return;
        }

        Vector2 direction;
        float pathProgress = stage == 0 ? 1f - p / .30f : stage == 1 ? 0f : Mathf.Clamp01((p - .45f) / .45f);
        Vector2 position = SamplePath(pathProgress, out direction);
        if (stage == 0) direction = -direction;
        if (stage == 1) SamplePath(.001f, out direction);
        float targetHeading = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
        heading = p <= 0f ? targetHeading : Mathf.MoveTowardsAngle(heading, targetHeading, Time.deltaTime * 720f);
        bodyMotion.Tick(stage==0||stage==2?.7f:0,Mathf.Clamp(Mathf.DeltaAngle(heading,targetHeading)/30,-1,1),stage==1,false,Time.deltaTime,reducedEffects:GamePreferences.ReducedEffects);
        truck.anchoredPosition = position+Vector2.up*(bodyMotion.Bounce*size);
        truck.localRotation = Quaternion.Euler(0, 0, heading+bodyMotion.Angle);
        truck.localScale=new Vector3(bodyMotion.Scale.x,bodyMotion.Scale.y,1);
        marker.anchoredPosition = position + Vector2.up * size * .92f;
        float opacity = Mathf.Clamp01(p / .035f);
        truckImage.color = new Color(1, 1, 1, opacity);
        beacon.color = new Color(1f, .66f, .13f, (.25f + .55f * pulse) * opacity);
        bool loading = stage >= 1;
        carriedVehicle.gameObject.SetActive(loading);
        grid.SetRecoveryVehicleVisible(!loading);
        if (loading)
        {
            float load = Mathf.SmoothStep(0, 1, Mathf.Clamp01((p - .30f) / .15f));
            carriedVehicle.rectTransform.anchoredPosition = Vector2.Lerp(new Vector2(0, -size * .52f), new Vector2(0, -size * .12f), load);
            carriedVehicle.color = Color.white;
        }
    }

    Vector2 SamplePath(float progress, out Vector2 direction)
    {
        direction = Vector2.up;
        if (route.Count == 1 || totalDistance < .01f) return route[0];
        float distance = Mathf.Clamp01(progress) * totalDistance;
        int i = 1;
        while (i < distances.Length - 1 && distance > distances[i]) i++;
        Vector2 a = route[i - 1], b = route[i];
        direction = (b - a).normalized;
        return Vector2.Lerp(a, b, Mathf.InverseLerp(distances[i - 1], distances[i], distance));
    }

    public void End()
    {
        if (truck != null) truck.gameObject.SetActive(false);
        if (servicePulse != null) servicePulse.gameObject.SetActive(false);
        if (marker != null) marker.gameObject.SetActive(false);
        if (progressPanel != null) progressPanel.SetActive(false);
        if (active && grid != null) grid.SetRecoveryVehicleVisible(true);
        active = false;
    }
    void OnDisable() { End(); }
}
