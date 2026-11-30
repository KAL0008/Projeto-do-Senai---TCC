using UnityEngine;using UnityEngine.UI;
public sealed class LoadingCityGraphic : Image {
 public enum Layer { Skyline,Buildings,Details,Street,Clouds } [SerializeField] Layer layer;
 void LateUpdate(){var art=SpriteArt.Get("loading-city-"+(int)layer);if(sprite!=art)sprite=art;raycastTarget=false;}
}
