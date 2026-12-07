Shader "Eastern Fantasy/Sanctuary Veil"
{
    Properties
    {
        _HitTime ("Impact time", Float) = -100
        _HitY ("Impact height", Float) = .5
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _HitTime, _HitY;
            struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct Output { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };
            Output vert(Input v)
            {
                Output o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }
            fixed4 frag(Output i) : SV_Target
            {
                float t = _Time.y;
                float2 uv = i.uv;
                float fade = smoothstep(0, .10, uv.y) * (1 - smoothstep(.85, 1, uv.y));
                float wave = .035 + sin(uv.y * 17 - t * .8) * .01;
                float strand = exp(-abs(uv.x - wave) * 160);
                float companion = exp(-abs(uv.x - (.965 - sin(uv.y * 11 + t * .6) * .01)) * 160);
                float haze = max(exp(-uv.x * 20), exp(-(1 - uv.x) * 20));
                float silkCenter = .5 + sin(uv.y * 10 - t * .35) * .23
                    + sin(uv.y * 21 + t * .22) * .07;
                float silk = exp(-abs(uv.x - silkCenter) * 32)
                    * (.5 + .5 * sin(uv.y * 8 - t * .4));
                float secondSilk = exp(-abs(uv.x - (1 - silkCenter)) * 48);
                float2 particleUV = float2(uv.x * 7, (uv.y - t * .025) * 12);
                float2 cell = floor(particleUV);
                float seed = frac(sin(dot(cell, float2(127.1, 311.7))) * 43758.5453);
                float2 local = frac(particleUV) - float2(.2 + seed * .6, .5);
                float mote = exp(-dot(local, local) * 300) * step(.7, seed)
                    * (.45 + .55 * sin(t * 1.2 + seed * 20));
                float runeY = frac(uv.y * 3 - t * .012) - .5;
                float diamond = abs((uv.x - .5) * 1.7) + abs(runeY * 1.6);
                float runes = exp(-abs(diamond - .12) * 170) * .35;
                float sparks = pow(saturate(sin(uv.y * 125 - t * 1.3)), 28) * strand;
                float age = max(0, t - _HitTime);
                float ripple = exp(-abs(abs(uv.y - _HitY) - age * .25) * 90);
                float impact = saturate(1 - age * 2.5)
                    * (exp(-abs(uv.y - _HitY) * 12) * haze + ripple * .3);
                float alpha = fade * (.008 + haze * .06 + strand * .23 + companion * .23
                    + silk * .11 + secondSilk * .055 + sparks * .15 + mote * .7 + runes * .22 + impact * .5);
                float3 moonlight = lerp(float3(.33, .76, .73), float3(.67, .68, .95), silk * .5);
                return fixed4(lerp(moonlight, float3(.96, .85, .57), saturate(mote + runes + impact)), alpha);
            }
            ENDHLSL
        }
    }
}
