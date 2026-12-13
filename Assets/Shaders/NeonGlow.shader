// Soft coloured halo for neon signs. Put on a second Sprite Renderer (same sprite) sorted behind the tube.
// Blurs the sprite's alpha outward and outputs sprite colour * vertex colour * GlowColor * Intensity.
// The sprite needs transparent padding around it and Mesh Type = Full Rect, or the halo gets clipped.
Shader "Mouse/NeonGlow"
{
    Properties
    {
        [MainTexture] _MainTex ("Sprite", 2D) = "white" {}
        [HDR] _GlowColor ("Glow Tint (HDR)", Color) = (1,1,1,1)
        _Intensity ("Intensity", Range(0, 10)) = 1.5
        _Radius ("Blur Radius (texels)", Range(0, 32)) = 6
        _Falloff ("Falloff", Range(0.25, 4)) = 1.5
        [Toggle] _UseSpriteRGB ("Use Sprite Texture Colour", Float) = 0
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True" }
        Blend One One   // additive halo
        Cull Off
        ZWrite Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        float4 _MainTex_TexelSize;
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            half4 _GlowColor;
            half _Intensity, _Radius, _Falloff, _UseSpriteRGB;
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

        #define RINGS 4
        #define TAPS 12

        half4 frag (Varyings i) : SV_Target
        {
            float2 texel = _MainTex_TexelSize.xy;
            half4 centre = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
            half a = centre.a;
            half3 rgb = centre.rgb * centre.a;
            half wsum = 1;
            [unroll] for (int r = 1; r <= RINGS; r++)
            {
                float rad = _Radius * r / RINGS;
                half w = pow(1.0 - (r - 0.5) / RINGS, _Falloff);
                [unroll] for (int t = 0; t < TAPS; t++)
                {
                    float ang = (t + r * 0.5) * (6.2831853 / TAPS);
                    float2 uv = i.uv + float2(cos(ang), sin(ang)) * rad * texel;
                    half4 s = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                    a += s.a * w;
                    rgb += s.rgb * s.a * w;
                    wsum += w;
                }
            }
            a /= wsum;
            half3 baseCol = _UseSpriteRGB > 0.5 ? rgb / max(a * wsum, 1e-4) : half3(1,1,1);
            half3 col = baseCol * i.color.rgb * _GlowColor.rgb * _Intensity * a * i.color.a;
            return half4(col, 0);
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
