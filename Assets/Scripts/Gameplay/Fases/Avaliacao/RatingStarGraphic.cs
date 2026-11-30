using UnityEngine;using UnityEngine.UI;
public sealed class RatingStarGraphic : Image {
 [SerializeField] bool earned;[SerializeField] Color earnedColor=new Color32(178,217,37,255),pendingColor=new Color32(164,151,188,255);public bool Earned=>earned;
 public void Configure(bool value,Color filled,Color outline){earned=value;earnedColor=filled;pendingColor=outline;Refresh();}
 void LateUpdate()=>Refresh();void Refresh(){var t=UrbanVisualTheme.Current;if(t!=null)sprite=earned?t.starEarned:t.starPending;color=earned?earnedColor:pendingColor;preserveAspect=true;raycastTarget=false;}
}
