Shader "NycGame/FarFacade"
{
    // Distant towers: window grid from world position, lit windows chosen by a per-building hash (vertex colour
    // alpha), facade tint from vertex colour RGB. Roof faces stay plain.
    Properties
    {
        _WindowSize ("Window Cell (m)", Vector) = (2.2, 3.5, 0, 0)
        _LitShare ("Lit Share", Range(0, 1)) = 0.17
        _LitColor ("Lit Color", Color) = (1, 0.78, 0.5, 1)
        _LitStrength ("Lit Strength", Float) = 1.8
        _GlassColor ("Dark Glass", Color) = (0.05, 0.06, 0.08, 1)
        _RoofColor ("Roof", Color) = (0.25, 0.24, 0.23, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _WindowSize;
            float _LitShare;
            float4 _LitColor;
            float _LitStrength;
            float4 _GlassColor;
            float4 _RoofColor;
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

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 color : TEXCOORD2;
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
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 N = normalize(input.normalWS);
                Light mainLight = GetMainLight();
                half3 lighting = mainLight.color * saturate(dot(N, mainLight.direction)) + SampleSH(N);

                if (N.y > 0.5)
                    return half4(MixFog(_RoofColor.rgb * lighting, input.fog), 1);

                float along = abs(N.z) > abs(N.x) ? input.positionWS.x : input.positionWS.z;
                float2 g = float2(along, input.positionWS.y) / _WindowSize.xy;
                float2 cell = floor(g);
                float2 f = frac(g);
                float2 fw = fwidth(g);
                float2 edge = smoothstep(0.2 - fw, 0.2 + fw, f) * (1 - smoothstep(0.8 - fw, 0.8 + fw, f));
                float window = edge.x * smoothstep(0.22 - fw.y, 0.22 + fw.y, f.y) * (1 - smoothstep(0.78 - fw.y, 0.78 + fw.y, f.y));
                // Fade the grid out where cells shrink below a pixel, leaving an average tone instead of shimmer.
                float detail = saturate(1.5 - max(fw.x, fw.y) * 2);
                float building = input.color.a * 255;
                float lit = step(Hash(float3(cell, building)), _LitShare);

                half3 wall = input.color.rgb * lighting;
                half3 glass = _GlassColor.rgb * lighting + lit * _LitColor.rgb * _LitStrength;
                half3 average = lerp(wall, _GlassColor.rgb * lighting + _LitShare * _LitColor.rgb * _LitStrength, 0.35);
                half3 color = lerp(average, lerp(wall, glass, window), detail);
                return half4(MixFog(color, input.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 vert(float4 positionOS : POSITION, float3 normalOS : NORMAL) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(normalOS);
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return positionCS;
            }
            half4 frag() : SV_Target { return 0; }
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
