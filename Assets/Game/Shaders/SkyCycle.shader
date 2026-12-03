Shader "NycGame/SkyCycle"
{
    // The golden-hour HDRI (same mapping as Skybox/Panoramic, 360 lat-long) with a dusk layer on top:
    // the HDRI is rotated down so its sun sets with the scene's, dimmed and tinted, then a blue-hour
    // gradient and a western afterglow are added. With _HdriScale white, _Sink 0 and black gradient
    // colours it renders exactly what Skybox/Panoramic renders. NycGame.Look.DayCycle drives it.
    Properties
    {
        [NoScaleOffset] _MainTex ("Spherical (HDR)", 2D) = "grey" {}
        _Tint ("Tint Color", Color) = (0.5, 0.5, 0.5, 0.5)
        [Gamma] _Exposure ("Exposure", Range(0, 8)) = 1
        _Rotation ("Rotation", Range(0, 360)) = 0
        // Linear values, set with SetVector so Unity does not gamma-convert them.
        _HdriScale ("HDRI Scale", Vector) = (1, 1, 1, 1)
        _Zenith ("Added Zenith", Vector) = (0, 0, 0, 0)
        _Horizon ("Added Horizon", Vector) = (0, 0, 0, 0)
        _Glow ("Afterglow", Vector) = (0, 0, 0, 0)
        _SunDir ("Horizontal Direction To Sun", Vector) = (1, 0, 0, 0)
        _Sink ("Sun Sink (radians)", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            float4 _MainTex_HDR;
            half4 _Tint;
            half _Exposure;
            float _Rotation;
            float4 _HdriScale, _Zenith, _Horizon, _Glow;
            float4 _SunDir;
            float _Sink;

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;   // world-space view direction (skybox rotation applied)
            };

            float3 RotateY(float3 v, float degrees)
            {
                float s, c;
                sincos(radians(degrees), s, c);
                float2x2 m = float2x2(c, -s, s, c);
                return float3(mul(m, v.xz), v.y).xzy;
            }

            Varyings vert(Attributes input)
            {
                Varyings o;
                float3 rotated = RotateY(input.positionOS.xyz, _Rotation);
                o.positionCS = TransformObjectToHClip(rotated);
                o.direction = rotated;
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 w = normalize(input.direction);
                float3 lifted = w;
                if (_Sink > 0)
                {
                    // Sample from higher up toward the sun (lower on the opposite side): the HDRI sun sinks by _Sink.
                    float3 axis = normalize(cross(_SunDir.xyz, float3(0, 1, 0)));
                    float s, c;
                    sincos(_Sink, s, c);
                    lifted = w * c + cross(axis, w) * s + axis * dot(axis, w) * (1 - c);
                    lifted.y = lerp(lifted.y, max(lifted.y, 0.0), saturate(_Sink * 20.0));
                }
                float3 t = normalize(RotateY(lifted, -_Rotation));
                float2 uv = float2(0.5, 1.0) - float2(atan2(t.z, t.x), acos(clamp(t.y, -1.0, 1.0))) * float2(0.5 / PI, 1.0 / PI);
                half4 tex = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0);
                half alpha = max(_MainTex_HDR.w * (tex.a - 1.0) + 1.0, 0.0);
                half decode = _MainTex_HDR.x > 0 ? _MainTex_HDR.x * pow(alpha, _MainTex_HDR.y) : 1.0;
                #if defined(UNITY_COLORSPACE_GAMMA)
                    const half colorSpaceDouble = 2.0;
                #else
                    const half colorSpaceDouble = 4.59479380;
                #endif
                half3 color = tex.rgb * decode * _Tint.rgb * colorSpaceDouble * _Exposure * _HdriScale.rgb;

                float h = w.y;
                // Once sinking, nothing of the HDRI shows below the horizon: its sun sets there instead of
                // glaring through the gap between the far clip and the sky. At _Sink 0 this is a no-op.
                color *= lerp(1.0, saturate(1.0 + h * 30.0), saturate(_Sink * 20.0));
                half3 gradient = lerp(_Horizon.rgb, _Zenith.rgb, pow(saturate(h), 0.45)) * saturate(1.0 + h * 4.0);
                float2 flat = w.xz / max(length(w.xz), 1e-4);
                half toSun = saturate(dot(flat, _SunDir.xz) * 0.5 + 0.5);
                half3 glow = _Glow.rgb * pow(toSun, 5.0) * exp2(-abs(h) * 9.0);
                return half4(color + gradient + glow, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
