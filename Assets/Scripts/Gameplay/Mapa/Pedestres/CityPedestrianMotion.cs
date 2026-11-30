using UnityEngine;

// Presentation snapshots never write back to navigation or collisions.
public sealed class CityPedestrianMotion
{
    public Vector2 Previous {get;private set;}
    public Vector2 Current {get;private set;}
    public Vector2 Direction {get;private set;}=Vector2.down;
    public bool Walking {get;private set;}
    public int Transitions {get;private set;}
    public float Speed {get;private set;}
    public bool Initialized {get;private set;}
    float stopTime,startTime,directionTime,previousCycle,cycle,idleClock;
    Vector2 pendingDirection;
    public void Reset(Vector2 position,Vector2 direction)
    {
        Previous=Current=position;Direction=Cardinal(direction);pendingDirection=Direction;
        Walking=false;stopTime=startTime=directionTime=previousCycle=cycle=idleClock=Speed=0;Initialized=true;
    }
    public void Observe(Vector2 position,Vector2 heading,float dt,float cellSize,bool waiting)
    {
        if(!Initialized)Reset(position,heading);
        Previous=Current;Current=position;previousCycle=cycle;
        float distance=Vector2.Distance(Current,Previous);Speed=distance/Mathf.Max(.00001f,dt*cellSize);
        bool wasWalking=Walking;
        if(Speed>.025f){startTime+=dt;stopTime=0;if(startTime>=.04f)Walking=true;}
        else if(Speed<.01f){stopTime+=dt;startTime=0;if(stopTime>=(waiting?.10f:.16f))Walking=false;}
        if(wasWalking!=Walking)Transitions++;
        // Eight frames at 10 fps correspond to .184 cells per stride at nominal speed.
        cycle+=distance/Mathf.Max(.00001f,cellSize*.23f);idleClock+=dt;
        if(distance>.00001f)
        {
            Vector2 facing=Cardinal(heading);
            if(facing!=pendingDirection){pendingDirection=facing;directionTime=0;}
            directionTime+=dt;if(directionTime>=.09f)Direction=pendingDirection;
        }
    }
    public Vector2 RenderPosition(float blend)=>Vector2.Lerp(Previous,Current,Mathf.Clamp01(blend));
    public float AnimationClock(float blend)=>Walking?Mathf.Lerp(previousCycle,cycle,Mathf.Clamp01(blend)):idleClock;
    static Vector2 Cardinal(Vector2 v)=>Mathf.Abs(v.x)>Mathf.Abs(v.y)?(v.x<0?Vector2.left:Vector2.right):(v.y>0?Vector2.up:Vector2.down);
}
