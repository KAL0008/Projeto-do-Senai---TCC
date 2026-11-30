using UnityEngine;

// Duas cópias já salvas no Hierarchy formam uma faixa contínua, sem Instantiate.
public sealed class LoadingParallaxLayer : MonoBehaviour
{
    [SerializeField] RectTransform first, second;
    [SerializeField, Min(0)] float speed = 24;
    float offset;
    public void ResetPosition() { offset=0; Place(); }
    void Update()
    {
        if (!Application.isPlaying) return;
        float width=((RectTransform)transform).rect.width;
        if(width<=0) return;
        if(!GamePreferences.ReducedEffects)offset=Mathf.Repeat(offset+speed*Time.unscaledDeltaTime,width);
        Place();
    }
    void Place()
    {
        float width=((RectTransform)transform).rect.width;
        if(first!=null)first.anchoredPosition=new Vector2(-offset,0);
        if(second!=null)second.anchoredPosition=new Vector2(width-offset,0);
    }
}
