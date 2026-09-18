using System.Collections;
using UnityEngine;
using TMPro;

public class EnergyManager : MonoBehaviour
{
    [Header("Interface")]
    public TMP_Text energyText;
    public GameObject rechargeMessage;

    [Header("Energy")]
    public int maxEnergy = 100;
    public int energyCostPerCell = 2;

    [Header("Recharge")]
    public float rechargeMessageTime = 1.5f;

    private int currentEnergy;

    void Start()
    {
        currentEnergy = maxEnergy;

        if (rechargeMessage != null)
        {
            rechargeMessage.SetActive(false);
        }

        UpdateEnergyText();
    }

    public int CalculateEnergyCost(
        int numberOfCells
    )
    {
        return
            numberOfCells *
            energyCostPerCell;
    }

    public bool HasEnoughEnergy(
        int numberOfCells
    )
    {
        int requiredEnergy =
            CalculateEnergyCost(
                numberOfCells
            );

        if (requiredEnergy > currentEnergy)
        {
            Debug.Log(
                "ENERGIA INSUFICIENTE! " +
                "Necessário: " +
                requiredEnergy +
                "% | Disponível: " +
                currentEnergy +
                "%"
            );

            return false;
        }

        return true;
    }

    public void ConsumeEnergy()
    {
        currentEnergy -=
            energyCostPerCell;

        if (currentEnergy < 0)
        {
            currentEnergy = 0;
        }

        UpdateEnergyText();
    }

    public void Recharge()
    {
        currentEnergy = maxEnergy;

        UpdateEnergyText();

        Debug.Log(
            "ENERGIA RECARREGADA!"
        );

        if (rechargeMessage != null)
        {
            StopCoroutine(
                nameof(
                    HideRechargeMessage
                )
            );

            rechargeMessage.SetActive(true);

            StartCoroutine(
                HideRechargeMessage()
            );
        }
    }

    IEnumerator HideRechargeMessage()
    {
        yield return new WaitForSeconds(
            rechargeMessageTime
        );

        if (rechargeMessage != null)
        {
            rechargeMessage.SetActive(false);
        }
    }

    void UpdateEnergyText()
    {
        if (energyText != null)
        {
            energyText.text =
                "Energia: " +
                currentEnergy +
                "%";
        }
    }

    public int GetCurrentEnergy()
    {
        return currentEnergy;
    }
}