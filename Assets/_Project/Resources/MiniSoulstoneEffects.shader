Shader "EasternFantasy/MiniSoulstoneEffects"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite", 2D) = "white" {}
        _Glow("Glow", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            float _Glow;
            struct Attributes { float4 positionOS:POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float2 local:TEXCOORD1; float4 color:COLOR; };
            Varyings vert(Attributes v)
            {
                Varyings o; o.positionCS=TransformObjectToHClip(v.positionOS.xyz);
                o.local=v.positionOS.xy; o.uv=v.uv; o.color=v.color; return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                half4 smoke=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv)*i.color;
                // Shrine geometry stays on the fixed renderer. Only overhead smoke is animated.
                smoke.a *= smoothstep(2.25,2.42,i.local.y);
                float2 discUV=(i.local-float2(0,1.0))/float2(.23,.25);
                float2 bowlUV=(i.local-float2(0,.44))/float2(.20,.07);
                float disc=exp(-dot(discUV,discUV))*.7;
                float bowl=exp(-dot(bowlUV,bowlUV))*.6;
                float glow=saturate((disc+bowl)*_Glow);
                return half4(lerp(smoke.rgb,half3(.74,.40,1),glow),max(smoke.a,glow));
            }
            ENDHLSL
        }
    }
}
