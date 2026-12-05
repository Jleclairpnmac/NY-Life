Shader "NycGame/FarFacade"
{
    // One material for the whole distant ring. Vertex colour RGB = facade tint, A = building hash.
    // Windows are a world-space grid; faces pointing up are plain roof. At night (NycNight.hlsl globals)
    // more cells switch on as the ignition ripple passes them.
    Properties
    {
        _WindowSize ("Window Cell (m)", Vector) = (2.2, 3.5, 0, 0)
        _LitShare ("Lit Share", Range(0, 1)) = 0.17
        _LitColor ("Lit Color", Color) = (1, 0.78, 0.5, 1)
        _RoofColor ("Roof Color", Color) = (0.2, 0.19, 0.19, 1)
        _Seed ("Seed", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _WindowSize;
            float _LitShare;
            half4 _LitColor;
            half4 _RoofColor;
            float _Seed;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "NycNight.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half4 color : TEXCOORD2;
                float fog : TEXCOORD3;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.color = input.color;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            float Hash(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 N = normalize(input.normalWS);
                Light mainLight = GetMainLight();
                half3 lighting = mainLight.color * saturate(dot(N, mainLight.direction)) + SampleSH(N);

                if (N.y > 0.5)
                    return half4(MixFog(_RoofColor.rgb * lighting, input.fog), 1);

                bool alongX = abs(N.z) > abs(N.x);
                float along = alongX ? input.positionWS.x : input.positionWS.z;
                float2 g = float2(along, input.positionWS.y) / _WindowSize.xy;
                float2 cell = floor(g);
                float2 f = frac(g);
                float mask = step(0.2, f.x) * step(f.x, 0.8) * step(0.25, f.y) * step(f.y, 0.8);

                float building = input.color.a * 255.0;
                float3 center = input.positionWS;
                if (alongX) center.x = (cell.x + 0.5) * _WindowSize.x; else center.z = (cell.x + 0.5) * _WindowSize.x;
                center.y = (cell.y + 0.5) * _WindowSize.y;
                float2 ignite = NycIgnite(center, Hash(float3(cell.yx, building + 11.0)));
                float share = _LitShare + (ignite.x > 0 ? _NycLit.w : _NycLit.z) * (1.0 - _LitShare);
                float scale = ignite.x > 0 ? ignite.y * (1.0 + _NycLit.y) : 1.0 - _NycLit.x;
                float lit = step(Hash(float3(cell, building + _Seed)), share);

                // Past ~2 cells per pixel the grid would shimmer: fade to its average coverage.
                float2 w = fwidth(g);
                float fade = saturate(max(w.x, w.y) * 2.0 - 0.5);
                const float coverage = 0.6 * 0.55;
                mask = lerp(mask, coverage, fade);
                // At night the faded grid keeps its light in sparse specks: square clusters of 2^level cells,
                // sized to stay 1.5-3 px on screen, few enough that neighbours rarely merge into blocks, so a
                // distant tower reads as a dark wall with lit windows rather than a glowing one.
                float night = saturate(_NycLit.y / 0.35);
                float level = max(0.0, ceil(log2(1.5 * max(w.x, w.y))));
                float span = exp2(level);
                const float speckShare = 0.4, speckGain = 1.6;
                float speck = step(Hash(float3(floor(cell / span), building + _Seed + level * 17.0)), share * speckShare);
                float faded = lerp(share, speck * speckGain, night) * coverage;
                float glow = lerp(lit * mask, faded, fade) * scale;

                half3 wall = input.color.rgb * lighting;
                half3 glass = input.color.rgb * 0.3 * lighting + SampleSH(float3(0, 1, 0)) * 0.08;
                half3 color = lerp(wall, glass, mask) + _LitColor.rgb * 2.0 * glow;
                return half4(MixFog(color, input.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            float4 vert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/Unlit"
}
