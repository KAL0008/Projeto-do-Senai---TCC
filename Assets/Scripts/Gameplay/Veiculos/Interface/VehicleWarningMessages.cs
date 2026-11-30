using System;

// Regras compartilhadas pelo painel e pelas verificações, sem alterar o veículo.
public static class VehicleWarningMessages
{
    public static int FuelSeverity(float percentage) => percentage <= 10f ? 2 : percentage <= 20f ? 1 : 0;
    public static int WearSeverity(int percentage) => percentage >= 95 ? 2 : percentage >= 80 ? 1 : 0;

    public static string Build(bool usesFuel, bool electric, float fuel, int wear)
    {
        string fuelWarning = "";
        if (usesFuel && FuelSeverity(fuel) > 0)
        {
            string name = electric ? "Bateria" : "Combustível";
            string title = fuel <= 0 ? name + " esgotado" : name + (FuelSeverity(fuel) == 2 ? " crítico" : " baixo");
            if (electric) title = fuel <= 0 ? "Bateria esgotada" : FuelSeverity(fuel) == 2 ? "Bateria crítica" : "Bateria baixa";
            fuelWarning = Line(title, Math.Max(0f, Math.Min(100f, fuel)).ToString("0.#"), FuelSeverity(fuel))
                + (electric ? "\nRecarregue no Posto ou Centro." : "\nAbasteça no Posto ou Centro.");
        }
        string wearWarning = "";
        if (WearSeverity(wear) > 0)
            wearWarning = Line(wear >= 100 ? "Desgaste máximo" : WearSeverity(wear) == 2 ? "Desgaste crítico" : "Desgaste alto",
                Math.Max(0, Math.Min(100, wear)).ToString(), WearSeverity(wear))
                + "\nSelecione a Oficina para reparar.";
        return fuelWarning + (fuelWarning.Length > 0 && wearWarning.Length > 0 ? "\n" : "") + wearWarning;
    }

    private static string Line(string title, string percentage, int severity)
        => "<color=" + (severity == 2 ? "#FF8585" : "#FFD54F") + "><b>" + title + " · " + percentage + "%</b></color>";
}
