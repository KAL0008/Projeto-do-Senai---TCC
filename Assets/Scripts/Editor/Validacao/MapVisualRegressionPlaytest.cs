using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Integration playtest for the real runtime map. Run it from the UrbanLink menu.
internal static class MapVisualRegressionPlaytest
{
    const string SessionKey = "UrbanLink.MapVisualRegression";
    const string GameScenePath = "Assets/Scenes/Game.unity";
    const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly string LogPath = Path.Combine(Path.GetTempPath(), "UrbanLinkMapVisualRegression.txt");

    static GridManager grid;
    static GridCell[] serviceCells;
    static MapArrivalFeedback feedback;
    static MethodInfo showArrivalFeedback;
    static double deadline;
    static int stage;
    static int verifyAfterFrame;
    static int parkingCase;
    static Vector2 parkedPosition;
    static bool previousManualMode;

    [InitializeOnLoadMethod]
    static void Register()
    {
        EditorApplication.update -= Tick;
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        if (SessionState.GetBool(SessionKey, false))
        {
            deadline = EditorApplication.timeSinceStartup + 30d;
            EditorApplication.update += Tick;
        }
    }

    [MenuItem("UrbanLink/Validação/Teste de regressão visual do mapa")]
    static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isPlaying)
        {
            Debug.LogWarning("Aguarde a transição de Play Mode terminar antes de iniciar o teste visual.");
            return;
        }

        SessionState.SetString(SessionKey + ".PreviousStartScene",
            AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
        if (!EditorApplication.isPlaying)
        {
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(GameScenePath);
            if (scene == null)
            {
                Debug.LogError("Cena de teste não encontrada: " + GameScenePath);
                return;
            }

            EditorSceneManager.playModeStartScene = scene;
            EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
        }

        File.WriteAllText(LogPath, "Playtest de regressão visual do mapa\n");
        SessionState.SetBool(SessionKey, true);
        deadline = EditorApplication.timeSinceStartup + 30d;
        stage = 0;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        if (!EditorApplication.isPlaying) EditorApplication.isPlaying = true;
        Debug.Log("Playtest visual iniciado. Resultado: " + LogPath);
    }

    static void Tick()
    {
        if (!SessionState.GetBool(SessionKey, false) || !EditorApplication.isPlaying) return;
        try
        {
            if (EditorApplication.timeSinceStartup > deadline)
                throw new TimeoutException("A cena do jogo ou o mapa não ficou pronto em 30 segundos.");

            if (stage == 0)
            {
                if (!PrepareAndExerciseRuntimeMap()) return;
                stage = 1;
                verifyAfterFrame = Time.frameCount;
                return;
            }

            if (Time.frameCount <= verifyAfterFrame) return;
            if (stage == 1)
            {
                VerifyParkingFeedbackAndLayers();
                InvokeArrival(serviceCells[0], true);
                stage = 2;
                verifyAfterFrame = Time.frameCount;
                return;
            }

            if (stage == 2)
            {
                VerifyDeliveryFeedbackReuse();
                previousManualMode = grid.ManualDriver.ManualEnabled;
                parkingCase = 0;
                PrepareParkedModeChange();
                stage = 3;
                verifyAfterFrame = Time.frameCount;
                return;
            }
            if (Vector2.Distance(grid.RecoveryVehiclePosition, parkedPosition) > .01f)
                throw new Exception("Trocar a direção deslocou o veículo em " + serviceCells[parkingCase / 2].MapLabel);
            Pass("Posição mantida em " + serviceCells[parkingCase / 2].MapLabel +
                (parkingCase % 2 == 0 ? " (automático → manual)" : " (manual → automático)"));
            if (++parkingCase < serviceCells.Length * 2)
            {
                PrepareParkedModeChange();
                verifyAfterFrame = Time.frameCount;
                return;
            }
            Finish(true, null);
        }
        catch (Exception error)
        {
            Finish(false, error);
        }
    }

    static void PrepareParkedModeChange()
    {
        var cell = serviceCells[parkingCase / 2];
        if (parkingCase % 2 == 0)
        {
            SetPrivateField(grid, "vehicleRow", cell.row);
            SetPrivateField(grid, "vehicleColumn", cell.column);
            typeof(GridManager).GetMethod("PlaceVehicleAtStop", PrivateInstance).Invoke(grid, new object[] { cell });
            parkedPosition = cell.ServiceParkingPosition;
            grid.TakeManualDrivingPose();
        }
        // Set the runtime mode without saving the user's driving preference.
        SetPrivateField(grid.ManualDriver, "manualEnabled", parkingCase % 2 == 0);
    }

    static bool PrepareAndExerciseRuntimeMap()
    {
        grid = Object.FindAnyObjectByType<GridManager>();
        if (grid == null || !grid.HasMap || grid.gridParent == null) return false;

        var theme = UrbanVisualTheme.Current;
        if (theme == null) throw new Exception("UrbanVisualTheme.Current não está disponível.");

        GridCell center = grid.DistributionCenter;
        GridCell workshop = null;
        GridCell station = null;
        foreach (var cell in grid.gridParent.GetComponentsInChildren<GridCell>(true))
        {
            if (cell.IsWorkshop()) workshop = cell;
            else if (cell.IsFuelStation()) station = cell;
        }
        if (center == null || workshop == null || station == null)
            throw new Exception("O mapa precisa conter Centro, Oficina e Posto para o teste.");
        serviceCells = new[] { center, workshop, station };

        foreach (var cell in serviceCells)
        {
            if (!MapDetailArtwork.HasSprite(cell.baseCellType))
                throw new Exception("Falta a arte de detalhe do serviço " + cell.MapLabel + ".");

            // Simulate lost runtime references plus stale duplicate children (for example,
            // after object reconstruction) and exercise GridCell's recovery path.
            AddDuplicate(cell.transform, "IndicadorDoServico", typeof(Image));
            cell.transform.GetChild(cell.transform.childCount - 1).gameObject.AddComponent<Outline>();
            AddDuplicate(cell.transform, "SpritesDoMapa", typeof(MapDetailArtwork));
            AddDuplicate(cell.transform, "MarcadoresSobreSprites", typeof(GridCellArtwork));
            SetPrivateField(cell, "serviceBadge", null);
            SetPrivateField(cell, "detailArtwork", null);
            SetPrivateField(cell, "detailMarkers", null);
            cell.UpdateVisual();
            var marker = GetPrivateField(cell, "serviceBadge") as Image;
            for (int i = 0; i < 3; i++)
            {
                cell.Select();
                cell.Deselect();
                if (GetPrivateField(cell, "serviceBadge") as Image != marker)
                    throw new Exception("A seleção recriou o emblema de " + cell.MapLabel + ".");
            }
            Pass("Atualização visual executada para " + cell.MapLabel);
        }

        // Preload two stale feedback instances and clear the cached reference. The
        // production arrival method must recover one and remove the extra instance.
        AddDuplicate(grid.gridParent, "ConfirmacaoDeChegada", typeof(MapArrivalFeedback));
        AddDuplicate(grid.gridParent, "ConfirmacaoDeChegada", typeof(MapArrivalFeedback));
        SetPrivateField(grid, "arrivalFeedback", null);
        showArrivalFeedback = typeof(GridManager).GetMethod("ShowArrivalFeedback", PrivateInstance);
        if (showArrivalFeedback == null)
            throw new MissingMethodException("GridManager.ShowArrivalFeedback não encontrado.");

        for (int i = 0; i < serviceCells.Length; i++)
        {
            InvokeArrival(serviceCells[i], false);
            var current = GetPrivateField(grid, "arrivalFeedback") as MapArrivalFeedback;
            if (current == null) throw new Exception("Feedback de estacionamento não foi criado.");
            if (feedback == null) feedback = current;
            else if (feedback != current) throw new Exception("O feedback não reutilizou a mesma instância entre serviços.");
            if (current.IsDelivery) throw new Exception("Chegada a serviço recebeu o estado de entrega.");
            if (Vector2.Distance(current.rectTransform.anchoredPosition, grid.RecoveryVehiclePosition) > .01f)
                throw new Exception("Feedback de serviço não está ancorado na posição visual do veículo.");
            Pass("Feedback de estacionamento reutilizado em " + serviceCells[i].MapLabel);
        }
        return true;
    }

    static void VerifyParkingFeedbackAndLayers()
    {
        foreach (var cell in serviceCells)
        {
            if(FindNamedChild(cell.transform,"IndicadorDoServico")!=null)
                throw new Exception("Uma cópia do emblema ainda está dentro do lote de " + cell.MapLabel + ".");
            CheckNamedLayerCount(cell, "SpritesDoMapa");
            CheckNamedLayerCount(cell, "MarcadoresSobreSprites");
            var layer = grid.mapArea.Find("MarcadoresDeServicos");
            var badge = layer != null ? FindNamedChild(layer, "Servico_" + cell.row + "_" + cell.column) : null;
            if (badge == null || badge.GetComponent<Image>() == null ||
                GetPrivateField(cell, "serviceBadge") as Image != badge.GetComponent<Image>())
                throw new Exception("Emblema de serviço ausente em " + cell.MapLabel + ".");
            if (badge.GetComponents<Outline>().Length != 0)
                throw new Exception("Contorno ainda sobrepõe o emblema de " + cell.MapLabel + ".");
            VerifyServiceBadgeLimits(cell, (RectTransform)badge);
        }

        var feedbacks = grid.gridParent.GetComponentsInChildren<MapArrivalFeedback>(true);
        if (feedbacks.Length != 1 || feedbacks[0] != feedback)
            throw new Exception("O mapa não manteve uma única instância de MapArrivalFeedback.");
        if (feedback.IsDelivery) throw new Exception("O feedback de estacionamento está marcado como entrega.");

        var parts = GetVisualParts(feedback);
        if (parts.Length != 1) throw new Exception("Esperado exatamente um SpriteVisual reutilizado no feedback de estacionamento.");
        var theme = UrbanVisualTheme.Current;
        if (theme == null || theme.arrivalParking == null || parts[0].GetComponent<Image>().sprite != theme.arrivalParking)
            throw new Exception("O feedback não está exibindo o sprite de estacionamento configurado.");
        var rect = feedback.rectTransform;
        var expectedOffset = new Vector2(0f, .55f) * Mathf.Min(rect.rect.width, rect.rect.height);
        if (Vector2.Distance(parts[0].anchoredPosition, expectedOffset) > .02f)
            throw new Exception("O símbolo de estacionamento não está acima do veículo.");
        Pass("Camadas sem duplicatas; estacionamento usa um único sprite acima do veículo.");
    }

    static void VerifyServiceBadgeLimits(GridCell cell, RectTransform badge)
    {
        var update = typeof(GridCell).GetMethod("PositionServiceBadge", PrivateInstance);
        var anchorProperty = typeof(GridCell).GetProperty("ServiceBadgeAnchor", PrivateInstance);
        var cellRect = (RectTransform)cell.transform;
        Vector2 anchor = (Vector2)anchorProperty.GetValue(cell);
        Vector2 point = badge.parent.InverseTransformPoint(cellRect.TransformPoint(
            cellRect.rect.min + Vector2.Scale(anchor, cellRect.rect.size)));
        float nearEdge = grid.cellSize * .04f;
        foreach (float span in new[] {grid.cellSize * 3f, grid.cellSize * 10f, grid.cellSize * 25f})
        foreach (Vector2 edge in new[] {Vector2.left, Vector2.right, Vector2.up, Vector2.down})
        {
            Vector2 center = point - edge * (span * .5f - nearEdge);
            var viewport = new Rect(center - Vector2.one * span * .5f, Vector2.one * span);
            update.Invoke(cell, new object[] {viewport});
            Vector2 low = badge.anchoredPosition - badge.sizeDelta * .5f;
            Vector2 high = badge.anchoredPosition + badge.sizeDelta * .5f;
            if (!badge.gameObject.activeSelf || low.x < viewport.xMin - .01f || low.y < viewport.yMin - .01f ||
                high.x > viewport.xMax + .01f || high.y > viewport.yMax + .01f)
                throw new Exception("Emblema recortado ao aproximar o mapa de uma borda: " + cell.MapLabel);
        }
        Pass("Emblema inteiro nas quatro bordas em três escalas de mapa: " + cell.MapLabel);
    }

    static void VerifyDeliveryFeedbackReuse()
    {
        var feedbacks = grid.gridParent.GetComponentsInChildren<MapArrivalFeedback>(true);
        if (feedbacks.Length != 1 || feedbacks[0] != feedback)
            throw new Exception("A troca para feedback de entrega criou outra instância.");
        if (!feedback.IsDelivery) throw new Exception("O estado de entrega não foi aplicado.");

        var parts = GetVisualParts(feedback);
        if (parts.Length != 1) throw new Exception("SpriteParts criou novos elementos em vez de reutilizar o sprite.");
        var theme = UrbanVisualTheme.Current;
        if (theme == null || theme.arrivalCheck == null || parts[0].GetComponent<Image>().sprite != theme.arrivalCheck)
            throw new Exception("O feedback de entrega não está exibindo o sprite de confirmação configurado.");
        var rect = feedback.rectTransform;
        var expectedOffset = new Vector2(.52f, .35f) * Mathf.Min(rect.rect.width, rect.rect.height);
        if (Vector2.Distance(parts[0].anchoredPosition, expectedOffset) > .02f)
            throw new Exception("A posição visual do feedback de entrega mudou inesperadamente.");
        Pass("Feedback de entrega reutiliza o elemento existente e mantém o sprite/offset esperado.");
    }

    static void InvokeArrival(GridCell cell, bool delivered)
    {
        showArrivalFeedback.Invoke(grid, new object[] { cell, delivered });
    }

    static void AddDuplicate(Transform parent, string name, Type componentType)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        obj.layer = parent.gameObject.layer;
        obj.transform.SetParent(parent, false);
        obj.AddComponent(componentType);
    }

    static void SetPrivateField(object target, string fieldName, object value)
    {
        var field = target.GetType().GetField(fieldName, PrivateInstance);
        if (field == null) throw new MissingFieldException(target.GetType().Name, fieldName);
        field.SetValue(target, value);
    }

    static object GetPrivateField(object target, string fieldName)
    {
        var field = target.GetType().GetField(fieldName, PrivateInstance);
        if (field == null) throw new MissingFieldException(target.GetType().Name, fieldName);
        return field.GetValue(target);
    }

    static Transform FindNamedChild(Transform parent, string name)
    {
        for (int i = 0; i < parent.childCount; i++)
            if (parent.GetChild(i).name == name) return parent.GetChild(i);
        return null;
    }

    static void CheckNamedLayerCount(GridCell cell, string name)
    {
        int count = 0;
        for (int i = 0; i < cell.transform.childCount; i++)
            if (cell.transform.GetChild(i).name == name) count++;
        if (count != 1) throw new Exception(cell.MapLabel + ": esperado 1 filho '" + name + "', encontrados " + count + ".");
    }

    static RectTransform[] GetVisualParts(MapArrivalFeedback owner)
    {
        var found = new System.Collections.Generic.List<RectTransform>();
        for (int i = 0; i < owner.transform.childCount; i++)
        {
            var child = owner.transform.GetChild(i);
            if (child.name.StartsWith("SpriteVisual", StringComparison.Ordinal))
                found.Add(child as RectTransform);
        }
        return found.ToArray();
    }

    static void Pass(string message)
    {
        File.AppendAllText(LogPath, "PASS " + message + "\n");
    }

    static void Finish(bool success, Exception error)
    {
        if (stage == 3 && grid != null && grid.ManualDriver != null)
            SetPrivateField(grid.ManualDriver, "manualEnabled", previousManualMode);
        EditorApplication.update -= Tick;
        SessionState.SetBool(SessionKey, false);
        RestorePlayModeStartScene();
        string result = success ? "RESULTADO PASS" : "RESULTADO FAIL\n" + error;
        File.AppendAllText(LogPath, result + "\n");
        if (success) Debug.Log("Playtest visual PASS. Relatório: " + LogPath);
        else Debug.LogError("Playtest visual FAIL. Relatório: " + LogPath + "\n" + error);
    }

    static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.ExitingPlayMode || !SessionState.GetBool(SessionKey, false)) return;
        EditorApplication.update -= Tick;
        SessionState.SetBool(SessionKey, false);
        RestorePlayModeStartScene();
        File.AppendAllText(LogPath, "RESULTADO ABORTADO: Play Mode encerrado antes da conclusão.\n");
    }

    static void RestorePlayModeStartScene()
    {
        string previous = SessionState.GetString(SessionKey + ".PreviousStartScene", string.Empty);
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous)
            ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
    }
}
