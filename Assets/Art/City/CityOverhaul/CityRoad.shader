Shader "UrbanLink/UI/Illustrated Road" {
    Properties {
        [PerRendererData] _MainTex("Sprite",2D)="white"{}
        _Color("Tint",Color)=(1,1,1,1)
        _TerrainTex("Terrain atlas",2D)="white"{}
        _GardenGrassTex("Garden grass",2D)="white"{}
        _Edges("Connections NESW",Vector)=(1,1,1,1)
        _Junction("Junction",Float)=0
        _Wetness("Rain",Float)=0
        _SidewalkMask("Continuous sidewalk",Float)=0
        _LotPaving("Shared lot pavement",Float)=0
        _MaskRepeat("Pavement repeat",Vector)=(1,1,0,0)
        _StencilComp("Stencil Comparison",Float)=8
        _Stencil("Stencil ID",Float)=0
        _StencilOp("Stencil Operation",Float)=0
        _StencilWriteMask("Stencil Write Mask",Float)=255
        _StencilReadMask("Stencil Read Mask",Float)=255
        _ColorMask("Color Mask",Float)=15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip("Use Alpha Clip",Float)=0
    }
    SubShader {
        Tags {"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True"}
        Stencil {Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]}
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass { CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma target 2.0
        #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
        #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
        #include "UnityCG.cginc"
        #include "UnityUI.cginc"
        struct appdata {float4 vertex:POSITION;fixed4 color:COLOR;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
        struct v2f {float4 vertex:SV_POSITION;fixed4 color:COLOR;float2 uv:TEXCOORD0;float4 world:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
        sampler2D _MainTex,_TerrainTex,_GardenGrassTex;fixed4 _Color,_TextureSampleAdd;float4 _ClipRect,_Edges;float _Junction,_Wetness,_SidewalkMask,_LotPaving;float4 _MaskRepeat,_MainTex_TexelSize;
        v2f vert(appdata v){v2f o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.world=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color*_Color;return o;}
        fixed4 frag(v2f i):SV_Target {
            if(_LotPaving>.5)
            {
                fixed4 floor=fixed4(tex2D(_TerrainTex,float2(.005,.005)+frac(i.uv)*.485).rgb,1)*i.color;
                #ifdef UNITY_UI_CLIP_RECT
                floor.a*=UnityGet2DClipping(i.world.xy,_ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(floor.a-.001);
                #endif
                return floor;
            }
            fixed4 c=tex2D(_MainTex,i.uv)+_TextureSampleAdd;
            if(_SidewalkMask>.5)
            {
                fixed3 paving=tex2D(_TerrainTex,float2(.005,.005)+frac(i.uv*_MaskRepeat.xy)*.485).rgb;
                float2 pixel=_MainTex_TexelSize.xy*.65;
                float roadNeighbour=max(max(tex2D(_MainTex,i.uv+float2(pixel.x,0)).r,tex2D(_MainTex,i.uv-float2(pixel.x,0)).r),
                    max(tex2D(_MainTex,i.uv+float2(0,pixel.y)).r,tex2D(_MainTex,i.uv-float2(0,pixel.y)).r));
                float gardenRim=(1-smoothstep(.43,.60,c.g))*c.a*(1-c.b);
                float gardenSide=(1-saturate(roadNeighbour*3))*(1-c.r)*(1-c.b);
                float2 groundUV=i.uv*_MaskRepeat.xy;
                fixed3 grass=tex2D(_GardenGrassTex,frac(groundUV)).rgb;
                float blades=.5+.5*sin(groundUV.x*173+sin(groundUV.y*91))*sin(groundUV.y*137);
                float softGardenEdge=(1-smoothstep(.50,.60,c.g))*gardenSide;
                paving=lerp(paving,grass,softGardenEdge*(.28+.28*blades));
                float streetRim=saturate((roadNeighbour-c.r)*2);
                float rim=max(gardenRim,streetRim);
                paving*=lerp(1,.94,rim);
                float innerHighlight=smoothstep(.59,.61,c.g)*(1-smoothstep(.61,.64,c.g));
                paving=lerp(paving,paving*1.06,innerHighlight);
                fixed4 sidewalk=fixed4(paving,c.a*(1-smoothstep(.44,.76,c.r)))*i.color;
                #ifdef UNITY_UI_CLIP_RECT
                sidewalk.a*=UnityGet2DClipping(i.world.xy,_ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(sidewalk.a-.001);
                #endif
                return sidewalk;
            }
            // O asfalto usa a textura limpa em toda a célula. Marcas viárias e
            // calçadas são camadas próprias: nenhum traço antigo vaza nas junções.
            float2 local=frac(i.uv*2.0);
            fixed3 asphalt=tex2D(_TerrainTex,float2(.505,.505)+local*.485).rgb;
            asphalt*=lerp(1,.72,_Wetness);
            c=fixed4(asphalt,1)*i.color;
            #ifdef UNITY_UI_CLIP_RECT
            c.a*=UnityGet2DClipping(i.world.xy,_ClipRect);
            #endif
            #ifdef UNITY_UI_ALPHACLIP
            clip(c.a-.001);
            #endif
            return c;
        }
        ENDCG }
    }
}










