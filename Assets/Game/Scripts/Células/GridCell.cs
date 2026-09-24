using UnityEngine;
using UnityEngine.UI;
using TMPro;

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
        Workshop,
        DistributionCenter,
        MiniCenterLocked,
        Congested,
        Blocked
    }

    public CellType cellType =
        CellType.Empty;

    public CellType baseCellType =
        CellType.Empty;

    [Header("Interface")]
    public TMP_Text cellLabel;

    private Image image;
    private Button button;
    private GridManager gridManager;

    private Color originalColor;

    private bool isRouteHighlighted =
        false;

    private void Awake()
    {
        image =
            GetComponent<Image>();

        button =
            GetComponent<Button>();

        originalColor =
            image.color;

        gridManager =
            FindFirstObjectByType<GridManager>();

        if (button != null)
        {
            button.onClick.AddListener(
                OnCellClicked
            );
        }

        UpdateVisual();
    }

    private void OnCellClicked()
    {
        Debug.Log(
            "Célula clicada: Linha " +
            row +
            ", Coluna " +
            column +
            " | Tipo atual: " +
            cellType +
            " | Tipo base: " +
            baseCellType
        );

        if (gridManager != null)
        {
            gridManager.SelectCell(this);
        }
    }

    public void SetBaseType(
        CellType newType
    )
    {
        baseCellType =
            newType;

        cellType =
            newType;

        UpdateVisual();
    }

    public void SetTemporaryType(
        CellType newType
    )
    {
        cellType =
            newType;

        UpdateVisual();
    }

    public void RestoreBaseType()
    {
        cellType =
            baseCellType;

        UpdateVisual();
    }

    public bool IsCongested()
    {
        return
            baseCellType ==
            CellType.Congested;
    }

    public bool IsWorkshop()
    {
        return
            baseCellType ==
            CellType.Workshop;
    }

    public bool IsDistributionCenter()
    {
        return
            baseCellType ==
            CellType.DistributionCenter;
    }

    public bool IsMiniCenterLocked()
    {
        return
            baseCellType ==
            CellType.MiniCenterLocked;
    }

    public bool IsBlocked()
    {
        return
            baseCellType ==
            CellType.Blocked;
    }

    public bool IsWalkable()
    {
        return
            baseCellType ==
                CellType.Road ||

            baseCellType ==
                CellType.Workshop ||

            baseCellType ==
                CellType.DistributionCenter ||

            baseCellType ==
                CellType.Congested;
    }

    public void Select()
    {
        if (image != null)
        {
            image.color =
                Color.green;
        }
    }

    public void Deselect()
    {
        UpdateVisual();
    }

    public void SetType(
        CellType newType
    )
    {
        SetTemporaryType(
            newType
        );
    }

    public void HighlightRoute()
    {
        isRouteHighlighted =
            true;

        UpdateVisual();
    }

    public void RemoveRouteHighlight()
    {
        isRouteHighlighted =
            false;

        UpdateVisual();
    }

    public void UpdateVisual()
    {
        if (image == null)
        {
            return;
        }

        UpdateLabel();

        if (isRouteHighlighted)
        {
            image.color =
                Color.yellow;

            return;
        }

        switch (cellType)
        {
            case CellType.Empty:
                image.color = originalColor;
                break;

            case CellType.Road:
                image.color = Color.gray;
                break;

            case CellType.Origin:
                image.color = Color.green;
                break;

            case CellType.Destination:
                image.color = Color.red;
                break;

            case CellType.Workshop:
                image.color = Color.cyan;
                break;

            case CellType.DistributionCenter:
                image.color =
                    new Color(
                        0.2f,
                        0.55f,
                        1f
                    );
                break;

            case CellType.MiniCenterLocked:
                image.color =
                    new Color(
                        0.25f,
                        0.25f,
                        0.25f
                    );
                break;

            case CellType.Congested:
                image.color =
                    new Color(
                        1f,
                        0.5f,
                        0f
                    );
                break;

            case CellType.Blocked:
                image.color =
                    new Color(
                        0.5f,
                        0.15f,
                        0.65f
                    );
                break;
        }
    }

    void UpdateLabel()
    {
        if (cellLabel == null)
        {
            return;
        }

        if (
            baseCellType ==
            CellType.Workshop
        )
        {
            cellLabel.text =
                "OFICINA";

            return;
        }

        if (
            baseCellType ==
            CellType.DistributionCenter
        )
        {
            cellLabel.text =
                "CENTRO";

            return;
        }

        if (
            baseCellType ==
            CellType.MiniCenterLocked
        )
        {
            cellLabel.text =
                "BASE\nBLOQUEADA";

            return;
        }

        cellLabel.text =
            "";
    }
}
