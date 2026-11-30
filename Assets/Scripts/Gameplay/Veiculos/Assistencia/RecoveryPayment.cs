using System;
using System.Globalization;

public static class RecoveryPayment
{
    public static float AfterCharge(float cost, float balance) => balance - Math.Max(0f, cost);
    public static string Describe(float cost, float balance)
    {
        float after = AfterCharge(cost, balance);
        var culture = CultureInfo.GetCultureInfo("pt-BR");
        string value = "R$ " + after.ToString("N2", culture);
        if (after < 0f) value = "<color=#FF8585>" + value + "</color>";
        return "Cobrança integral: R$ " + Math.Max(0f, cost).ToString("N2", culture)
            + ".\nSaldo após atendimento: " + value + "."
            + (after < 0f ? "\nO saldo ficará negativo; as próximas entregas ajudam a recuperá-lo." : "");
    }
}
