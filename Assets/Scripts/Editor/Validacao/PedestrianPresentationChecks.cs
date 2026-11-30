using System;using System.Collections.Generic;using System.Reflection;using UnityEngine;using UnityEngine.UI;
public static class PedestrianPresentationChecks
{
    public static List<string> RunChecks()
    {
        var results=new List<string>();void Check(bool value,string text){if(!value)throw new Exception(text);results.Add("PASS "+text);}
        var motion=new CityPedestrianMotion();motion.Reset(Vector2.zero,Vector2.right);
        for(int tick=1;tick<=200;tick++)
        {
            motion.Observe(new Vector2(tick*.0115f,0),Vector2.right,.05f,1,false);
            for(int frame=0;frame<3;frame++){Check(motion.Walking,"Caminhada estável entre passos "+tick+"/"+frame);var drawn=motion.RenderPosition(frame/3f);Check(drawn.x>=motion.Previous.x-.00001f&&drawn.x<=motion.Current.x+.00001f,"Interpolação permanece no segmento válido");}
        }
        Check(motion.Transitions==1,"Dez segundos em linha reta têm apenas a transição inicial");
        var replay=new CityPedestrianMotion();replay.Reset(Vector2.zero,Vector2.right);Vector2 logical=Vector2.zero,lastDrawn=logical;bool oldWalking=false;int oldTransitions=0;
        for(int frame=0;frame<2700;frame++)
        {
            if(frame%3==0){logical+=Vector2.right*.0115f;replay.Observe(logical,Vector2.right,.05f,1,false);}
            bool old=(logical-lastDrawn).sqrMagnitude>.000001f;if(old!=oldWalking)oldTransitions++;oldWalking=old;lastDrawn=logical;
        }
        Check(oldTransitions==1800&&replay.Transitions==1,"Replay idêntico de 45 s: regra antiga 1800 trocas, nova 1");
        float cycle=motion.AnimationClock(1);
        motion.Observe(motion.Current,Vector2.right,.05f,1,false);Check(motion.Walking,"Uma troca de waypoint não interrompe a caminhada");
        for(int i=0;i<4;i++)motion.Observe(motion.Current,Vector2.right,.05f,1,true);
        Check(!motion.Walking&&motion.Transitions==2,"Espera real para a caminhada em tempo limitado");
        Vector2 position=motion.Current;
        foreach(var direction in new[]{Vector2.up,Vector2.left,Vector2.down,Vector2.right})
        {
            for(int i=0;i<4;i++){position+=direction*.0115f;motion.Observe(position,direction,.05f,1,false);}
            Check(motion.Direction==direction,"Direção confirmada sem reiniciar o ciclo: "+direction);
            Check(motion.AnimationClock(1)>cycle,"Ciclo avança ao mudar de direção");cycle=motion.AnimationClock(1);
        }
        motion.Reset(new Vector2(100,50),Vector2.up);Check(motion.RenderPosition(.3f)==new Vector2(100,50),"Respawn não interpola desde a posição antiga");
        for(int i=0;i<100;i++)motion.Observe(motion.Current+Vector2.up*.0115f,Vector2.up,.05f,1,false);
        Check(Vector2.Distance(motion.RenderPosition(.5f),motion.Current)<=.01151f,"Retorno à câmera usa apenas o último passo, sem atraso acumulado");
        foreach(int fps in new[]{60,30,15,5})
        {
            var budget=new CitySimulationBudget();var visual=new CityPedestrianMotion();visual.Reset(Vector2.zero,Vector2.right);Vector2 logicalPoint=Vector2.zero;
            for(int frame=0;frame<fps*4;frame++)
            {
                budget.Add(1f/fps);for(int tick=0;tick<8&&budget.Consume(.05f);tick++){logicalPoint+=Vector2.right*.0115f;visual.Observe(logicalPoint,Vector2.right,.05f,1,false);}
                var rendered=visual.RenderPosition((float)budget.PendingSeconds/.05f);
                Check(Vector2.Distance(rendered,logicalPoint)<=.01151f,"Atraso visual limitado a um passo em "+fps+" FPS");
            }
            Check(visual.Transitions==1,"Sem oscilação Walk/Idle em "+fps+" FPS");
        }
        var owner=new GameObject("PeopleDepthCheck",typeof(RectTransform));owner.SetActive(false);
        try
        {
            var grid=owner.AddComponent<GridManager>();grid.gridParent=owner.transform;
            var layer=owner.AddComponent<CityPeopleLayer>();
            Image Add(string name){var obj=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));var image=obj.GetComponent<Image>();layer.Register(image);return image;}
            var high=Add("High");var low=Add("Low");owner.SetActive(true);
            high.rectTransform.anchoredPosition=new Vector2(0,100);low.rectTransform.anchoredPosition=Vector2.zero;
            var sort=typeof(CityPeopleLayer).GetMethod("LateUpdate",BindingFlags.NonPublic|BindingFlags.Instance);sort.Invoke(layer,null);
            Check(low.transform.GetSiblingIndex()>high.transform.GetSiblingIndex(),"Pessoa abaixo na tela aparece à frente");
            high.rectTransform.anchoredPosition=new Vector2(100,0);low.rectTransform.anchoredPosition=new Vector2(-100,0);owner.transform.rotation=Quaternion.Euler(0,0,90);sort.Invoke(layer,null);
            Check(low.transform.GetSiblingIndex()>high.transform.GetSiblingIndex(),"Profundidade considera orientação real do mapa");
        }
        finally{UnityEngine.Object.DestroyImmediate(owner);}
        var actor=new GameObject("PedestrianFramesCheck",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
        try
        {
            var image=actor.GetComponent<Image>();var theme=UrbanVisualTheme.Current;Vector2[] directions={Vector2.down,Vector2.up,Vector2.left,Vector2.right};
            if (CityPedestrianVisual.HasModernCitizens)
            {
                Check(CityPedestrianVisual.StyleCount == 6, "Seis pedestres Modern Citizens");
                var frames = new HashSet<Sprite>();
                Texture atlas = null;
                for (int style = 0; style < 6; style++)
                foreach (var direction in directions)
                for (int frame = 0; frame <= 8; frame++)
                {
                    float frameRate = style >= 3 ? 8 : 12;
                    CityPedestrianVisual.Apply(image, style, direction, frame < 8, frame == 8, (frame + .1f) / frameRate);
                    Check(image.sprite != null && frames.Add(image.sprite), "Quadro distinto por pessoa, direção e estado");
                    atlas ??= image.sprite.texture;
                    Check(image.sprite.texture == atlas, "Textura compartilhada");
                    Check(image.rectTransform.pivot == new Vector2(.5f, 4f / 128f), "Pés ancorados no caminho");
                }
                return results;
            }
            if (CityPedestrianVisual.HasTinyNeighbours)
            {
                var sampleDirections = new[] { Vector2.down, Vector2.left, Vector2.up, Vector2.right };
                for (int style = 0; style < CityPedestrianVisual.StyleCount; style++)
                for (int row = 0; row < sampleDirections.Length; row++)
                for (int column = 0; column < 8; column++)
                {
                    bool walking = column >= 4;
                    float clock = walking ? (column - 4 + .1f) / 8f : (column + .1f) / 3f;
                    CityPedestrianVisual.Apply(image, style, sampleDirections[row], walking, !walking, clock);
                    var sprite = image.sprite;
                    Check(sprite != null && sprite.name.EndsWith($"_{row}_{column}"), "Quadro Tiny Neighbours na direção esperada");
                    Check(image.rectTransform.pivot == new Vector2(.5f, 0f), "Pés ancorados no caminho");
                }
                return results;
            }
            for(int style=0;style<6;style++)for(int state=0;state<3;state++)for(int dir=0;dir<4;dir++)for(int frame=0;frame<8;frame++)
            {
                CityPedestrianVisual.Apply(image,style,directions[dir],state==0,state==2,(frame+.1f)/(state==0?10:4));
                var expected=theme.pedestrianDirectionalFrames[style*96+state*32+dir*8+frame];
                Check(image.sprite==expected,"Quadro reproduzido: "+expected.name);
                Check(Vector2.Distance(Vector2.Scale(image.rectTransform.pivot,expected.rect.size),expected.pivot)<.1f,"Âncora aplicada aos pés: "+expected.name);
            }
        }
        finally{UnityEngine.Object.DestroyImmediate(actor);}
        return results;
    }
}
