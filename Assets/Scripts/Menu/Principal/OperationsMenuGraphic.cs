using UnityEngine;using UnityEngine.UI;
public sealed class OperationsMenuGraphic : Image {
    public enum Kind { Background, Streets, Lock, Check, Pin, PhaseConcept }
 public Kind kind;public int phase;
 public Sprite illustration;

 void LateUpdate(){
if(kind==Kind.Check||kind==Kind.Lock||kind==Kind.Pin){
var colored=CenterIcon.GetColoredArtwork(kind==Kind.Pin?CenterIcon.Kind.Pin:kind==Kind.Lock?CenterIcon.Kind.Lock:CenterIcon.Kind.Check);
if(colored!=null&&CenterIcon.ColoredMaterial!=null){sprite=colored;material=CenterIcon.ColoredMaterial;preserveAspect=true;raycastTarget=false;return;}
var selected=CenterIcon.GetArtwork(kind==Kind.Pin?"Pin":kind==Kind.Lock?"Lock":"Check");
if(CenterIcon.MonochromeMaterial!=null&&material!=CenterIcon.MonochromeMaterial)material=CenterIcon.MonochromeMaterial;
if(sprite!=selected)sprite=selected;preserveAspect=true;raycastTarget=false;return;
}
int n=kind==Kind.PhaseConcept||kind==Kind.Streets?Mathf.Clamp(phase,1,5):1;
if(kind==Kind.Streets)n=n==2||n==5?2:1;
var art=kind==Kind.PhaseConcept&&illustration!=null?illustration:SpriteArt.Get("operations-"+(int)kind+"-"+n);if(sprite!=art)sprite=art;raycastTarget=false;}
}
