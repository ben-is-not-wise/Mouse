// Experimental flat moonlight rim (style board). Overlay: put on a second Sprite Renderer
// (same sprite) sorted just above the building, so it works whatever material the building uses.
// Lights the 1-2 texel edge of the sprite that faces the moon. Width and opacity step down
// with distance from the moon, in hard bands. Moon position comes from MoonRimSource (global _MoonRimPos).
Shader "Mouse/MoonRim"
{
    Properties
    {
        [MainTexture] _MainTex ("Sprite", 2D) = "white" {}
        _RimColor ("Rim Colour (alpha = opacity)", Color) = (0.8,0.33,0.35,1)
        _NearDist ("Near distance (world units): full opacity", Float) = 6
        _FarDist ("Far distance (world units): faded, none beyond", Float) = 14
        [IntRange] _NearWidth ("Near band width (px)", Range(1,2)) = 1
        _FarFade ("Far band opacity multiplier", Range(0,1)) = 0.6
        _HotColor ("Hotspot Colour", Color) = (1,0.85,0.85,1)
        _HotLen ("Hotspot half-length (world units)", Float) = 3
        _MidLen ("Mid band half-length (world units)", Float) = 10
        _TailFade ("Tail opacity beyond mid band", Range(0,1)) = 0.35
        _FacingThreshold ("Facing threshold", Range(0,1)) = 0.3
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
            half4 _RimColor, _HotColor;
            float _HotLen, _MidLen; half _TailFade; float _NearWidth;
            float _NearDist, _FarDist;
            half _FarFade, _FacingThreshold;
        CBUFFER_END
        half4 _RendererColor;
        float4 _MoonRimPos;   // xy = moon world position, set by MoonRimSource

        struct Attributes { float3 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings  { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float2 posWS : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

        Varyings vert (Attributes v)
        {
            Varyings o;
            UNITY_SETUP_INSTANCE_ID(v);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            o.posWS = TransformObjectToWorld(v.positionOS).xy;
            o.positionCS = TransformWorldToHClip(float3(o.posWS, 0));
            o.uv = TRANSFORM_TEX(v.uv, _MainTex);
            o.color = v.color * _RendererColor;
            return o;
        }

        // Outside the texture counts as empty, so sprites whose shape fills the whole texture still get edges.
        half A(float2 uv)
        {
            if (any(uv < 0) || any(uv > 1)) return 0;
            return SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0).a;
        }

        half4 frag (Varyings i) : SV_Target
        {
            float2 texel = _MainTex_TexelSize.xy;
            float2 uv = (floor(i.uv / texel) + 0.5) * texel;   // stay on the pixel grid
            if (A(uv) < 0.5) discard;

            float2 toMoon = _MoonRimPos.xy - i.posWS;
            float dist = length(toMoon);
            if (dist > _FarDist) discard;
            float2 dir = toMoon / max(dist, 1e-4);

            float width = dist <= _NearDist ? _NearWidth : 1;
            half alpha = dist <= _NearDist ? 1 : _FarFade;

            // Edge facing the moon: an empty texel within `width` steps along the moon-facing axes.
            bool litTop = false, litSide = false;
            [unroll] for (int s = 1; s <= 2; s++)
            {
                if (s > width) break;
                if (abs(dir.x) > _FacingThreshold && A(uv + float2(sign(dir.x) * s, 0) * texel) < 0.5) litSide = true;
                if (abs(dir.y) > _FacingThreshold && A(uv + float2(0, sign(dir.y) * s) * texel) < 0.5) litTop = true;
            }
            if (!litTop && !litSide) discard;

            // Specular hotspot: brightest where the edge lines up with the moon, stepping down along the edge.
            float along = litTop ? abs(toMoon.x) : abs(toMoon.y);
            half3 col = _RimColor.rgb;
            if (along <= _HotLen) col = _HotColor.rgb;
            else if (along > _MidLen) alpha *= _TailFade;
            return half4(col * i.color.rgb, _RimColor.a * alpha * i.color.a);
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
