using System.Collections;
using Unity.Profiling;
using UnityEngine;

// Duas faixas locais originais; nenhuma conexão de rede durante a partida.
[RequireComponent(typeof(GridManager)),DisallowMultipleComponent]
public sealed class CityAmbience : MonoBehaviour
{
    static CityAmbience instance;
    static readonly ProfilerMarker Marker=new ProfilerMarker("UrbanLink.CityAmbience");
    readonly AudioSource[] sources=new AudioSource[2];
    GridManager grid;CityAmbientLife life;CenterPanelManager center;
    float gain;
    public float AudibleLevel=>sources[0]!=null?sources[0].volume+sources[1].volume:0;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics(){instance=null;}
    void Awake(){instance=this;grid=GetComponent<GridManager>();life=GetComponent<CityAmbientLife>();center=FindAnyObjectByType<CenterPanelManager>();}
    IEnumerator Start()
    {
        string[] names={"UrbanDistant","ParkBirds"};
        for(int i=0;i<2;i++)
        {
            sources[i]=gameObject.AddComponent<AudioSource>();sources[i].loop=true;sources[i].playOnAwake=false;
            sources[i].spatialBlend=0;sources[i].priority=220;sources[i].volume=0;
        }
        for(int i=0;i<2;i++)
        {
            var request=Resources.LoadAsync<AudioClip>("Audio/Ambience/"+names[i]);yield return request;
            sources[i].clip=request.asset as AudioClip;
            if(sources[i].clip!=null&&sources[i].clip.loadState==AudioDataLoadState.Unloaded)sources[i].clip.LoadAudioData();
        }
    }
    public static void RefreshSettings(){if(instance!=null)instance.Mix(0);}
    void Update(){using(Marker.Auto())Mix(Time.unscaledDeltaTime);}
    void Mix(float dt)
    {
        if(sources[0]==null||sources[1]==null)return;
        bool active=grid.HasMap&&!TrainingSession.Active&&grid.deliveryManager!=null&&grid.deliveryManager.HasPhaseStarted()
            &&!grid.deliveryManager.IsPhaseCompleted()&&!GameplayPause.BlocksInput&&!GameOptions.BlocksInput&&Time.timeScale>0
            &&(center==null||center.centerPanel==null||!center.centerPanel.activeInHierarchy)
            &&GameMusic.PlaybackUnlocked&&!GamePreferences.Muted&&GamePreferences.EffectsVolume>0;
        if(!active){StopAll();return;}
        float target=GameAudio.AlertPlaying ? .20f : 1f;
        gain=Mathf.MoveTowards(gain,target,dt*(target<gain?5:1.3f));
        float nature=life!=null?Mathf.Clamp01(life.NatureInView/6f):0;
        bool rain=grid.weatherManager!=null&&grid.weatherManager.IsRaining();
        float volume=GamePreferences.EffectsVolume*gain;
        sources[0].volume=volume*Mathf.Lerp(.16f,.105f,nature);
        sources[1].volume=volume*.20f*nature*(rain?.18f:1);
        for(int i=0;i<2;i++)if(!sources[i].isPlaying&&sources[i].clip!=null&&sources[i].clip.loadState==AudioDataLoadState.Loaded)sources[i].Play();
    }
    void StopAll(){gain=0;foreach(var source in sources)if(source!=null){source.volume=0;if(source.isPlaying)source.Stop();}}
    void OnDisable(){StopAll();}
    void OnDestroy(){if(instance==this)instance=null;}
}
