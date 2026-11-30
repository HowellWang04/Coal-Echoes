// The hint row's completion mark: a pencil scribble that draws itself in as _Progress goes from 0 to 1.
// The sprite's alpha is the scribble and its red channel the moment the pencil reaches each pixel
// (HintBox_Scribble.png, made by ArtSource/HintPopup/build_scribble_mark.py), so the texture must be imported
// without sRGB. Colour comes from the Image colour only. Otherwise it renders like UI/Default.
Shader "Coal Echoes/UI/Hint Mark Scribble"
{
    Properties
    {
        [PerRendererData] _MainTex ("Scribble (A) and Stroke Order (R)", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Progress ("Progress", Range(0, 1)) = 1
        _EdgeSoftness ("Pencil Tip Softness", Range(0.001, 0.1)) = 0.01

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                half4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
            };

            sampler2D _MainTex;
            half4 _Color;
            float4 _ClipRect;
            float _Progress;
            float _EdgeSoftness;
            int _UIVertexColorAlwaysGammaSpace;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                if (_UIVertexColorAlwaysGammaSpace && !IsGammaSpace())
                    v.color.rgb = UIGammaToLinear(v.color.rgb);
                o.color = v.color * _Color;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half4 scribble = tex2D(_MainTex, i.texcoord);
                // A pixel shows once the pencil has passed it, fading in over a short stretch behind the tip.
                half drawn = saturate((_Progress * (1 + _EdgeSoftness) - scribble.r) / _EdgeSoftness);
                half4 color = i.color;
                color.a *= scribble.a * drawn;

                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif

                color.rgb *= color.a;
                return color;
            }
            ENDCG
        }
    }
}
