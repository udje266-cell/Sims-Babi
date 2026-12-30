// L'eau : lagune, mer et piscines. Deux trains de rides calculés, le ciel du moment en reflet, l'éclat du soleil et les lampes la nuit.
Shader "SimsBabi/Eau"
{
    Properties
    {
        [MainColor] _BaseColor ("Teinte du fond", Color) = (0.07, 0.25, 0.27, 1)
        _Swell ("Rides", Range(0, 2)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half _Swell;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Ciel.hlsl"

            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; };
            struct Varyings { float4 position : SV_POSITION; float3 place : TEXCOORD0; half3 normal : TEXCOORD1; half3 ambient : TEXCOORD2; float depth : TEXCOORD3; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.place = TransformObjectToWorld(input.position.xyz);
                output.position = TransformWorldToHClip(output.place);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.ambient = SampleSH(half3(0, 1, 0));
                output.depth = output.position.z;
                return output;
            }

            // La pente d'une ride qui avance dans une direction.
            float2 Ripple(float2 at, float2 way, float waves, float speed) { return way * cos(dot(at, way) * waves + _Time.y * speed); }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 toEye = _WorldSpaceCameraPos - input.place;
                float distance = length(toEye);
                half3 eye = toEye / distance;
                float2 at = input.place.xz;
                // Les lignes se tordent, sinon on voit des rayures.
                float2 bent = at + 0.9 * sin(at.yx * 0.43 + _Time.y * float2(0.21, 0.17)) + 0.35 * sin(at.yx * 1.37 + 1.7);
                float2 slope = Ripple(bent, float2(0.8, 0.6), 2.1, 1.1) * 0.55 + Ripple(bent, float2(-0.35, 0.94), 3.3, 1.6) * 0.4
                    + (Ripple(bent, float2(0.97, -0.24), 6.7, 2.3) * 0.3 + Ripple(bent, float2(-0.7, -0.71), 9.1, 2.9) * 0.22) * saturate(1.6 - distance / 22);
                // Au loin, les rides se fondent : elles scintilleraient.
                slope *= 0.085 * _Swell * saturate(1.35 - distance / 85);
                half3 normal = normalize(half3(-slope.x, 1, -slope.y));

                Light sun = GetMainLight(TransformWorldToShadowCoord(input.place));
                half large = 0.5 + 0.25 * sin(at.x * 0.11 + 2 * sin(at.y * 0.07)) + 0.25 * sin(at.y * 0.13 + 2 * sin(at.x * 0.09));
                half3 deep = _BaseColor.rgb * lerp(0.82, 1.18, large) * (input.ambient * 0.9 + sun.color * saturate(sun.direction.y) * lerp(0.45, 0.7, sun.shadowAttenuation)) * 0.62;

                half3 mirrored = reflect(-eye, normal);
                mirrored.y = abs(mirrored.y);
                half fresnel = 0.05 + 0.95 * pow(1 - saturate(dot(normal, eye)), 5);
                half3 color = lerp(deep, SkyColor(mirrored), min(0.7, fresnel));
                half3 middle = normalize(sun.direction + eye);
                color += sun.color * sun.shadowAttenuation * pow(saturate(dot(normal, middle)), 260) * 1.4;
                // La nuit, les lampes de la rive s'étirent dans l'eau.
                color += LampLight(input.place + float3(slope.x, 0, slope.y) * 14) * 0.16;
                return half4(MixFog(color, ComputeFogFactor(input.depth)), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct Attributes { float4 position : POSITION; };
            float4 Vert(Attributes input) : SV_POSITION { return TransformObjectToHClip(input.position.xyz); }
            half Frag(float4 position : SV_POSITION) : SV_Target { return position.z; }
            ENDHLSL
        }
    }
}
