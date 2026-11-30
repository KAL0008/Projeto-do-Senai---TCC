Shader "UrbanLink/UI/Monochrome Icon"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite Texture",2D)="white"{}
        _Color("Tint",Color)=(1,1,1,1)
        _PreserveArtwork("Preserve illustration colors",Float)=0
        _ContrastEdges("Context contrast edge",Float)=0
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
            sampler2D _MainTex;fixed4 _Color,_TextureSampleAdd;float4 _ClipRect;float _PreserveArtwork,_ContrastEdges;
            v2f vert(appdata v)
            {
                v2f o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;
                o.color=v.color*_Color;o.source=v.source;o.target=v.target;return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                // The authored sprite supplies the silhouette; UI tint supplies one color.
                fixed4 sampleColor=tex2D(_MainTex,i.uv)+_TextureSampleAdd;
                fixed4 color=fixed4(lerp(i.color.rgb,sampleColor.rgb,step(.5,_PreserveArtwork)),i.color.a*sampleColor.a);
                if(_ContrastEdges>.5)
                {
                    float2 pixel=fwidth(i.uv)*1.2;
                    float around=min(min(tex2D(_MainTex,i.uv+float2(pixel.x,0)).a,tex2D(_MainTex,i.uv-float2(pixel.x,0)).a),
                        min(tex2D(_MainTex,i.uv+float2(0,pixel.y)).a,tex2D(_MainTex,i.uv-float2(0,pixel.y)).a));
                    float edge=saturate((sampleColor.a-around)*2);
                    color.rgb=lerp(color.rgb,fixed3(.043,.031,.067),edge);
                }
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
