using UnityEngine;
using UnityEngine.UI;

public class VehicleArtwork : Image
{
    [SerializeField] VehicleManager.VehicleType vehicleType;
    [SerializeField] bool showroom;
    float pedalClock, priorSpeed, brakeUntil, turnUntil, manualTurn;
    Vector2 priorPosition, turnHeading;
    bool sampled;
    SpriteParts parts;
    GridManager cityGrid;
    VehicleMotionEffects effects;
    readonly VehicleBodyMotion bodyMotion=new VehicleBodyMotion();

    public void SetVehicle(VehicleManager.VehicleType value)
    {
        if (vehicleType != value) sampled = false;
        vehicleType = value;
        raycastTarget = false;
    }
    public void SetShowroomView(bool value) => showroom = value;

    protected override void OnDisable()
    {
        sampled = false;
        effects?.Reset();
        bodyMotion.Reset();
        base.OnDisable();
    }

    void LateUpdate()
    {
        sprite = SpriteArt.Get("clear");
        raycastTarget = false;
        parts ??= new SpriteParts(rectTransform);
        parts.Begin();
        var theme = UrbanVisualTheme.Current;
        var art = theme != null ? theme.Vehicle((int)vehicleType, showroom) : null;
        bool bicycle = vehicleType == VehicleManager.VehicleType.Bicycle;
        float speed = 0f, turn = 0f;
        if (!showroom)
        {
            if (cityGrid == null) cityGrid = FindAnyObjectByType<GridManager>();
            if (cityGrid != null)
            {
                SampleMovement(out speed, out turn);
                if (bicycle && theme != null && theme.useCityOverhaul && theme.cityBikeFrames?.Length == 3)
                {
                    bool cycling = speed > .025f && !GamePreferences.ReducedEffects;
                    if (cycling) pedalClock = Mathf.Repeat(pedalClock + speed * Time.deltaTime * 9f, 3f);
                    // The cycling atlas uses the same canvas for every frame.
                    art = theme.cityBikeFrames[cycling ? (int)pedalClock : 0] ?? art ?? theme.cityBikeStopped;
                }
            }
        }
        if (art != null)
        {
            var rect = rectTransform.rect;
            float scale = Mathf.Min(rect.width / art.rect.width, rect.height / art.rect.height)*(showroom?.92f:1f);
            Vector2 size = art.rect.size * scale;
            Vector2 center = rect.center;
            bool brakingMotion=!showroom&&cityGrid!=null&&(cityGrid.IsWaitingForTraffic||Time.time<brakeUntil);
            if(!showroom){bodyMotion.Tick(speed,turn,brakingMotion,bicycle,cityGrid!=null&&cityGrid.GameplaySuspended?0:Time.deltaTime,reducedEffects:GamePreferences.ReducedEffects);center.y+=rect.height*bodyMotion.Bounce;}
            var body = new Rect(center - size * .5f, size);
            var tint = color;
            if (!showroom && cityGrid != null) tint.a *= cityGrid.CollisionOpacity;
            if (theme.useCityOverhaul && !showroom)
                parts.Put(art, new Rect(body.position + new Vector2(1, -1), size), new Color(0, 0, 0, 44f / 255f * tint.a));
            parts.Put(art, body, tint, (!showroom && !bicycle && theme.reverseVanTop ? 180 : 0)+(showroom?0:bodyMotion.Angle));
            if (!showroom && cityGrid != null)
            {
                bool driving = !cityGrid.RecoveryActive && (cityGrid.IsDriving || speed > .025f);
                bool wet = driving && cityGrid.weatherManager != null && cityGrid.weatherManager.IsRaining();
                bool braking = !cityGrid.RecoveryActive && (cityGrid.IsWaitingForTraffic || Time.time < brakeUntil);
                var brakeMount = bicycle && theme.useCityOverhaul
                    ? VehicleMotionEffects.BicycleBrakeMount
                    : default;
                if (wet || braking || turn != 0f || brakeMount.IsDefined)
                    effects ??= new VehicleMotionEffects(rectTransform);
                effects?.Render(body, driving && !bicycle ? turn : 0f, braking, wet, speed, tint.a, twoWheels: bicycle, brakeMount: brakeMount);
            }
        }
        else effects?.Reset();
        parts.End();
    }

    void SampleMovement(out float speed, out float turn)
    {
        var root = (RectTransform)rectTransform.parent;
        Vector2 position = root.anchoredPosition + rectTransform.anchoredPosition;
        Vector2 movement = position - priorPosition;
        float time = Time.time;
        if (!sampled)
        {
            priorSpeed = 0f;
            brakeUntil = turnUntil = 0f;
            turnHeading = Vector2.zero;
        }
        speed = sampled && Time.deltaTime > 0f && !cityGrid.RecoveryActive
            ? Mathf.Min(4f, movement.magnitude / (cityGrid.cellSize * Time.deltaTime)) : 0f;
        if (Time.deltaTime > 0f)
        {
            if (priorSpeed > .15f && speed < priorSpeed * .72f)
                brakeUntil = time + .45f;

            if (speed > .025f && movement.sqrMagnitude > .000001f)
            {
                Vector2 heading = movement.normalized;
                if (turnHeading == Vector2.zero) turnHeading = heading;
                float angle = Vector2.SignedAngle(turnHeading, heading);
                if (Mathf.Abs(angle) >= 25f)
                {
                    manualTurn = -Mathf.Sign(angle);
                    turnUntil = time + .65f;
                    turnHeading = heading;
                }
            }
            else if (!cityGrid.IsDriving) turnHeading = Vector2.zero;
            priorSpeed = speed;
        }
        priorPosition = position;
        sampled = true;
        turn = cityGrid.Traffic?.Simulation?.DeliveryTurnSignal ?? 0f;
        if (turn == 0f && time < turnUntil) turn = manualTurn;
    }
}
