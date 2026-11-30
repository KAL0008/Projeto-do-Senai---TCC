using System.Linq;
using UnityEditor;
using UnityEngine;

// Seleciona os objetos reais da cena aberta, inclusive quando desativados.
public static class EditablePanelMenu
{
    static void Open(string name)
    {
        var panel = Resources.FindObjectsOfTypeAll<EditablePanelView>()
            .FirstOrDefault(view => view.gameObject.scene.IsValid() && view.name == name);
        if (panel == null)
        {
            EditorUtility.DisplayDialog("Painel da cena", "Esse painel não pertence à cena aberta. Abra Game para frota e dicas, ou Tutorial para treinamento.", "OK");
            return;
        }
        Selection.activeGameObject = panel.gameObject;
        EditorGUIUtility.PingObject(panel.gameObject);
    }

    static void Options() { Open("Configuracoes"); }

    static void Fleet() { Open("ComparacaoVeiculos"); }

    static void FleetButton() { Open("BotaoCompararVeiculos"); }

    static void Coach() { Open("DicaContextual"); }

    static void Training() { Open("TreinamentoGuiado"); }

    static void TrainingCard() { Open("CartaoTreinamento"); }
}
