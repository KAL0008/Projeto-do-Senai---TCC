using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Analyze only: originals and SpriteRects are never rewritten.
public static class LotGroundPaletteImport
{
    const string MaterialPath="Assets/Art/City/LotGroundPalette.mat";
    public struct Probe {public Sprite sprite;public Color color;public Vector2 uv;public float coverage;}
    public static IEnumerable<Sprite> UsedLots(UrbanVisualTheme theme)
    {
        var groups=new[]{theme.neighborhood,theme.neighborhoodEast,theme.neighborhoodNorth,theme.neighborhoodWest,
            theme.distributionCenterViews,theme.workshopViews,theme.fuelStationViews};
        return groups.Where(g=>g!=null).SelectMany(g=>g).Where(s=>s!=null).Distinct();
    }
    public static void Apply()
    {
        AssetDatabase.Refresh();
        var theme=AssetDatabase.LoadAssetAtPath<UrbanVisualTheme>("Assets/Resources/Icons/UrbanVisualTheme.asset");
        var shader=Shader.Find("UrbanLink/UI/Lot Ground Palette");
        if(shader==null)throw new Exception("Shader da cor dos lotes não encontrado");
        var material=AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if(material==null){material=new Material(shader);AssetDatabase.CreateAsset(material,MaterialPath);}
        else material.shader=shader;
        var textures=new Dictionary<string,Texture2D>();
        var styles=new List<UrbanVisualTheme.LotGroundStyle>();
        try
        {
            foreach(var sprite in UsedLots(theme))
            {
                string path=AssetDatabase.GetAssetPath(sprite);
                if(!textures.TryGetValue(path,out var texture))
                {
                    texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
                    if(!texture.LoadImage(File.ReadAllBytes(path)))throw new Exception("Textura inválida: "+path);
                    textures.Add(path,texture);
                }
                var probe=Analyze(sprite,texture);
                styles.Add(new UrbanVisualTheme.LotGroundStyle{sprite=sprite,sourceColor=probe.color,tolerance=.115f});
            }
        }
        finally {foreach(var texture in textures.Values)UnityEngine.Object.DestroyImmediate(texture);}
        theme.lotGrassColor=new Color32(88,116,70,255);theme.lotGrassMaterial=material;theme.lotGroundStyles=styles.ToArray();
        EditorUtility.SetDirty(material);EditorUtility.SetDirty(theme);AssetDatabase.SaveAssets();
        Debug.Log("LOT_GROUND_PALETTE_APPLIED "+styles.Count);
    }
    public static Probe Analyze(Sprite sprite,Texture2D source)
    {
        var rect=sprite.rect;float sx=source.width/(float)sprite.texture.width,sy=source.height/(float)sprite.texture.height;
        int x0=Mathf.CeilToInt(rect.xMin*sx),x1=Mathf.FloorToInt(rect.xMax*sx),y0=Mathf.CeilToInt(rect.yMin*sy),y1=Mathf.FloorToInt(rect.yMax*sy);
        var pixels=source.GetPixels32();var histogram=new Dictionary<int,int>();
        int winner=-1,peak=0;
        for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++)
        {
            var p=pixels[y*source.width+x];if(p.a<240||p.g<p.r+10||p.g<p.b+10||p.g<45||p.g>205)continue;
            int key=((p.r>>3)<<10)|((p.g>>3)<<5)|(p.b>>3);
            histogram.TryGetValue(key,out int count);histogram[key]=++count;
            if(count>peak){peak=count;winner=key;}
        }
        if(winner<0)throw new Exception("Base verde não encontrada: "+sprite.name);
        double red=0,green=0,blue=0;int amount=0,probeMargin=-1;Vector2 probe=Vector2.zero;
        for(int y=y0+2;y<y1-2;y++)for(int x=x0+2;x<x1-2;x++)
        {
            var p=pixels[y*source.width+x];int key=((p.r>>3)<<10)|((p.g>>3)<<5)|(p.b>>3);
            if(p.a<240||key!=winner)continue;
            red+=p.r;green+=p.g;blue+=p.b;amount++;
            // Prefer an interior, flat sample for render validation.
            var q=pixels[(y+1)*source.width+x+1];var back=pixels[(y-1)*source.width+x-1];
            int margin=Mathf.Min(Mathf.Min(x-x0,x1-1-x),Mathf.Min(y-y0,y1-1-y));
            bool flat=margin>=6;
            if(flat)for(int dy=-6;dy<=6;dy+=6)for(int dx=-6;dx<=6;dx+=6)
            {
                var neighbor=pixels[(y+dy)*source.width+x+dx];
                if(Mathf.Abs(neighbor.r-p.r)>3||Mathf.Abs(neighbor.g-p.g)>3||Mathf.Abs(neighbor.b-p.b)>3)flat=false;
            }
            if(flat&&margin>probeMargin&&Mathf.Abs(q.r-p.r)+Mathf.Abs(q.g-p.g)+Mathf.Abs(q.b-p.b)+Mathf.Abs(back.r-p.r)+Mathf.Abs(back.g-p.g)+Mathf.Abs(back.b-p.b)<3)
            {
                probeMargin=margin;
                probe=new Vector2((x+.5f-x0)/(x1-x0),(y+.5f-y0)/(y1-y0));
            }
        }
        if(amount==0)throw new Exception("Amostra verde vazia: "+sprite.name);
        return new Probe{sprite=sprite,color=new Color((float)(red/amount/255),(float)(green/amount/255),(float)(blue/amount/255),1),uv=probe,coverage=peak/(float)((x1-x0)*(y1-y0))};
    }
}
