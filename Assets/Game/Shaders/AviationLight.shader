Shader "NycGame/AviationLight"
{
    // Unlit red beacon blinking at _Rate Hz; vertex colour alpha is the blink phase.
    Properties
    {
        _Color ("Color", Color) = (1, 0.08, 0.04, 1)
        _Intensity ("Intensity", Float) = 3
        _Rate ("Blink Rate (Hz)", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Intensity;
                float _Rate;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float phase : TEXCOORD0;
                float fog : TEXCOORD1;
            };

            Varyings vert(float4 positionOS : POSITION, half4 color : COLOR)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS.xyz);
                o.phase = color.a;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float on = step(frac(_Time.y * _Rate + input.phase), 0.5);
                half3 c = _Color.rgb * lerp(0.08, _Intensity, on);
                return half4(MixFog(c, input.fog), 1);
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 vert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/Unlit"
}
