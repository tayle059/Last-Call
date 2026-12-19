// Rain streaks that catch the lamplight. Each corner of a streak adds up the lamps around it, whichever way
// the streak faces, so drops shine near a lamp and all but vanish in the dark.
Shader "Last Call/Rain"
{
    Properties
    {
        _Colour ("Colour", Color) = (1, 1, 1, 1)
        _LampStrength ("Lamp strength", Float) = 0.1
        _NightStrength ("Night strength", Float) = 0.02
        _MostLight ("Most light", Float) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "Rain"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex RainVertex
            #pragma fragment RainFragment
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Colour;
                half _LampStrength;
                half _NightStrength;
                half _MostLight;
            CBUFFER_END

            struct Corner
            {
                float4 positionOS : POSITION;
                half4 colour : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 light : COLOR;
                float2 uv : TEXCOORD0;
            };

            half3 LampLight(float3 positionWS, float4 positionCS)
            {
                half3 light = 0;
                #if USE_CLUSTER_LIGHT_LOOP
                InputData inputData = (InputData)0;
                inputData.positionWS = positionWS;
                float4 screen = ComputeScreenPos(positionCS);
                inputData.normalizedScreenSpaceUV = saturate(screen.xy / max(screen.w, 0.0001));
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light lamp = GetAdditionalPerObjectLight(lightIndex, positionWS);
                    light += lamp.color * lamp.distanceAttenuation;
                LIGHT_LOOP_END
                #endif
                return light;
            }

            Varyings RainVertex(Corner corner)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(corner.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                half3 light = LampLight(positionWS, output.positionCS) * _LampStrength + _NightStrength;
                half nearFade = smoothstep(1, 3, output.positionCS.w); // Drops at the lens would be thick bars.
                output.light = min(light, _MostLight) * _Colour.rgb * corner.colour.rgb * (corner.colour.a * nearFade);
                output.uv = corner.uv;
                return output;
            }

            half4 RainFragment(Varyings input) : SV_Target
            {
                half2 edge = 1 - abs(2 * input.uv - 1);
                return half4(input.light * edge.x * smoothstep(0, 0.5, edge.y), 1);
            }
            ENDHLSL
        }
    }
}
