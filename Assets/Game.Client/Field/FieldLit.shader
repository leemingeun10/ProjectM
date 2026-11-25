// The walkable map's one surface shader: vertex colours washed with a world-space grey detail
// texture, soft two-tone lighting from the main light (with its shadows), fog, and a dithered
// cut-out (_Fade) for buildings that hide the protagonist. Everything static on the map uses
// one material of this shader, so meshes can be merged per zone.
Shader "Game/FieldLit"
{
    Properties
    {
        _Detail ("Detail (grey, 0.5 = neutral)", 2D) = "gray" {}
        _DetailScale ("Detail tiles per metre", Float) = 0.22
        _DetailStrength ("Detail strength", Range(0, 1)) = 0.24
        _Shade ("Shade colour", Color) = (0.56, 0.59, 0.64, 1)
        _Fade ("Opacity (dithered)", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _Detail_ST;
            float _DetailScale;
            float _DetailStrength;
            half4 _Shade;
            float _Fade;
        CBUFFER_END

        // Screen-door transparency: 4 x 4 ordered dither against the opacity.
        void DitherClip(float4 positionCS)
        {
            static const float thresholds[16] =
            {
                0.5 / 16.0, 8.5 / 16.0, 2.5 / 16.0, 10.5 / 16.0,
                12.5 / 16.0, 4.5 / 16.0, 14.5 / 16.0, 6.5 / 16.0,
                3.5 / 16.0, 11.5 / 16.0, 1.5 / 16.0, 9.5 / 16.0,
                15.5 / 16.0, 7.5 / 16.0, 13.5 / 16.0, 5.5 / 16.0
            };
            uint x = (uint)positionCS.x % 4;
            uint y = (uint)positionCS.y % 4;
            clip(_Fade - thresholds[x + y * 4]);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_Detail);
            SAMPLER(sampler_Detail);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 color : COLOR;
                half fogFactor : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.color = input.color;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                DitherClip(input.positionCS);

                half3 n = normalize(input.normalWS);
                half3 an = abs(n);
                // The detail lies flat on floors and hangs on walls: picked by the facing.
                float2 uv = an.y > 0.5 ? input.positionWS.xz : (an.x > an.z ? input.positionWS.zy : input.positionWS.xy);
                half detail = SAMPLE_TEXTURE2D(_Detail, sampler_Detail, uv * _DetailScale).r;
                half3 albedo = input.color.rgb * (1.0 + (detail - 0.5) * 2.0 * _DetailStrength);

                Light light = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half wrapped = saturate(dot(n, light.direction) * 0.6 + 0.4);
                half lit = wrapped * light.shadowAttenuation;
                half3 color = albedo * lerp(_Shade.rgb, half3(1.0, 1.0, 1.0), lit);
                color = MixFog(color, input.fogFactor);
                return half4(color, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 vert(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return positionCS;
            }

            half4 frag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 vert(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return TransformObjectToHClip(input.positionOS.xyz);
            }

            half4 frag(float4 positionCS : SV_POSITION) : SV_Target
            {
                DitherClip(positionCS);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 normalWS : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                DitherClip(input.positionCS);
                return half4(normalize(input.normalWS), 0.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
