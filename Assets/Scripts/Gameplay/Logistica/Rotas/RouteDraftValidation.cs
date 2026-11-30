using System.Collections.Generic;

public sealed class RouteDraftValidation
{
    public bool valid,returnReached;
    public int reached;
    public string reason="";
    public readonly List<int> expectedNumbers=new List<int>();
    public string ProgressText
    {
        get
        {
            var parts=new List<string>();
            for(int i=0;i<expectedNumbers.Count;i++)parts.Add((i<reached?"<color=#B2D925>":"<color=#F9FBFE>")+(i+1)+". Entrega "+expectedNumbers[i]+(i<reached?": válida</color>":": pendente</color>"));
            parts.Add(returnReached?"<color=#B2D925>Centro: válido</color>":"Centro: retorno pendente");
            return string.Join("  ·  ",parts);
        }
    }
}
