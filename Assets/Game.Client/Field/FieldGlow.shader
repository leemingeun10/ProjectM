// See-through, unlit, vertex-coloured: the walkable map's stage marks (ring, beam of light)
// and other soft overlays. Fogged so far marks sink into the mist like everything else;
// _Fog = 0 leaves the colours as painted (the far mountains, washed toward the sky by hand).
Shader "Game/FieldGlow"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 1, 1, 1)
        _Fog ("Fog amount", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Fog;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                half fogFactor : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color * _Color;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half3 color = lerp(input.color.rgb, MixFog(input.color.rgb, input.fogFactor), _Fog);
                return half4(color, input.color.a);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
