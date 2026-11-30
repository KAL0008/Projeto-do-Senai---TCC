using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
// Imported sprite states and a small image badge share the same simulation clock.
public sealed class TrafficSignalVisuals {
sealed class Head {public int node;public Vector2 approach;public Image post;public TrafficSignalDirection arrow;}
readonly GridManager grid;readonly List<Head> heads=new List<Head>();
TrafficRoadNetwork network;CityPeopleLayer depthLayer;Sprite[] states;
public TrafficSignalVisuals(GridManager owner){grid=owner;}
Image Image(string name,Transform parent,Vector2 position,Vector2 size,Sprite sprite){
var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));go.layer=5;go.transform.SetParent(parent,false);
var image=go.GetComponent<Image>();image.sprite=sprite;image.preserveAspect=true;image.raycastTarget=false;
var r=image.rectTransform;r.anchorMin=r.anchorMax=Vector2.one*.5f;r.anchoredPosition=position;r.sizeDelta=size;return image;
}
void Build(TrafficRoadNetwork next){
network=next;
depthLayer=grid.GetComponent<CityPeopleLayer>()??grid.gameObject.AddComponent<CityPeopleLayer>();
foreach(var head in heads){depthLayer.Remove(head.post);depthLayer.RemoveRoadMark(head.arrow);}
heads.Clear();
var sprites=Resources.LoadAll<Sprite>("Icons/TrafficSignals");states=new Sprite[3];foreach(var sprite in sprites){if(sprite.name=="Red")states[0]=sprite;else if(sprite.name=="Amber")states[1]=sprite;else if(sprite.name=="Green")states[2]=sprite;}
float size=next.CellSize;
foreach(var node in next.Nodes){if(!node.IsIntersection)continue;
foreach(int neighbor in node.Neighbours){var approach=(node.Position-next.Nodes[neighbor].Position).normalized;
Vector2 position=PedestrianNetwork.SignalFoot(node.Position,approach,size);
var post=Image("Semaforo_"+node.Row+"_"+node.Column+"_"+neighbor,grid.gridParent,position,new Vector2(size*.060f,size*.19f),states[0]);post.rectTransform.pivot=new Vector2(.5f,0);
depthLayer.Register(post);
var arrowObject=new GameObject("Sentido da faixa",typeof(RectTransform),typeof(CanvasRenderer),typeof(TrafficSignalDirection));arrowObject.layer=5;
var arrow=arrowObject.GetComponent<TrafficSignalDirection>();arrow.raycastTarget=false;
depthLayer.RegisterRoadMark(arrow);
var rect=arrow.rectTransform;rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;
rect.anchoredPosition=node.Position-approach*size*.88f+TrafficRoadNetwork.RightLane(approach,size);
rect.sizeDelta=new Vector2(size*.13f,size*.20f);rect.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(approach.y,approach.x)*Mathf.Rad2Deg-90);
heads.Add(new Head{node=node.Id,approach=approach,post=post,arrow=arrow});
}}
}
public void KeepAboveVehicles(){if(depthLayer!=null)depthLayer.KeepAbovePaint();}
public void Render(TrafficSimulation sim,TrafficRoadNetwork next){
if(next==null)return;if(network!=next||heads.Count>0&&heads[0].post==null)Build(next);
bool visible=grid.deliveryManager.HasPhaseStarted()&&!grid.deliveryManager.IsPhaseCompleted();
foreach(var head in heads){if(head.post.gameObject.activeSelf!=visible)head.post.gameObject.SetActive(visible);if(head.arrow.gameObject.activeSelf!=visible)head.arrow.gameObject.SetActive(visible);if(!visible)continue;var aspect=sim.SignalAt(head.node,head.approach);var sprite=states[(int)aspect];if(head.post.sprite!=sprite)head.post.sprite=sprite;}
KeepAboveVehicles();
}
}

