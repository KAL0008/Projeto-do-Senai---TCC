using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Exibe a avaliação atual da fase com cinco imagens de estrela,
/// uma descrição da avaliação e o contador de estrelas.
/// Coloque este componente no PainelCentro ou em um filho dele.
/// </summary>
public class PhaseStarsDisplay : MonoBehaviour
{
    [Header("Referências")]
    public DeliveryManager deliveryManager;
    public TMP_Text currentPhaseLabel;
    public TMP_Text ratingStatusText;
    public TMP_Text starCountText;
    public Image[] starImages = new Image[5];

    [Header("Cores das estrelas")]
    public Color earnedColor = new Color32(178, 217, 37, 255);
    public Color pendingColor = new Color32(164, 151, 188, 255);


    private int displayedPhase = -1;
    private int displayedStars = -1;

    void Awake()
    {
        if (deliveryManager == null) deliveryManager = FindAnyObjectByType<DeliveryManager>();
        foreach (var image in starImages)
        {
            if (image == null) continue;
            image.enabled = true; image.raycastTarget = false; image.preserveAspect = true;
            foreach (var previous in image.GetComponentsInChildren<RatingStarGraphic>(true))
                if (previous.gameObject != image.gameObject) previous.gameObject.SetActive(false);
        }
    }

    void LateUpdate()
    {
        if (deliveryManager == null || deliveryManager.Learning == null)
            return;

        int phase = deliveryManager.FaseAtual;
        int stars = Mathf.Clamp(deliveryManager.Learning.GetCurrentStars(), 0, 5);

        if (phase != displayedPhase || stars != displayedStars)
        {
            UpdateStarImages(stars);
            displayedPhase = phase;
            displayedStars = stars;
        }

        bool finished = deliveryManager.IsPhaseCompleted();
        SetText(currentPhaseLabel, deliveryManager.IsFreePlay?"AVALIAÇÃO DA SESSÃO":(finished ? "AVALIAÇÃO FINAL — FASE " : "PROGRESSO — FASE ") + phase);
        SetText(starCountText, stars + "/5");
        SetText(ratingStatusText, finished ? GetRatingStatus(stars) : deliveryManager.GetCompletedDeliveries() == 0 ? "Sem entregas" : "Em andamento");
    }

    string GetRatingStatus(int stars)
    {
        switch (stars)
        {
            case 0:
            case 1: return "Muito ruim";
            case 2: return "Ruim";
            case 3: return "Bom";
            case 4: return "Muito bom";
            case 5: return "Excelente";
            default: return "Muito ruim";
        }
    }

    void SetText(TMP_Text text, string value)
    {
        if (text != null && text.text != value)
            text.text = value;
    }

    void UpdateStarImages(int earnedStars)
    {
        for (int i = 0; i < starImages.Length; i++)
        {
            Image image = starImages[i];
            if (image == null) continue;
            var theme = UrbanVisualTheme.Current;
            if (theme != null) image.sprite = i < earnedStars ? theme.starEarned : theme.starPending;
            image.color = i < earnedStars ? earnedColor : pendingColor;
        }
    }
}
