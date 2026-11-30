using TMPro;
using UnityEngine;
public sealed class CenterHistoryRow : MonoBehaviour
{
    public TMP_Text[] cells;
    public CenterIcon statusIcon;
    public void Show(DeliveryManager.HistoryEntry entry)
    {
        cells[0].text="Entrega "+entry.number.ToString("00");
        cells[1].text=entry.late?"Atrasada":"No prazo";
        cells[1].color=entry.late?new Color32(255,196,92,255):UrbanLinkPalette.Lime;
        if(statusIcon!=null){statusIcon.kind=entry.late?CenterIcon.Kind.Clock:CenterIcon.Kind.Check;statusIcon.color=CenterIcon.IconColor;statusIcon.SetVerticesDirty();}
        cells[2].text=CenterDashboardView.Currency(entry.payment);
        cells[3].text=CenterDashboardView.Currency(entry.cost);
        cells[4].text=entry.co2.ToString("0.#")+" g";
        cells[5].text=CenterDashboardView.Currency(entry.result);
        cells[5].color=entry.result<0?new Color32(255,164,146,255):UrbanLinkPalette.Lime;
    }
}
