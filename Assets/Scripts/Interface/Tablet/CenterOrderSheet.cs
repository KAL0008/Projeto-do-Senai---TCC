using TMPro;
using UnityEngine;
public sealed class CenterOrderSheet : MonoBehaviour
{
    public DeliveryManager manager;
    public int offerIndex;
    public TMP_Text payment,deadline,contents,spaces,requirement,compatibility;
    public GameObject selectedFooter;
    public CenterIcon statusIcon;
    CanvasGroup selection;
    float selectionOpacity;

    void Awake()
    {
        if (selectedFooter == null) return;
        selection = selectedFooter.GetComponent<CanvasGroup>();
        if (selection == null) selection = selectedFooter.AddComponent<CanvasGroup>();
        selection.blocksRaycasts = false;
        selection.interactable = false;
        var ink = new Color32(48, 34, 69, 255);
        foreach (TMP_Text detail in new[] { deadline, contents, spaces, requirement })
        {
            detail.color = ink;
            detail.fontStyle |= FontStyles.Bold;
        }
    }

    void OnDisable() => selectionOpacity = 0f;

    void LateUpdate()
    {
        if(manager==null||!manager.TryGetOfferPresentation(offerIndex,out var offer))return;
        payment.text=CenterDashboardView.Currency(offer.payment);
        deadline.text="Prazo mínimo: "+offer.seconds+" s";
        contents.text=offer.description;
        spaces.text=offer.spaces+(offer.spaces==1?" espaço":" espaços");
        requirement.text=offer.needsVan?"Requer uma van":"Qualquer veículo";
        compatibility.text=offer.compatible?"Veículo compatível":"Veículo incompatível";
        compatibility.color=offer.compatible?UrbanLinkPalette.DarkPurple:new Color32(151,83,18,255);
        var icon = offer.compatible ? CenterIcon.Kind.Check : CenterIcon.Kind.Warning;
        if (statusIcon.kind != icon)
        {
            statusIcon.kind = icon;
            statusIcon.SetVerticesDirty();
        }
        if (selection == null) return;
        float target = manager.SelectedOfferIndex == offerIndex ? 1f : 0f;
        selectionOpacity = GamePreferences.ReducedEffects ? target :
            Mathf.MoveTowards(selectionOpacity, target, Time.unscaledDeltaTime * 8f);
        selection.alpha = selectionOpacity;
        if (selectedFooter.activeSelf != (selectionOpacity > 0f))
            selectedFooter.SetActive(selectionOpacity > 0f);
    }
}
