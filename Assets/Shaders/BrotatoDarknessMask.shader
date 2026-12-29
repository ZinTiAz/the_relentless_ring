
Shader "Hidden/RelentlessRing/BrotatoDarknessMask"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Renderer Tint", Color) = (1,1,1,1)
        [HideInInspector] _PlayerUV ("Player Viewport", Vector) = (0.5,0.5,0,0)
        [HideInInspector] _Aspect ("Camera Aspect", Float) = 1.7778
        [HideInInspector] _OvalFactor ("Oval Factor", Float) = 1
        [HideInInspector] _BandRadii ("Band Radii", Vector) = (0.30,0.46,0.68,1.05)
        [HideInInspector] _BandAlpha ("Band Alpha", Vector) = (0.015,0.075,0.19,0.34)
        [HideInInspector] _OuterAlpha ("Outside Alpha", Float) = 0.52
        [HideInInspector] _BandWidth ("Band Softness", Float) = 0.008
        [HideInInspector] _SourceCount ("Source Count", Float) = 0
        [HideInInspector] _CenterDarkening ("Center Darkening", Float) = 0
        [HideInInspector] _CenterColor ("Center Color", Color) = (0.43,0.46,0.52,1)
        [HideInInspector] _InnerColor ("Inner Color", Color) = (0.32,0.35,0.42,1)
        [HideInInspector] _MiddleColor ("Middle Color", Color) = (0.22,0.24,0.30,1)
        [HideInInspector] _OuterRingColor ("Outer Ring Color", Color) = (0.13,0.15,0.20,1)
        [HideInInspector] _OutsideColor ("Outside Color", Color) = (0.075,0.085,0.12,1)
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "RenderType"="Transparent"
            "RenderPipeline"="UniversalPipeline"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "OrganicPlayerDarkness"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #define MAX_LIGHT_SOURCES 12

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Color;
                float4 _PlayerUV;
                float _Aspect;
                float _OvalFactor;
                float4 _BandRadii;
                float4 _BandAlpha;
                float _OuterAlpha;
                float _BandWidth;
                float _SourceCount;
                float _CenterDarkening;
                float4 _CenterColor;
                float4 _InnerColor;
                float4 _MiddleColor;
                float4 _OuterRingColor;
                float4 _OutsideColor;
            CBUFFER_END

            // C# tarafýndaki mevcut dizi isimleriyle uyumlu.
            float4 _Sources[MAX_LIGHT_SOURCES];
            float4 _SourceColors[MAX_LIGHT_SOURCES];

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionHCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color * _Color;
                return o;
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise2D(float2 p)
            {
                float2 id = floor(p);
                float2 f = frac(p);

                f = f * f * (3.0 - 2.0 * f);

                float a = Hash21(id);
                float b = Hash21(id + float2(1,0));
                float c = Hash21(id + float2(0,1));
                float d = Hash21(id + float2(1,1));

                return lerp(lerp(a,b,f.x),lerp(c,d,f.x),f.y);
            }

            float OrganicDistance(float2 uv, out float edgeStretch)
            {
                float2 delta = uv - _PlayerUV.xy;

                delta.x *= max(0.01, _Aspect);
                delta.x /= max(0.01, _OvalFactor);

                float baseDistance = length(delta);
                float2 direction = delta / max(baseDistance, 0.0001);

                float2 toScreenMiddle = float2(
                    0.5 - _PlayerUV.x,
                    0.5 - _PlayerUV.y
                );

                toScreenMiddle.x *= max(0.01, _Aspect);

                float middleLength = length(toScreenMiddle);
                float2 oppositeDirection =
                    toScreenMiddle / max(middleLength, 0.0001);

                float edgeProximity = saturate(
                    (max(abs(_PlayerUV.x - 0.5),
                    abs(_PlayerUV.y - 0.5)) - 0.20) / 0.28
                );

                edgeStretch = 1.0 + edgeProximity *
                    pow(saturate(dot(direction, oppositeDirection)), 2.0) * 0.48;

                float2 nUV = delta * 7.0 + _PlayerUV.xy * 3.7;

                float broad = Noise2D(nUV);
                float medium = Noise2D(nUV * 2.13 + 19.7);
                float fine = Noise2D(nUV * 4.4 - 8.3);

                float angle = atan2(delta.y, delta.x);
                float angular = sin(angle * 5.0 + broad * 5.2) * 0.014;

                float warp =
                    (broad - 0.5) * 0.125 +
                    (medium - 0.5) * 0.055 +
                    (fine - 0.5) * 0.022 +
                    angular * 1.7;

                return max(0.0, baseDistance / edgeStretch + warp);
            }

            float3 Palette(float t)
            {
                float p = saturate(t) * 8.0;
                float index = floor(p);
                float f = smoothstep(0.05, 0.95, frac(p));

                float3 c0 = _CenterColor.rgb;
                float3 c1 = lerp(_CenterColor.rgb, _InnerColor.rgb, 0.50);
                float3 c2 = _InnerColor.rgb;
                float3 c3 = lerp(_InnerColor.rgb, _MiddleColor.rgb, 0.48);
                float3 c4 = _MiddleColor.rgb;
                float3 c5 = lerp(_MiddleColor.rgb, _OuterRingColor.rgb, 0.50);
                float3 c6 = _OuterRingColor.rgb;
                float3 c7 = lerp(_OuterRingColor.rgb, _OutsideColor.rgb, 0.52);
                float3 c8 = _OutsideColor.rgb;

                if (index < 0.5) return lerp(c0,c1,f);
                if (index < 1.5) return lerp(c1,c2,f);
                if (index < 2.5) return lerp(c2,c3,f);
                if (index < 3.5) return lerp(c3,c4,f);
                if (index < 4.5) return lerp(c4,c5,f);
                if (index < 5.5) return lerp(c5,c6,f);
                if (index < 6.5) return lerp(c6,c7,f);

                return lerp(c7,c8,f);
            }

            float OrganicBlob(
                float2 uv,
                float2 center,
                float radius,
                float seed,
                float irregularity
            )
            {
                float2 delta = uv - center;
                delta.x *= max(0.01, _Aspect);

                float2 local = delta / max(radius, 0.0005);

                float distanceToCenter = length(local);
                float angle = atan2(local.y, local.x);

                float n1 = Noise2D(local * 3.1 + seed * 0.071);
                float n2 = Noise2D(local * 7.4 - seed * 0.113 + 7.4);

                float waves =
                    sin(angle * 3.0 + seed) * 0.16 +
                    sin(angle * 5.0 - seed * 1.37) * 0.095 +
                    sin(angle * 8.0 + seed * 0.73) * 0.045;

                float warp =
                    (n1 - 0.5) * 0.54 +
                    (n2 - 0.5) * 0.27 +
                    waves;

                float distortedDistance =
                    distanceToCenter /
                    max(0.48, 1.0 + warp * irregularity);

                float outer =
                    1.0 - smoothstep(0.68, 1.48, distortedDistance);

                float inner =
                    1.0 - smoothstep(0.24, 0.92, distortedDistance);

                return saturate(outer * 0.76 + inner * 0.24);
            }

            float OrganicSourceCluster(float2 uv, float4 source)
            {
                float radius = max(source.z, 0.0005);
                float power = saturate(source.w);

                // Her düþman için konumundan türetilen sabit þekil tohumu.
                float seed = Hash21(source.xy * 137.0 + 19.7) * 100.0;

                float irregularity = 0.72;
                float spread = 1.22;
                float fragmentPower = 0.34;

                // Çok hafif, doðal nefes alma hareketi.
                radius *= 1.0 + sin(_Time.y * 0.75 + seed) * 0.018;

                float2 quickDelta = uv - source.xy;
                quickDelta.x *= max(0.01, _Aspect);

                float sourceBounds = radius * 2.0;

                if (dot(quickDelta, quickDelta) >
                    sourceBounds * sourceBounds)
                    return 0.0;

                float mainBlob = OrganicBlob(
                    uv,
                    source.xy,
                    radius * 0.82,
                    seed,
                    irregularity
                );

                float cluster = mainBlob * 0.78;

                [unroll]
                for (int k = 0; k < 5; k++)
                {
                    float fk = (float)k;

                    float randomA = Hash21(
                        float2(seed + fk * 17.13, seed * 0.37 + 4.8)
                    );

                    float randomB = Hash21(
                        float2(seed * 0.91 + fk * 9.71, 13.2 + fk)
                    );

                    float angle =
                        seed * 0.19 +
                        fk * 2.399963 +
                        (randomA - 0.5) * 1.25;

                    float offsetDistance =
                        radius * spread * lerp(0.22, 0.62, randomB);

                    float2 offset = float2(
                        cos(angle) / max(_Aspect, 0.01),
                        sin(angle)
                    ) * offsetDistance;

                    float2 lobeCenter = source.xy + offset;

                    float lobeRadius =
                        radius * spread * lerp(0.22, 0.38, randomA);

                    float lobe = OrganicBlob(
                        uv,
                        lobeCenter,
                        lobeRadius,
                        seed + fk * 31.7,
                        irregularity
                    );

                    cluster = saturate(
                        cluster + lobe * fragmentPower * 0.40
                    );
                }

                return cluster * power;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float stretch;

                float d = OrganicDistance(i.uv, stretch);
                float maxRadius = max(_BandRadii.w, 0.70);
                float normalized = saturate(d / maxRadius);

                float layered = normalized * 0.88 +
                    (Noise2D(i.uv * float2(23,17) +
                    _PlayerUV.xy * 11) - 0.5) * 0.18;

                float bands = floor(saturate(layered) * 9.0) / 8.0;

                float blend = smoothstep(
                    0.0,
                    max(_BandWidth * 2.0, 0.012),
                    frac(saturate(layered) * 9.0)
                );

                float tone = lerp(
                    bands,
                    saturate(bands + 1.0 / 8.0),
                    blend
                );

                float3 color = Palette(tone);

                float alpha;

                if (tone < 0.25)
                    alpha = lerp(
                        _BandAlpha.x,
                        _BandAlpha.y,
                        smoothstep(0.0, 0.25, tone)
                    );
                else if (tone < 0.50)
                    alpha = lerp(
                        _BandAlpha.y,
                        _BandAlpha.z,
                        smoothstep(0.25, 0.50, tone)
                    );
                else if (tone < 0.75)
                    alpha = lerp(
                        _BandAlpha.z,
                        _BandAlpha.w,
                        smoothstep(0.50, 0.75, tone)
                    );
                else
                    alpha = lerp(
                        _BandAlpha.w,
                        _OuterAlpha,
                        smoothstep(0.75, 1.0, tone)
                    );

                alpha += _CenterDarkening *
                    (1.0 - smoothstep(0.0, 0.18, d));

                // Bütün düþmanlarýn ýþýk alanlarýný birleþtir.
                float combinedGlow = 0.0;

                [unroll]
                for (int s = 0; s < MAX_LIGHT_SOURCES; s++)
                {
                    if (s >= (int)_SourceCount)
                        break;

                    float4 source = _Sources[s];

                    float glow = OrganicSourceCluster(i.uv, source);

                    // Birbirine yakýn kaynaklar üst üste eklenir.
                    combinedGlow += glow * 0.48;
                }

                // Tek bir ortak ve yumuþak ýþýk bulutu.
                combinedGlow = 1.0 - exp(-combinedGlow * 1.8);

                combinedGlow = smoothstep(
                    0.008,
                    0.48,
                    combinedGlow
                );

                // Soðuk, soluk gri-mavi parýltý.
                float3 enemyGlowColor = float3(0.52, 0.57, 0.66);

                color = lerp(
                    color,
                    max(color, enemyGlowColor),
                    combinedGlow * 0.065
                );

                // Hafif görüþ açýklýðý.
                alpha *= 1.0 - combinedGlow * 0.16;

                return half4(
                    color * i.color.rgb,
                    saturate(alpha * i.color.a)
                );
            }

            ENDHLSL
        }
    }
}
