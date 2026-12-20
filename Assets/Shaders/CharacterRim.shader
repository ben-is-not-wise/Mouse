// Character sprite with a flat, directional light rim (same idea as Mouse/MoonRim, but drawn
// in the character's own pass). Base sprite is unlit: under the flat look the global light
// is white at 1, so this matches Sprite-Lit. CharacterLitRim sets the per-renderer values:
// _RimOn (0/1), _RimLightPos (world xy of the light), _RimColor.
Shader "Mouse/CharacterRim"
{
    Properties
    {
        [MainTexture] _MainTex ("Sprite", 2D) = "white" {}
        _RimColor ("Rim Colour (alpha = opacity)", Color) = (1,0.95,0.85,1)
        [IntRange] _RimWidth ("Rim width (px)", Range(1,2)) = 1
        _FacingThreshold ("Facing threshold", Range(0,1)) = 0.3
        _RimOn ("Rim on", Float) = 0
        _RimLightPos ("Light world position (xy)", Vector) = (0,0,0,0)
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
            half4 _RimColor;
            float _RimWidth;
            half _FacingThreshold;
            float _RimOn;
            float4 _RimLightPos;
        CBUFFER_END
        half4 _RendererColor;

        struct Attributes { float3 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings  { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float2 posWS : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

        Varyings vert (Attributes v)
        {
            Varyings o;
            UNITY_SETUP_INSTANCE_ID(v);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            float3 ws = TransformObjectToWorld(v.positionOS);
            o.posWS = ws.xy;
            o.positionCS = TransformWorldToHClip(ws);
            o.uv = TRANSFORM_TEX(v.uv, _MainTex);
            o.color = v.color * _RendererColor;
            return o;
        }

        half A(float2 uv)
        {
            if (any(uv < 0) || any(uv > 1)) return 0;
            return SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0).a;
        }

        half4 frag (Varyings i) : SV_Target
        {
            half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
            half4 col = tex * i.color;
            if (col.a <= 0.001) discard;
            if (_RimOn < 0.5) return col;

            float2 texel = _MainTex_TexelSize.xy;
            float2 uv = (floor(i.uv / texel) + 0.5) * texel;
            if (A(uv) < 0.5) return col;

            // Sprites can be flipped (localScale.x < 0): work out the light direction in texture space.
            float2 toLight = _RimLightPos.xy - i.posWS;
            float2 dir = normalize(toLight + 1e-4);
            float flipX = sign(unity_ObjectToWorld._m00); if (flipX == 0) flipX = 1;
            dir.x *= flipX;

            bool lit = false;
            [unroll] for (int s = 1; s <= 2; s++)
            {
                if (s > _RimWidth) break;
                if (abs(dir.x) > _FacingThreshold && A(uv + float2(sign(dir.x) * s, 0) * texel) < 0.5) lit = true;
                if (abs(dir.y) > _FacingThreshold && A(uv + float2(0, sign(dir.y) * s) * texel) < 0.5) lit = true;
            }
            if (!lit) return col;
            col.rgb = lerp(col.rgb, _RimColor.rgb, _RimColor.a);
            return col;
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
