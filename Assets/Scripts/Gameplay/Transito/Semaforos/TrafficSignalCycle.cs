using UnityEngine;
public enum TrafficSignalAspect { Red, Amber, Green }
// One shared clock: opposing directions agree, perpendicular approaches never share green.
public static class TrafficSignalCycle {
public const float GreenSeconds=6f,AmberSeconds=1.5f,ClearanceSeconds=.9f;
public const float HalfCycle=GreenSeconds+AmberSeconds+ClearanceSeconds;
public static float WaitForGreen(float time,Vector2 approach){
float clock=Mathf.Repeat(time,HalfCycle*2);bool vertical=Mathf.Abs(approach.y)>=Mathf.Abs(approach.x);
float local=vertical?clock:Mathf.Repeat(clock+HalfCycle,HalfCycle*2);
return local<GreenSeconds?0:HalfCycle*2-local;
}
public static TrafficSignalAspect Aspect(float time,Vector2 approach){
float clock=Mathf.Repeat(time,HalfCycle*2);bool vertical=Mathf.Abs(approach.y)>=Mathf.Abs(approach.x);
float local=vertical?clock:Mathf.Repeat(clock+HalfCycle,HalfCycle*2);
return local<GreenSeconds?TrafficSignalAspect.Green:local<GreenSeconds+AmberSeconds?TrafficSignalAspect.Amber:TrafficSignalAspect.Red;
}
}
