Shader "UrbanLink/UI/Lot Ground Palette"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite Texture",2D)="white"{}
        _Color("Tint",Color)=(1,1,1,1)
        _PavementTex("Pavement",2D)="white"{}
        _EntranceUV("Entrance UV",Vector)=(0,0,1,1)
        _PavementUV("Pavement UV",Vector)=(0,0,1,1)
        _EntranceTurn("Entrance direction",Float)=0
        _BlendEntrance("Blend entrance",Float)=0
        _StencilComp("Stencil Comparison",Float)=8
        _Stencil("Stencil ID",Float)=0
        _StencilOp("Stencil Operation",Float)=0
        _StencilWriteMask("Stencil Write Mask",Float)=255
        _StencilReadMask("Stencil Read Mask",Float)=255
        _ColorMask("Color Mask",Float)=15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip("Use Alpha Clip",Float)=0
    }
    SubShader
    {
        Tags{"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True"}
        Stencil{Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]}
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct appdata
            {
                float4 vertex:POSITION;fixed4 color:COLOR;float2 uv:TEXCOORD0;
                float4 source:TEXCOORD1;float4 target:TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 vertex:SV_POSITION;fixed4 color:COLOR;float2 uv:TEXCOORD0;
                float4 world:TEXCOORD1;float4 source:TEXCOORD2;float4 target:TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            sampler2D _MainTex, _PavementTex; float4 _EntranceUV, _PavementUV; float _EntranceTurn, _BlendEntrance;fixed4 _Color,_TextureSampleAdd;float4 _ClipRect;
            v2f vert(appdata v)
            {
                v2f o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;
                o.color=v.color*_Color;o.source=v.source;o.target=v.target;return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                fixed4 color=tex2D(_MainTex,i.uv)+_TextureSampleAdd;
                float3 key=color.rgb,source=i.source.rgb,target=i.target.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                key=LinearToGammaSpace(key);
                source=GammaToLinearSpace(source);target=GammaToLinearSpace(target);
                #endif
                float3 delta=abs(key-i.source.rgb);
                float distance=max(delta.r,max(delta.g,delta.b));
                float mask=(1-smoothstep(i.source.w*.55,max(.001,i.source.w),distance))*step(.001,i.source.w);
                float shade=clamp(dot(color.rgb,float3(.299,.587,.114))/max(.01,dot(source,float3(.299,.587,.114))),.45,1.4);
                color.rgb=lerp(color.rgb,target*shade,mask);
                float2 local=(i.uv-_EntranceUV.xy)/max(_EntranceUV.zw,float2(.0001,.0001));
                float front=local.y;
                if(_EntranceTurn>.5)front=1-local.x;
                if(_EntranceTurn>1.5)front=1-local.y;
                if(_EntranceTurn>2.5)front=local.x;
                float pavingColor=step(key.g-.035,key.r)*step(key.b-.035,key.g)*smoothstep(.28,.55,min(key.r,min(key.g,key.b)));
                float transition=(1-smoothstep(.025,.33,front))*_BlendEntrance*pavingColor;
                fixed3 pavement=tex2D(_PavementTex,_PavementUV.xy+frac(local*2.1)*_PavementUV.zw).rgb;
                color.rgb=lerp(color.rgb,pavement,transition);
                // Blend only landscaping at the perimeter; keep roofs and walls crisp.
                float greenery=smoothstep(-.025,.075,key.g-max(key.r,key.b));
                float2 corner=abs(local-.5)-float2(.405,.405);
                float roundedDistance=length(max(corner,0))+min(max(corner.x,corner.y),0)-.095;
                float roundedFade=1-smoothstep(-.025,.005,roundedDistance);
                float edge=min(min(local.x,1-local.x),min(local.y,1-local.y));
                float irregularity=.008*sin(local.x*113+local.y*57)*sin(local.y*91-local.x*39);
                float grassFade=smoothstep(.012,.20,edge+irregularity)*roundedFade;
                float2 blurStep=_EntranceUV.zw*.026;
                float nearbyAlpha=(tex2D(_MainTex,i.uv+float2(blurStep.x,0)).a+
                    tex2D(_MainTex,i.uv-float2(blurStep.x,0)).a+
                    tex2D(_MainTex,i.uv+float2(0,blurStep.y)).a+
                    tex2D(_MainTex,i.uv-float2(0,blurStep.y)).a)*.25;
                float softenedAlpha=min(color.a,smoothstep(.16,.96,nearbyAlpha));
                float frontage=1-smoothstep(.20,.40,front);
                float perimeter=1-smoothstep(.07,.18,edge);
                float landscape=_BlendEntrance*saturate(max(greenery,max(frontage,perimeter*.65)));
                float gardenFade=lerp(1,grassFade,greenery);
                color.a=lerp(color.a,softenedAlpha*gardenFade,landscape);
                // Remove the dark cutout fringe only along the exposed ground silhouette.
                float darkFringe=(1-smoothstep(.22,.43,max(key.r,max(key.g,key.b))))*(1-nearbyAlpha);
                color.a*=1-darkFringe*landscape*.9;
                color*=i.color;
                #ifdef UNITY_UI_CLIP_RECT
                color.a*=UnityGet2DClipping(i.world.xy,_ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a-.001);
                #endif
                return color;
            }
            ENDCG
        }
    }
}





