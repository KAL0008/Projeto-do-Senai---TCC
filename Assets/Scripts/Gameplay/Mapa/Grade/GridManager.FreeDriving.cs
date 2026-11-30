using UnityEngine;

public partial class GridManager
{
    Vector2 freeVelocity;
    float freeDistance;
    bool freePose;
    float collisionFlashUntil;
    public float CollisionOpacity => RecoveryActive || GamePreferences.ReducedEffects || Time.time >= collisionFlashUntil
        ? 1f : Mathf.Repeat(collisionFlashUntil - Time.time, .22f) > .11f ? .45f : 1f;
    public bool FreeDrivingPose => freePose && ManualDriver != null && ManualDriver.ManualEnabled && !RecoveryActive;
    public Vector2 DeliveryFootprint => vehicleManager != null ? vehicleManager.MapFootprint : new Vector2(.10f,.25f);

    public void TakeManualDrivingPose()
    {
        if (vehicle == null) return;
        // A rota automática mantém a posição de faixa no filho visual.
        Vector2 position = RecoveryVehiclePosition;
        vehicle.GetComponent<RectTransform>().anchoredPosition = position;
        vehicleManager?.SetTravelVisual(Vector2.zero, Vector2.zero);
        freeVelocity = Vector2.zero;
        freePose = true;
    }

    // Input changes velocity every frame. No route coroutine owns manual movement.
    public void DriveFreely(Vector2 input, float deltaTime)
    {
        if (deltaTime <= 0 || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime)) return;

