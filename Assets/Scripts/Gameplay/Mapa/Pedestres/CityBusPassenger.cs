using UnityEngine;

public enum CityPassengerState { WaitingInQueue,MovingToBus,Boarding,OnBoard,ReturningToQueue }

// Logical passenger: rendering and bus lifetime never own its position.
public sealed class CityBusPassenger
{
    public CityPassengerState State {get;private set;}=CityPassengerState.WaitingInQueue;
    public Vector2 Position {get;private set;}
    public Vector2 Queue {get;}
    public Vector2 Door {get;private set;}
    public Vector2 Alignment {get;private set;}
    public Vector2 Heading {get;private set;}=Vector2.down;
    public float Alpha {get;private set;}=1;
    public float Transition {get;private set;}
    public bool Walking {get;private set;}
    public float ReplenishAt {get;private set;}
    int stage;bool returnViaAlignment;
    public bool Occupies=>State!=CityPassengerState.OnBoard&&Alpha>.01f;
    public CityBusPassenger(Vector2 queue){Queue=Position=queue;}
    public bool Begin(Vector2 door,Vector2 curb)
    {
        if(State!=CityPassengerState.WaitingInQueue||Alpha<.99f)return false;
        Door=door;Alignment=door+curb*Vector2.Dot(Queue-door,curb);stage=0;Transition=0;State=CityPassengerState.MovingToBus;return true;
    }
    public void Cancel()
    {
        if(State!=CityPassengerState.MovingToBus&&State!=CityPassengerState.Boarding)return;
        returnViaAlignment=stage>0||State==CityPassengerState.Boarding;
        State=CityPassengerState.ReturningToQueue;Transition=0;Walking=false;Alpha=Mathf.Max(.05f,Alpha);
    }
    Vector2 Target=>State==CityPassengerState.ReturningToQueue?(returnViaAlignment?Alignment:Queue):stage==0?Alignment:Door;
    public Vector2 NextPosition(float dt,float speed)
        =>State==CityPassengerState.MovingToBus||State==CityPassengerState.ReturningToQueue?Vector2.MoveTowards(Position,Target,speed*dt):Position;
    public void Advance(float dt,float speed,float transitionSeconds,bool blocked,float tolerance)
    {
        Walking=false;
        if(State==CityPassengerState.OnBoard)return;
        if(State==CityPassengerState.Boarding){Transition+=dt;Alpha=1-Mathf.Clamp01(Transition/Mathf.Max(.05f,transitionSeconds));return;}
        Alpha=Mathf.MoveTowards(Alpha,1,dt*6);
        if(State==CityPassengerState.WaitingInQueue||blocked)return;
        Vector2 before=Position;Position=NextPosition(dt,speed);var movement=Position-before;
        Walking=movement.sqrMagnitude>.000001f;if(Walking)Heading=movement.normalized;
        if(Vector2.Distance(Position,Target)>tolerance)return;
        Position=Target;
        if(State==CityPassengerState.ReturningToQueue)
        {if(returnViaAlignment)returnViaAlignment=false;else State=CityPassengerState.WaitingInQueue;}
        else if(stage==0)stage=1;
        else{State=CityPassengerState.Boarding;Transition=0;}
    }
    public bool Ready(float duration)=>State==CityPassengerState.Boarding&&Transition>=Mathf.Max(.05f,duration);
    public void Commit(float replenishAt)
    {if(State!=CityPassengerState.Boarding)return;State=CityPassengerState.OnBoard;Alpha=0;Walking=false;ReplenishAt=replenishAt;}
    public void Replenish(float clock)
    {
        if(State!=CityPassengerState.OnBoard||clock<ReplenishAt)return;
        // A new waiting passenger replaces an already boarded, invisible actor.
        Position=Queue;Alpha=0;State=CityPassengerState.WaitingInQueue;Transition=0;stage=0;
    }
}
