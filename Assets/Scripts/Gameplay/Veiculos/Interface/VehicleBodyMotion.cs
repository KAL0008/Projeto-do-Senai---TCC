using UnityEngine;

// Anima somente o desenho. A trajetória, a colisão e a velocidade lógica não mudam.
public sealed class VehicleBodyMotion
{
    float clock,roll,compression,speed;
    public float Angle=>roll;
    public Vector2 Scale=>new Vector2(1+compression*.20f,1-compression);
    public float Bounce {get;private set;}
    public void Reset(){clock=roll=compression=speed=Bounce=0;}
    public void Tick(float targetSpeed,float turn,bool braking,bool twoWheels,float dt,int seed=0,bool reducedEffects=false)
    {
        if(reducedEffects){Reset();return;}
        dt=Mathf.Clamp(dt,0,.05f);if(dt<=0)return;
        float blend=1-Mathf.Exp(-dt*11);
        speed=Mathf.Lerp(speed,Mathf.Max(0,targetSpeed),blend);
        float moving=Mathf.SmoothStep(0,1,Mathf.Clamp01(speed/.18f));
        clock+=dt*(twoWheels?9f:6f);
        float targetRoll=-Mathf.Clamp(turn,-1,1)*(twoWheels?2.3f:.65f)*moving;
        roll=Mathf.Lerp(roll,targetRoll,blend);
        compression=Mathf.Lerp(compression,braking&&speed>.015f?.016f:0,blend);
        Bounce=Mathf.Sin(clock+seed*.73f)*(twoWheels?.0035f:.0013f)*moving;
    }
}
