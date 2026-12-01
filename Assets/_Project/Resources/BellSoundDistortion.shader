Shader "EasternFantasy/BellSoundDistortion"
{
    Properties { _Radius ("Radius", Float) = 0  _Fade ("Fade", Float) = 1 }
    SubShader
    {
        Tags { "Queue"="Transparent+100" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Radius, _Fade;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(Attributes v)
            {
                Varyings o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv * 2.0 - 1.0; return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float d = length(i.uv) - _Radius;
                float body = exp(-pow(d / 0.035, 2.0));
                float crest = exp(-pow((d - 0.014) / 0.006, 2.0));
                float trailing = exp(-pow((d + 0.025) / 0.012, 2.0));
                float alpha = saturate(body * 0.16 + crest * 0.48 + trailing * 0.20) * _Fade;
                return half4(0.73, 0.91, 1.0, alpha);
            }
            ENDHLSL
        }
    }
}
