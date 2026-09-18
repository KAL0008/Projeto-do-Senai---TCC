using UnityEngine;
using UnityEngine.UI;

public class GridCell : MonoBehaviour
{
    public int row;
    public int column;

    public enum CellType
    {
        Empty,
        Road,
        Origin,
        Destination,
        Recharge,
        Congested
    }

    public CellType cellType = CellType.Empty;

    private Image image;
    private Button button;
    private GridManager gridManager;

    private Color originalColor;

    private bool isRouteHighlighted = false;

    private void Awake()
    {
        image = GetComponent<Image>();
        button = GetComponent<Button>();

        originalColor = image.color;

        gridManager =
            FindFirstObjectByType<GridManager>();

        button.onClick.AddListener(
            OnCellClicked
        );
    }

    private void OnCellClicked()
    {
        Debug.Log(
            "Célula clicada: Linha " +
            row +
            ", Coluna " +
            column +
            " | Tipo: " +
            cellType
        );

        gridManager.SelectCell(this);
    }

    public void Select()
    {
        image.color = Color.green;
    }

    public void Deselect()
    {
        UpdateVisual();
    }

    public void SetType(
        CellType newType
    )
    {
        cellType = newType;

        UpdateVisual();
    }

    public void HighlightRoute()
    {
        isRouteHighlighted = true;

        UpdateVisual();
    }

    public void RemoveRouteHighlight()
    {
        isRouteHighlighted = false;

        UpdateVisual();
    }

    public void UpdateVisual()
    {
        if (isRouteHighlighted)
        {
            image.color = Color.yellow;

            return;
        }

        switch (cellType)
        {
            case CellType.Empty:

                image.color =
                    originalColor;

                break;

            case CellType.Road:

                image.color =
                    Color.gray;

                break;

            case CellType.Origin:

                image.color =
                    Color.green;

                break;

            case CellType.Destination:

                image.color =
                    Color.red;

                break;

            case CellType.Recharge:

                image.color =
                    Color.cyan;

                break;

            case CellType.Congested:

                image.color =
                    new Color(
                        1f,
                        0.5f,
                        0f
                    );

                break;
        }
    }
}