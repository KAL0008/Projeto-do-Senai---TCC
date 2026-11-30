using System.Collections.Generic;
using UnityEngine;

public partial class GridManager
{
    readonly List<Vector2Int> recentDeliveryAddresses=new List<Vector2Int>();
    int orderRhythmTurn;
    static readonly float[][] DistanceRhythm={
        new[]{.12f,.28f,.20f,.40f},
        new[]{.18f,.45f,.28f,.58f},
        new[]{.25f,.70f,.48f,.80f},
        new[]{.18f,.78f,.45f,.85f},
        new[]{.22f,.38f,.82f,.55f}
    };
    void ResetOrderRhythm(){recentDeliveryAddresses.Clear();orderRhythmTurn=0;}
    int DeliveryRegion(int row,int column)=>(row>=rows/2?2:0)+(column>=columns/2?1:0);
    void RememberDeliveryAddress(GridCell cell)
    {
        recentDeliveryAddresses.Add(new Vector2Int(cell.column,cell.row));
        if(recentDeliveryAddresses.Count>8)recentDeliveryAddresses.RemoveAt(0);
    }
    int PickRhythmicDestination(List<GridCell> candidates,Dictionary<GridCell,int> distances,int stop)
    {
        var ordered=new List<int>();foreach(var cell in candidates)ordered.Add(distances[cell]);ordered.Sort();
        int phase=Mathf.Clamp(FaseAtual,1,5);var rhythm=DistanceRhythm[phase-1];
        float rank=rhythm[(orderRhythmTurn+stop)%rhythm.Length];
        bool cluster=phase==5&&stop%3==1&&deliveryDestinations.Count>0;
        bool spread=phase>=3&&stop>0&&!cluster;
        if(phase==5&&stop%3==2)rank=.85f;
        int desired=ordered[Mathf.RoundToInt((ordered.Count-1)*rank)];
        float range=Mathf.Max(3,ordered[ordered.Count-1]-ordered[0]);
        float best=float.PositiveInfinity;int chosen=0;
        for(int i=0;i<candidates.Count;i++)
        {
            var cell=candidates[i];float score=Mathf.Abs(distances[cell]-desired)/range;
            foreach(var recent in recentDeliveryAddresses)
            {
                int separation=Mathf.Abs(cell.column-recent.x)+Mathf.Abs(cell.row-recent.y);
                if(separation==0)score+=4f;
                else if(separation<=2)score+=.12f;
            }
            if(recentDeliveryAddresses.Count>0&&!cluster)
            {
                var last=recentDeliveryAddresses[recentDeliveryAddresses.Count-1];
                if(DeliveryRegion(cell.row,cell.column)==DeliveryRegion(last.y,last.x))score+=phase<=2?.04f:.12f;
            }
            if(cluster)
            {
                var anchor=deliveryDestinations[0];
                int separation=Mathf.Abs(cell.column-anchor.column)+Mathf.Abs(cell.row-anchor.row);
                score=Mathf.Abs(separation-3)/3f+score*.2f;
            }
            else if(spread)
            {
                int nearest=int.MaxValue;
                foreach(var selected in deliveryDestinations)
                    nearest=Mathf.Min(nearest,Mathf.Abs(cell.column-selected.column)+Mathf.Abs(cell.row-selected.row));
                score+=Mathf.Max(0,6-nearest)*.10f;
            }
            score+=Random.Range(0f,.10f);
            if(score<best){best=score;chosen=i;}
        }
        return chosen;
    }
}
