using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public static class CitySceneryChecks
{
    public static string Check(GridManager grid)
    {
        var theme=UrbanVisualTheme.Current;var occupied=new HashSet<string>();int plazas=0;
        foreach(var image in grid.gridParent.GetComponentsInChildren<Image>())
        {
            if(image.name!="ConteudoDoLote"||image.sprite==null||!image.enabled)continue;
            int kind=Array.IndexOf(theme.cityNature,image.sprite);if(kind<0)continue;
            if(kind==1||kind==3||kind==6||kind==7)throw new Exception("Equipamento urbano sem contexto: "+image.sprite.name);
            var cell=image.GetComponentInParent<GridCell>();var block=new CityBlockLayout(cell,grid.rows/2,grid.columns/2);
            var access=grid.GetCell(block.plazaRow,block.accessColumn);
            if(access==null||!access.IsCourtyardAccess||access.HasResidentialAddress)throw new Exception("Praça sem passagem livre até a calçada.");
            if(kind==2&&block.district!=CityBlockLayout.District.Logistics)throw new Exception("Pátio logístico fora do quarteirão do Centro.");
            if(kind==4&&block.district!=CityBlockLayout.District.Commercial)throw new Exception("Bicicletário fora da área comercial.");
            string key=$"{block.minRow},{block.maxRow},{block.minColumn},{block.maxColumn}";
            if(!occupied.Add(key))throw new Exception("Mais de uma instalação avulsa no mesmo quarteirão: "+key);
            plazas++;
        }
        var hud=UnityEngine.Object.FindAnyObjectByType<CornerGameplayHud>();
        if(hud!=null&&hud.offscreenButton!=null&&hud.offscreenButton.gameObject.activeInHierarchy)
        {
            var parent=(RectTransform)hud.offscreenButton.transform.parent;
            var locator=RectTransformUtility.CalculateRelativeRectTransformBounds(parent,hud.offscreenButton.transform);
            void CheckHelp(Button button)
            {
                if(button==null||!button.gameObject.activeInHierarchy)return;
                var help=RectTransformUtility.CalculateRelativeRectTransformBounds(parent,button.transform);
                var a=new Rect(locator.min.x,locator.min.y,locator.size.x,locator.size.y);
                var b=new Rect(help.min.x,help.min.y,help.size.x,help.size.y);
                if(a.Overlaps(b))throw new Exception("Localizador sobreposto ao botão de ajuda.");
            }
            CheckHelp(UnityEngine.Object.FindAnyObjectByType<OperationsAssistant>()?.helpButton);
            CheckHelp(UnityEngine.Object.FindAnyObjectByType<GameplayTutorial>()?.helpButton);
        }
        return $"{plazas} áreas comuns contextualizadas; localizador separado da ajuda.";
    }
}
