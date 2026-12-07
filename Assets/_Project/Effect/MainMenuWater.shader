Shader "Eastern Fantasy/UI/Main Menu Water"
{
    Properties
    {
        [PerRendererData] _MainTex("Background", 2D) = "white" {}
        _WaterMask("Water region", 2D) = "black" {}
        _AmplitudePixels("Ripple amplitude in source pixels", Range(0, 4)) = 1.6
        _Speed("Ripple speed", Range(0, 2)) = 0.7
        _PreviewTime("Preview time (-1 for live time)", Float) = -1
        [HideInInspector] _MaskTex("Lighting mask", 2D) = "white" {}
        [HideInInspector] _NormalMap("Normal map", 2D) = "bump" {}
        [HideInInspector] _Color("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
            };
            struct Varyings
            {
                COMMON_2D_LIT_OUTPUTS
                half4 color : COLOR;
            };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"
            TEXTURE2D(_WaterMask);
            SAMPLER(sampler_WaterMask);
            float4 _MainTex_TexelSize;
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _AmplitudePixels;
                float _Speed;
                float _PreviewTime;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings output = CommonLitVertex(input);
                output.color = input.color * _Color * unity_SpriteColor;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float water = SAMPLE_TEXTURE2D(_WaterMask, sampler_WaterMask, input.uv).r;
                float seconds = (_PreviewTime < 0 ? _Time.y : _PreviewTime) * _Speed;
                float phaseA = input.uv.y * 190 + input.uv.x * 11 + seconds;
                float phaseB = input.uv.y * 317 - input.uv.x * 19 - seconds * 0.63;
                float2 ripple = float2(sin(phaseA) * 0.7 + sin(phaseB) * 0.3,
                    (cos(phaseA * 0.73) * 0.65 + cos(phaseB) * 0.35) * 0.25);
                input.uv += ripple * _MainTex_TexelSize.xy * _AmplitudePixels * water;
                // Keep the existing 2D lighting; only the reflection's sampling moves.
                return CommonLitFragment(input, input.color);
            }
            ENDHLSL
        }
    }
}
