Shader "NycGame/FlagWave"
{
    Properties
    {
        _BaseMap ("Flag", 2D) = "white" {}
        _Amplitude ("Amplitude", Float) = 0.12
        _Waves ("Waves Across", Float) = 1.6
        _Speed ("Speed", Float) = 4
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float _Amplitude;
                float _Waves;
                float _Speed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fog : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                // The flag spans local +X from the pole; the hoist (u = 0) stays still.
                float weight = input.uv.x;
                float phase = input.uv.x * _Waves * 6.2831853 - _Time.y * _Speed + input.uv.y * 0.8;
                float3 position = input.positionOS.xyz + input.normalOS * sin(phase) * _Amplitude * weight;
                float3 normal = normalize(input.normalOS - float3(cos(phase) * weight * 0.9, 0, 0));

                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(position);
                o.positionCS = p.positionCS;
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.normalWS = TransformObjectToWorldNormal(normal);
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                float3 n = normalize(input.normalWS) * (front ? 1 : -1);
                Light light = GetMainLight();
                half lambert = saturate(dot(n, light.direction)) * 0.85 + 0.15;
                half3 color = albedo * (light.color * lambert + SampleSH(n));
                color = MixFog(color, input.fog);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
