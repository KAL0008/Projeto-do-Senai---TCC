using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class RouteInfoManager
{
    readonly List<Button> auxiliaryControls=new List<Button>();int knownControlCount=-1;
    public void LayoutPlanningControls()
    {
        if(planningPanel==null)return;var panel=(RectTransform)planningPanel.transform;
        panel.anchorMin=new Vector2(.64f,.05f);panel.anchorMax=new Vector2(.985f,.82f);
        panel.sizeDelta=Vector2.zero;
        if(!planningPanel.activeInHierarchy)return;
        float width=panel.rect.width,height=Mathf.Clamp(panel.rect.height*.068f,42,56),gap=10,margin=24,y=20;
        bool Visible(Button button)=>button!=null&&button.gameObject.activeSelf;
        void Place(Button button,float x,float w)
        {
            if(!Visible(button))return;
            var rect=(RectTransform)button.transform;if(rect.parent!=panel)rect.SetParent(panel,false);
            rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.zero;rect.anchoredPosition=new Vector2(x,y);rect.sizeDelta=new Vector2(w,height);
            var label=button.GetComponentInChildren<TMP_Text>(true);if(label!=null){label.enableAutoSizing=true;label.fontSizeMin=13;label.fontSizeMax=20;label.margin=new Vector4(12,3,12,3);}
        }
        void Full(Button button){if(!Visible(button))return;Place(button,margin,width-margin*2);y+=height+gap;}
        void Pair(Button a,Button b)
        {
            if(!Visible(a)&&!Visible(b))return;
            float half=(width-margin*2-gap)*.5f;
            if(!Visible(a)){Full(b);return;}if(!Visible(b)){Full(a);return;}
            Place(a,margin,half);Place(b,margin+half+gap,half);y+=height+gap;
        }
        Full(confirmPlanButton);Full(replanButton);
        Pair(shortestRouteButton,trafficAwareRouteButton);Full(applyTourButton);Pair(nextPriorityButton,reverseTourButton);
        if(knownControlCount!=panel.childCount)
        {
            auxiliaryControls.Clear();foreach(var button in panel.GetComponentsInChildren<Button>(true))
            {
                if(button==confirmPlanButton||button==replanButton||button==shortestRouteButton||button==trafficAwareRouteButton||button==applyTourButton||button==nextPriorityButton||button==reverseTourButton||button==PlannerToggle)continue;
                if(button.transform.parent==panel)auxiliaryControls.Add(button);
            }
            knownControlCount=panel.childCount;
        }
        Button pending=null;foreach(var button in auxiliaryControls)if(Visible(button))
        {if(pending==null)pending=button;else{Pair(pending,button);pending=null;}}
        if(pending!=null)Full(pending);
        if(DetailsScroll!=null)
        {
            var reading=(RectTransform)DetailsScroll.transform;
            reading.anchorMin=Vector2.zero;reading.anchorMax=Vector2.one;reading.offsetMin=new Vector2(margin,y+12);reading.offsetMax=new Vector2(-margin,-66);
        }
    }
}
