using UnityEngine;

// A função do bairro organiza os tipos de edifício; a variação é estável ao voltar à fase.
public static class CityUrbanCatalog
{
    public const int ModelCount=18;
    static readonly int[] Residential={0,1,3,4,9,15,16},Commercial={5,7,8,11,12,13,14},Apartments={0,1,2,4,6,9,15,16},Logistics={10,6,2,5,8,11,17};
    static readonly Color[] Facades={Color.white,new Color(.95f,.98f,1),new Color(1,.96f,.91f),new Color(.96f,1,.96f),new Color(.98f,.95f,1),new Color(1,.98f,.96f)};
    public static bool Available=>UrbanVisualTheme.Current!=null&&UrbanVisualTheme.Current.cityUrbanBuildings?.Length==ModelCount*4;
    public static int Select(GridCell cell,CityBlockLayout.District district)
    {
        int[] list=district==CityBlockLayout.District.Residential?Residential:district==CityBlockLayout.District.Commercial?Commercial:district==CityBlockLayout.District.Logistics?Logistics:Apartments;
        uint seed=Seed(cell);return list[(int)(seed%(uint)list.Length)];
    }
    static uint Seed(GridCell cell){unchecked{uint value=(uint)(cell.row*73856093)^(uint)(cell.column*19349663);value^=value>>16;value*=0x7feb352d;return value^(value>>15);}}
    public static Sprite ForCell(GridCell cell,CityBlockLayout.District district,int turns)
        =>Available?UrbanVisualTheme.Current.cityUrbanBuildings[(turns&3)*ModelCount+Select(cell,district)]:null;
    public static bool IsUrban(Sprite sprite)=>Index(sprite)>=0;
    public static int Index(Sprite sprite)
    {if(!Available||sprite==null)return -1;int index=System.Array.IndexOf(UrbanVisualTheme.Current.cityUrbanBuildings,sprite);return index<0?-1:index%ModelCount;}
    public static Color Tint(GridCell cell)=>cell==null?Color.white:Facades[(int)((Seed(cell)>>8)%(uint)Facades.Length)];
    public static bool IsShop(int model)=>model==5||model==7||model==8||model==11||model==13;
}
