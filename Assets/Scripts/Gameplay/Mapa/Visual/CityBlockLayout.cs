using UnityEngine;

// Uma função para cada quarteirão; os equipamentos não são sorteados por terreno.
public readonly struct CityBlockLayout
{
    public enum District { Residential, Commercial, Apartments, Logistics }
    public readonly District district;
    public readonly int minRow,maxRow,minColumn,maxColumn,plazaRow,plazaColumn,accessColumn;
    public CityBlockLayout(GridCell cell,int avenue,int center)
    {
        int r=cell!=null?cell.row:0,c=cell!=null?cell.column:0;var grid=cell!=null?cell.Owner:null;
        int bottom=r,top=r,left=c,right=c;
        if(grid!=null)
        {
            while(bottom>0&&!Road(grid.GetCell(bottom-1,c)))bottom--;
            while(top+1<grid.rows&&!Road(grid.GetCell(top+1,c)))top++;
            while(left>0&&!Road(grid.GetCell(r,left-1)))left--;
            while(right+1<grid.columns&&!Road(grid.GetCell(r,right+1)))right++;
        }
        minRow=bottom;maxRow=top;minColumn=left;maxColumn=right;
        float midRow=(bottom+top)*.5f,midColumn=(left+right)*.5f;
        district=midColumn<Mathf.Max(3,center*.55f)?District.Residential:
            Mathf.Abs(midRow-avenue)<=3?District.Commercial:District.Apartments;
        bool logistics=false;plazaRow=plazaColumn=accessColumn=-1;float best=float.MaxValue;
        if(grid==null)return;
        for(int row=bottom;row<=top;row++)for(int column=left;column<=right;column++)
        {
            var tile=grid.GetCell(row,column);if(tile==null)continue;
            logistics|=tile.IsDistributionCenter();
            if(tile.baseCellType!=GridCell.CellType.Empty||tile.ServiceOwner!=null)continue;
            if(Road(grid.GetCell(row-1,column))||Road(grid.GetCell(row+1,column))||Road(grid.GetCell(row,column-1))||Road(grid.GetCell(row,column+1)))continue;
            float distance=Mathf.Abs(row-midRow)+Mathf.Abs(column-midColumn);
            if(distance>=best)continue;best=distance;plazaRow=row;plazaColumn=column;
        }
        if(logistics)district=District.Logistics;
        if(plazaRow>=0)
        {
            int hubRow=plazaRow;
            bool FreeAccess(int column)
            {var tile=grid.GetCell(hubRow,column);return tile!=null&&tile.baseCellType==GridCell.CellType.Empty&&tile.ServiceOwner==null;}
            if(FreeAccess(left)&&Road(grid.GetCell(plazaRow,left-1)))accessColumn=left;
            else if(FreeAccess(right)&&Road(grid.GetCell(plazaRow,right+1)))accessColumn=right;
        }
    }
    static bool Road(GridCell cell)=>cell!=null&&(TrafficRoadNetwork.IsNpcRoad(cell.baseCellType)||cell.IsBlocked());
    public bool HasPaving=>true;
    public bool IsAccess(int row,int column)=>accessColumn>=0&&row==plazaRow&&column==accessColumn;
    public bool InnerBuilding(int row,int column)=>accessColumn>=0&&Mathf.Abs(row-plazaRow)==1
        &&row>minRow&&row<maxRow&&column>minColumn&&column<maxColumn;
    public bool WalkSegment(int row,int column,out float left,out float right)
    {
        left=-.5f;right=.5f;
        int first=accessColumn==minColumn?minColumn:minColumn+1,last=accessColumn==maxColumn?maxColumn:maxColumn-1;
        if(accessColumn<0||row!=plazaRow||column<first||column>last)return false;
        if(column==first&&first!=accessColumn)left=0;
        if(column==last&&last!=accessColumn)right=0;
        return true;
    }
    public int PlazaKind(int row,int column,int avenue,int center)
    {
        if(accessColumn<0||row!=plazaRow||column!=plazaColumn)return -1;
        if(district==District.Logistics)return 2;
        // Uma praça central; bicicletário apenas na região comercial. Demais pátios usam bancos e árvore.
        if(minColumn>center&&minColumn<=center+6&&minRow>avenue&&minRow<=avenue+4)return 5;
        return district==District.Commercial?4:0;
    }
}
