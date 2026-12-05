Shader "NycGame/NightGlow"
{
    // Additive night light that costs no CPU per frame: street-lamp halos and the pools they throw on
    // the pavement, crown floodlights, car head and tail lights. Every vertex carries its anchor, and
    // its brightness comes from the NycNight.hlsl globals, so a light switches on when the ignition
    // ripple reaches its anchor. Quads whose light is off collapse in the vertex shader.
    //   COLOR     = tint
    //   TEXCOORD0 = (corner x, corner y, billboard radius m, kind + 4 * group)
    //               kind 0 ground pool, 1 camera-facing halo, 2 upward wash, 3 headlight beam
    //               group 0 street lamp, 1 car, 2 crown
    //   TEXCOORD1 = (anchor xyz in object space, seed 0..1)
    //   TEXCOORD2 = (intensity, pull toward the camera m)
    Properties
    {
        _Intensity ("Intensity", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardGlow"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "NycNight.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Intensity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float4 shape : TEXCOORD0;
                float4 anchor : TEXCOORD1;
                float2 extra : TEXCOORD2;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 color : TEXCOORD0;
                float3 cornerKind : TEXCOORD1;
                float fog : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                int code = (int)round(input.shape.w);
                int kind = code % 4;
                int group = code / 4;

                float3 anchorWS = TransformObjectToWorld(input.anchor.xyz);
                float baseline = group == 0 ? _NycGlow.x : (group == 1 ? _NycGlow.y : _NycGlow.z);
                float level = max(baseline, NycIgnite(anchorWS, input.anchor.w).y);
                float intensity = input.extra.x * level * _Intensity;

                float3 positionWS;
                if (kind == 1)
                {
                    // Billboard; far away it keeps a minimum on-screen size and spreads its energy.
                    float3 toCamera = _WorldSpaceCameraPos - anchorWS;
                    float dist = max(length(toCamera), 1e-3);
                    float radius = max(input.shape.z, dist * 0.003);
                    intensity *= input.shape.z / radius;
                    float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                    positionWS = anchorWS + (right * input.shape.x + up * input.shape.y) * radius + toCamera / dist * input.extra.y;
                }
                else
                {
                    positionWS = TransformObjectToWorld(input.positionOS.xyz);
                }

                o.positionCS = intensity > 1e-4 ? TransformWorldToHClip(positionWS) : float4(0, 0, -2, 1);
                o.color = input.color.rgb * intensity;
                o.cornerKind = float3(input.shape.xy, kind);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 c = input.cornerKind.xy;
                int kind = (int)round(input.cornerKind.z);
                float r2 = dot(c, c);
                half a;
                if (kind == 0)
                {
                    half f = saturate(1.0 - r2);
                    a = f * f * (0.7 + 0.3 * f);
                }
                else if (kind == 1)
                {
                    half f = saturate(1.0 - r2);
                    a = exp2(-r2 * 20.0) + 0.3 * f * f;
                }
                else if (kind == 2)
                {
                    a = exp2(-c.y * 3.0) * saturate(1.0 - c.x * c.x * 0.6);
                }
                else
                {
                    half along = saturate(1.0 - c.y);
                    a = along * along * saturate(1.0 - c.x * c.x);
                }
                half3 color = input.color * a;
                return half4(MixFogColor(color, half3(0, 0, 0), input.fog), 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
