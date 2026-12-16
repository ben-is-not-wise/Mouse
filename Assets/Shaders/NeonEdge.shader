// Flat, hard-edged halo for neon signs (style board rule: no smooth glows).
// Same setup as NeonGlow: second Sprite Renderer (same sprite) sorted behind the tube,
// sprite needs transparent padding and Mesh Type = Full Rect.
// Grows the sprite's shape outward by Width texels and fills it with ONE transparent colour.
// Bands > 1 splits the halo into hard steps that fade outward (e.g. 2 = inner + outer ring).
Shader "Mouse/NeonEdge"
{
    Properties
    {
        [MainTexture] _MainTex ("Sprite", 2D) = "white" {}
        _GlowColor ("Glow Colour (alpha = opacity)", Color) = (1,0.2,0.4,0.35)
        _Width ("Width (texels)", Range(1, 8)) = 2
        _Bands ("Bands", Range(1, 3)) = 1
        _BandFade ("Outer band opacity multiplier", Range(0, 1)) = 0.5
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        float4 _MainTex_TexelSize;
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            half4 _GlowColor;
            half _Width, _Bands, _BandFade;
        CBUFFER_END
        half4 _RendererColor;

        struct Attributes { float3 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings  { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

        Varyings vert (Attributes v)
        {
            Varyings o;
            UNITY_SETUP_INSTANCE_ID(v);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            o.positionCS = TransformObjectToHClip(v.positionOS);
            o.uv = TRANSFORM_TEX(v.uv, _MainTex);
            o.color = v.color * _RendererColor;
            return o;
        }

        #define MAXW 8

        half4 frag (Varyings i) : SV_Target
        {
            float2 texel = _MainTex_TexelSize.xy;
            // snap to texel centre so the halo stays on the pixel grid
            float2 uv = (floor(i.uv / texel) + 0.5) * texel;
            float w = round(_Width);
            float bestD = 1e4;
            [loop] for (int y = -MAXW; y <= MAXW; y++)
            [loop] for (int x = -MAXW; x <= MAXW; x++)
            {
                float d = max(abs(x), abs(y));           // square distance keeps edges pixel-crisp
                if (d > w || d >= bestD) continue;
                half a = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv + float2(x, y) * texel, 0).a;
                if (a > 0.5) bestD = d;
            }
            if (bestD > w) discard;

            float bands = round(_Bands);
            float band = bands > 1 ? floor(max(bestD - 1, 0) / max(w / bands, 1)) : 0;  // 0 = inner
            band = min(band, bands - 1);
            half alpha = _GlowColor.a * pow(_BandFade, band) * i.color.a;
            return half4(_GlowColor.rgb * i.color.rgb, alpha);
        }
        ENDHLSL

        Pass { Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            ENDHLSL }
        Pass { Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            ENDHLSL }
    }
}
