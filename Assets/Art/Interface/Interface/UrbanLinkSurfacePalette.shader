Shader "UrbanLink/UI/Official Surface Palette"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite Texture",2D)="white"{}
        _Color("Tint",Color)=(1,1,1,1)
        _UseOriginalColor("Preserve mesh colors",Float)=0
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
            #pragma target 3.0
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
            sampler2D _MainTex;fixed4 _Color,_TextureSampleAdd;float4 _ClipRect;
            float _UseOriginalColor;
            float routeSegment(float2 p,float2 a,float2 b)
            {
                float2 ab=b-a;float t=saturate(dot(p-a,ab)/max(dot(ab,ab),.001));
                return length(p-a-ab*t);
            }
            float3 urbanBackground(float3 ink,float2 uv,float2 size)
            {
                if(size.x<1||size.y<1)return ink;
                float2 p=uv*size;
                float aa=max(.65,length(fwidth(p))*.5);
                float purple=smoothstep(.002,.03,ink.b-ink.g);
                float2 cell=abs(frac(p/72)-.5)*72;
                float grid=1-smoothstep(.35,.35+aa,min(cell.x,cell.y));
                float right=smoothstep(.42,.96,uv.x);
                float large=smoothstep(200,350,size.y)*smoothstep(320,500,size.x);
                // Discreet street grid, with an illustrated route near the right edge.
                float2 q=p-float2(size.x-112,size.y*.45);
                float d=min(routeSegment(q,float2(-48,-64),float2(-48,0)),routeSegment(q,float2(-48,0),float2(32,0)));
                d=min(d,routeSegment(q,float2(32,0),float2(32,72)));
                float route=1-smoothstep(1.1,1.1+aa,d);
                float nodes=max(1-smoothstep(3,3+aa,abs(length(q-float2(-48,-64))-6)),1-smoothstep(3,3+aa,abs(length(q-float2(32,72))-6)));
                float detail=(grid*.012+max(route,nodes)*.045)*right*large;
                float small=1-large;
                float corner=1-smoothstep(.7,.7+aa,abs((size.x-p.x)*.65-p.y-14));
                detail+=corner*.028*right*small;
                float grain=0;
                float sheen=pow(saturate(1-abs(uv.y-.85)),5)*.035;
                float topEdge=(1-smoothstep(0,1.8,size.y-p.y))*.055;
                float bottomShade=(1-smoothstep(0,4,p.y))*.035;
                float3 darkInk=ink*(.82+.16*uv.y)+float3(.035,.025,.07)*(sheen*9);
                darkInk+=float3(.62,.68,1)*detail+grain+topEdge-bottomShade;
                // Bright primary actions keep their green fill and dark readable icons.
                float3 brightInk=ink*(.96+.04*uv.y)+grain+topEdge*.5-bottomShade*.5;
                return saturate(lerp(brightInk,darkInk,purple));
            }
            v2f vert(appdata v)
            {
                v2f o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;
                o.color=v.color*_Color;o.source=v.source;o.target=v.target;return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                fixed4 pixel = tex2D(_MainTex,i.uv) + _TextureSampleAdd;
                float3 source = pixel.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                source = LinearToGammaSpace(source);
                #endif
                float3 ink;
                if (source.g > source.r * 1.1 && source.r > source.b * 1.25)
                    ink = float3(178,217,37) / 255;
                else if (min(source.r,min(source.g,source.b)) > .58)
                    ink = float3(254,249,240) / 255;
                else if (max(source.r,max(source.g,source.b)) > .24)
                    ink = float3(50,15,143) / 255;
                else
                    ink = float3(41,17,140) / 255;
                #ifndef UNITY_COLORSPACE_GAMMA
                ink = GammaToLinearSpace(ink);
                #endif
                float tintChroma = max(i.color.r,max(i.color.g,i.color.b)) - min(i.color.r,min(i.color.g,i.color.b));
                fixed4 color = fixed4(tintChroma > .005 ? i.color.rgb : ink, pixel.a * i.color.a);
                if(_UseOriginalColor>.5)color=fixed4(i.color.rgb,pixel.a*i.color.a);
                color.rgb=urbanBackground(color.rgb,i.source.xy,i.target.xy);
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
