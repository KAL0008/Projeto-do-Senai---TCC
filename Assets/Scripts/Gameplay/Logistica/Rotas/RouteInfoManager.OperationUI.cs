using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class RouteInfoManager
{
    public Button confirmPlanButton,replanButton;
    string operationReview="";float operationRefresh;
    bool validOperationReview;
    bool? confirmUsesPrimaryArtwork;
    void UpdateActionHierarchy(bool canPlan)
    {
        bool ready = canPlan && validOperationReview;
        if (applyTourButton != null)
        {
            applyTourButton.targetGraphic.color = ready ? UrbanLinkPalette.Purple : UrbanLinkPalette.Lime;
            var label = applyTourButton.GetComponentInChildren<TMPro.TMP_Text>();
            if (label != null)
            {
                label.text = ready ? "Gerar outro percurso" : "Gerar percurso";
                label.color = ready ? UrbanLinkPalette.SoftWhite : UrbanLinkPalette.DarkPurple;
                applyTourButton.GetComponent<UrbanButtonStyle>()?.SetLabelColor(label.color);
            }
        }
        if (confirmPlanButton != null && confirmPlanButton.gameObject.activeSelf)
        {
            bool confirmReady = ready && confirmPlanButton.IsInteractable();
            if (confirmUsesPrimaryArtwork != confirmReady)
            {
                GameplayBackgroundSkin.ButtonSurface(confirmPlanButton, GameplayBackgroundSkin.Lime, confirmReady);
                var foreground = confirmReady ? UrbanLinkPalette.DarkPurple : UrbanLinkPalette.SoftWhite;
                var label = confirmPlanButton.GetComponentInChildren<TMPro.TMP_Text>(true);
                if (label != null) label.color = foreground;
                var icon = confirmPlanButton.GetComponentInChildren<CenterIcon>(true);
                if (icon != null) icon.color = foreground;
                confirmUsesPrimaryArtwork = confirmReady;
            }

            var caption = confirmPlanButton.GetComponentInChildren<TMPro.TMP_Text>(true);
            if (caption != null)
                caption.text = ready ? "Confirmar plano" : "Complete o percurso para confirmar";
        }
    }
    public void RefreshOperationReview() => operationRefresh = 0;
    void ConfirmOperation()
    {
        var plan=gridManager!=null?gridManager.LogisticsPlan:null;if(plan==null)return;
        if(!plan.ConfirmPlan(out var reason))deliveryManager.ShowOperationNotice(reason);
        operationRefresh=0;
    }
    void ReplanOperation()
    {
        var plan=gridManager!=null?gridManager.LogisticsPlan:null;if(plan==null)return;
        if(!plan.BeginReplanning(out var reason))deliveryManager.ShowOperationNotice(reason);
        operationRefresh=0;
    }
    void UpdateOperationButtons(bool visible)
    {
        var plan=gridManager!=null?gridManager.LogisticsPlan:null;
        bool active=visible&&plan!=null&&plan.OperationActive&&!gridManager.DrawingRoute;
        if(confirmPlanButton!=null)
        {
            confirmPlanButton.gameObject.SetActive(active&&plan.MovementLocked);
            if(Time.unscaledTime>=operationRefresh||operationReview.Length==0)
            {
                operationRefresh=Time.unscaledTime+.5f;
                var result=active?gridManager.ValidateOperationDraft(gridManager.PlannedRoute):null;
                bool valid=result!=null&&result.valid;string resource="";
                if(valid)valid=gridManager.ValidateOperationResources(gridManager.PlannedRoute,out resource);
                validOperationReview=valid;
                if(active)
                {
                    string body="<color=#B2D925><b>REVISÃO DO PLANEJAMENTO</b></color>\n";
                    if(!deliveryManager.UsesIntroInterface && gridManager.PlannedRoute!=null&&gridManager.PlannedRoute.Count>0)
                    {
                        var path = new List<GridCell>(gridManager.PlannedRoute);
                        var estimate = gridManager.EstimateRoute(path);
                        body += "\n" + result.ProgressText + "\n";
                        if (TrainingSession.Active || deliveryManager.IsFreePlay)
                            body += "\n<b>Estimativa com retorno</b>\n~" + estimate.seconds.ToString("0.0")
                                + " s · " + estimate.cells + " trechos\nPercurso: R$ " + estimate.cost.ToString("0.00")
                                + "\nCO₂: " + estimate.co2.ToString("0.#") + " g\nDesgaste: +" + estimate.wear + "%\n";
                        else
                        {
                            body += "\n<b>Com retorno ao Centro</b>\nTempo estimado: ~" + estimate.seconds.ToString("0.0") + " s\n";
                            if (deliveryManager.FaseAtual == 2)
                                body += "Compare Menor distância e Evitar trânsito.\n";
                            if (deliveryManager.FaseAtual >= 4)
                            {
                                string emissions = gridManager.GetSustainabilityRouteHint(path, estimate);
                                if (!string.IsNullOrEmpty(emissions)) body += emissions + "\n";
                            }
                            if (deliveryManager.FaseAtual >= 3)
                                body += "Custo do percurso: R$ " + estimate.cost.ToString("0.00") + "\n";
                        }
                    }
                    string confirmation = TrainingSession.Active && !FirstDayTraining.AllowsConfirmation
                        ? "Caminho válido. Siga as instruções da Capi para liberar a confirmação."
                        : "Caminho válido. Confirme para liberar a saída.";
                    string problem = resource.Length > 0 ? resource : result?.reason ?? "Desenhe ou gere um percurso completo.";
                    body += valid ? "\n<color=#B2D925>" + confirmation + "</color>"
                        : "\n<color=#FFD54F>" + problem + "</color>";
                    if (TrainingSession.Active || deliveryManager.IsFreePlay)
                        body += "\n\n" + RouteGuideLegend;
                    operationReview=body;
                }
            }
            confirmPlanButton.interactable = validOperationReview &&
                (!TrainingSession.Active || FirstDayTraining.AllowsConfirmation);
        }
        if(active&&plan.HasConfirmedPlan&&plan.RemainingWaypoints>0)SetButtonState(true);
        if(replanButton!=null)
        {
            replanButton.gameObject.SetActive(active&&(plan.HasConfirmedPlan||plan.HasDeparted));
            if(active)
            {
                var rt=(RectTransform)replanButton.transform;
                rt.anchorMin=new Vector2(.06f,plan.HasConfirmedPlan?.005f:.18f);rt.anchorMax=new Vector2(.94f,plan.HasConfirmedPlan?.08f:.25f);rt.offsetMin=rt.offsetMax=Vector2.zero;
            }
        }
    }
    const string RouteGuideLegend = "Verde: próxima parada · roxo: trechos seguintes · branco tracejado: volta ao Centro.";
    bool ShowOperationReview()
    {
        var plan=gridManager!=null?gridManager.LogisticsPlan:null;
        if(plan==null||!plan.OperationActive)return false;
        if(plan.MovementLocked)SetText(operationReview.Length>0?operationReview:plan.PlanStatus);
        else if (!TrainingSession.Active && !deliveryManager.IsFreePlay)
            SetText("<b>PLANO CONFIRMADO</b>\n\nSiga a linha verde até o próximo destino.");
        else SetText("<color=#B2D925><b>PLANO CONFIRMADO</b></color>\n\n"+plan.PlanStatus+"\n\n"+plan.RemainingWaypoints+" trechos restantes.\n"+RouteGuideLegend+"\n\nManual: siga o traçado e confirme as entregas na ordem.\nAutomático: inicie para executar o caminho confirmado.\n\nPare em segurança e use Replanejar rota para alterar o percurso.");
        return true;
    }
}