        // Integrate the entire frame in small steps instead of slowing the
        // vehicle relative to the delivery clock on low frame rates.
        int steps = Mathf.Max(1, Mathf.CeilToInt(deltaTime * 60f));
        float step = deltaTime / steps;
        for (int i = 0; i < steps; i++)
            if (!AdvanceFreeDriving(input, step)) break;
    }

    bool AdvanceFreeDriving(Vector2 input, float dt)
    {
        if (!HasMap || vehicle == null || ManualDriver == null || !ManualDriver.ManualEnabled ||
            !ManualDriver.CanControl || IsConfirmingDelivery || RecoveryActive) return false;
        if (TrainingSession.Active && !FirstDayTraining.AllowsManualInput)
        {
            StopFreeDriving();
            return false;
        }
        if (isMoving && !freePose) return false;
        if (input.sqrMagnitude < .0001f) { StopFreeDriving(); return false; }
        if(LogisticsPlan!=null&&!LogisticsPlan.AllowMovement(input.sqrMagnitude>.01f)){StopFreeDriving();return false;}
        if (IsVehicleDisabled) { StopFreeDriving(); return false; }
        var rect = vehicle.GetComponent<RectTransform>();
        if (!freePose)
        {
            TakeManualDrivingPose();
        }
        float speed = GetMovementSpeed(VehicleCell, true, false);
        Vector2 target = Vector2.ClampMagnitude(input, 1) * speed;
        // Acceleração mais gradual evita reverter a trajetória num único instante ao inverter a tecla.
        freeVelocity = Vector2.MoveTowards(freeVelocity, target, cellSize * (input.sqrMagnitude > .01f ? 3.2f : 6f) * dt);
        Vector2 position = rect.anchoredPosition;
        float impactStrength = freeVelocity.magnitude / Mathf.Max(1f, speed);
        Vector2 displacement = freeVelocity * dt;
        // Small swept steps prevent crossing a wall during a slow frame.
        int steps = Mathf.Max(1, Mathf.CeilToInt(displacement.magnitude / (cellSize * .035f)));
        bool signalWaiting=false, collisionBlocked=false, newImpact=false;
        for (int i = 0; i < steps; i++)
        {
            Vector2 step = displacement / steps;
            Vector2 previousPosition=position;
            if (!FreePositionAllowed(position + step))
            {
                var horizontal = new Vector2(step.x, 0);
                var vertical = new Vector2(0, step.y);
                bool canSlideX = Mathf.Abs(horizontal.x) > .0001f && FreePositionAllowed(position + horizontal);
                bool canSlideY = Mathf.Abs(vertical.y) > .0001f && FreePositionAllowed(position + vertical);
                if (!canSlideX && !canSlideY) { freeVelocity = Vector2.zero; break; }
                step = canSlideX && (!canSlideY || Mathf.Abs(horizontal.x) >= Mathf.Abs(vertical.y)) ? horizontal : vertical;
                if (step.x == 0f) freeVelocity.x = 0;
                if (step.y == 0f) freeVelocity.y = 0;
            }
            if(Traffic!=null&&!Traffic.CanDriveManualStep(position,step)){signalWaiting=true;freeVelocity=Vector2.zero;break;}
            if (Traffic != null && Traffic.BlockManualCollision(position, step, impactStrength, out newImpact))
            {
                collisionBlocked = true;
                freeVelocity = Vector2.zero;
                break;
            }
            position += step;
            if (step.sqrMagnitude > .000001f) deliveryHeading = step.normalized;
            Traffic?.RecordManualMovement(previousPosition,position);
        }
        float distance = Vector2.Distance(rect.anchoredPosition, position);
        bool wasMoving = isMoving;
        isMoving = distance > .001f;
        if (isMoving && !wasMoving)
        {
            deliveryManager.BeginDeliveryRoute();
            LogisticsPlan?.ExecutionStarted();
            Navigation?.FollowVehicleMovement();
        }
        if (distance > .001f)
        {
            rect.anchoredPosition = position;
            TrainingSession.Signal("driving.manual.moved");
            vehicleManager?.SetTravelVisual(Vector2.zero, deliveryHeading);
            var cell = FreeLogicalCell(position);
            if (cell != null) { vehicleRow = cell.row; vehicleColumn = cell.column; LogisticsPlan?.ObservePosition(cell); }
            freeDistance += distance;
            while (freeDistance >= cellSize)
            {
                freeDistance -= cellSize;
                RecordDrivenCell(VehicleCell);
                if (IsVehicleDisabled) { StopFreeDriving(); break; }
            }
        }
        IsWaitingForTraffic = signalWaiting;
        vehicleManager?.SetAtDistributionCenter(!isMoving && VehicleCell == distributionCenterCell);
        maintenanceManager?.SetAtWorkshop(!isMoving && VehicleCell == workshopCell);
        if (collisionBlocked)
        {
            ManualDriver.RequireRelease();
            if (newImpact)
            {
                Vector2 retreat = -displacement.normalized * (cellSize * .09f);
                Vector2 retreatStep = retreat / 4f;
                // Stay in the current route cell and avoid pushing into a second obstacle.
                for (int i = 0; i < 4; i++)
                {
                    Vector2 candidate = position + retreatStep;
                    if (FreeLogicalCell(candidate) != VehicleCell || !FreePositionAllowed(candidate) ||
                        !Traffic.CanDriveManualStep(position, retreatStep) ||
                        Traffic.BlockManualCollision(position, retreatStep, 0f, out _, registerImpact: false)) break;
                    position = candidate;
                }
                rect.anchoredPosition = position;
                isMoving = false;
                collisionFlashUntil = Time.time + .66f;
            }
        }
        if (!isMoving && waitingForReturnToCenter) CheckReturnToCenter();
        return !collisionBlocked && !signalWaiting && !IsVehicleDisabled && !IsConfirmingDelivery;
    }

    public void StopFreeDriving()
    {
        freeVelocity = Vector2.zero;
        if (FreeDrivingPose && !IsConfirmingDelivery)
        {
            isMoving = false;
            IsWaitingForTraffic = false;
        }
    }

    GridCell FreeLogicalCell(Vector2 position)
    {
        foreach (var service in new[] { distributionCenterCell, fuelStationCell, workshopCell })
            if (service != null && Vector2.Distance(position, service.ServiceParkingPosition) < cellSize * .22f) return service;
        int column = Mathf.RoundToInt(position.x / cellSize + (columns - 1) * .5f);
        int row = Mathf.RoundToInt(position.y / cellSize + (rows - 1) * .5f);
        var cell = GetCell(row, column);
        if (cell != null && cell.ServiceOwner != null) return cell.ServiceOwner.ServiceEntrance;
        return cell != null && cell.ServiceEntrance != null ? cell.ServiceEntrance : cell;
    }

    bool FreePositionAllowed(Vector2 position)
    {
        // Drivable forecourts follow the same authored gates as the service artwork.
        foreach (var service in new[] { distributionCenterCell, fuelStationCell, workshopCell })
        {
            if (service == null || service.ServiceEntrance == null) continue;
            Vector2 a = service.ServiceRoadGate, b = service.ServiceParkingPosition;
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(position - a, ab) / Mathf.Max(.001f, ab.sqrMagnitude));
            if (Vector2.Distance(position, a + ab * t) < cellSize * .18f) return true;
        }
        int column = Mathf.RoundToInt(position.x / cellSize + (columns - 1) * .5f);
        int row = Mathf.RoundToInt(position.y / cellSize + (rows - 1) * .5f);
        var cell = GetCell(row, column);
        if (cell == null || !cell.IsWalkable() || cell.ServiceEntrance != null || cell.ServiceOwner != null) return false;
        Vector2 offset = position - CellPosition(cell);
        // Connected strips form the road surface, leaving buildings and sidewalks solid.
        float lane = cellSize * .37f;
        if (Mathf.Abs(offset.x) <= lane && Mathf.Abs(offset.y) <= lane) return true;
        var dx = offset.x >= 0 ? 1 : -1;
        var dy = offset.y >= 0 ? 1 : -1;
        var horizontal = GetCell(row, column + dx);
        var vertical = GetCell(row + dy, column);
        return Mathf.Abs(offset.y) <= lane && horizontal != null && horizontal.IsWalkable() && horizontal.ServiceEntrance == null && horizontal.ServiceOwner == null
            || Mathf.Abs(offset.x) <= lane && vertical != null && vertical.IsWalkable() && vertical.ServiceEntrance == null && vertical.ServiceOwner == null;
    }
}
