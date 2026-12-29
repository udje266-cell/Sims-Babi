// Ciel en dégradé, halo du soleil, nuages légers et étoiles. Deux lectures de texture : le ciel doit rester bon marché sur téléphone.
Shader "SimsBabi/Ciel"
{
    Properties
    {
        [NoScaleOffset] _Clouds ("Nuages (R), étoiles (G)", 2D) = "black" {}
        _Zenith ("Zénith", Color) = (0.18, 0.47, 0.75, 1)
        _Horizon ("Horizon", Color) = (0.81, 0.89, 0.93, 1)
        _Glow ("Halo du soleil", Color) = (1, 0.94, 0.82, 1)
        _CloudLight ("Nuage au soleil", Color) = (1, 1, 1, 1)
        _CloudShade ("Nuage à l'ombre", Color) = (0.73, 0.8, 0.86, 1)
        _SunWay ("Vers le soleil", Vector) = (0, 1, 0, 0)
        _Stars ("Étoiles", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Clouds); SAMPLER(sampler_Clouds);
            CBUFFER_START(UnityPerMaterial)
                half4 _Zenith, _Horizon, _Glow, _CloudLight, _CloudShade;
                float4 _SunWay;
                half _Stars;
            CBUFFER_END

            struct Attributes { float4 position : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 position : SV_POSITION; float3 way : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position = TransformObjectToHClip(input.position.xyz);
                output.way = input.position.xyz;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 way = normalize(input.way);
                half up = saturate(way.y);
                half3 color = lerp(_Horizon.rgb, _Zenith.rgb, 1 - pow(1 - up, 2.6));

                half facing = saturate(dot(way, _SunWay.xyz));
                color += _Glow.rgb * (0.22 * pow(facing, 6) * (1 - up * 0.6) + 0.9 * pow(facing, 900));

                // Les nuages glissent sur un plafond plat : ils se resserrent vers l'horizon, où ils s'effacent.
                float2 place = way.xz / (up + 0.22);
                float2 drift = _Time.x * float2(0.02, 0.008);
                half2 large = sqrt(SAMPLE_TEXTURE2D(_Clouds, sampler_Clouds, place * 0.16 + drift).rg);
                half small = sqrt(SAMPLE_TEXTURE2D(_Clouds, sampler_Clouds, place * 0.47 - drift * 1.7).r);
                half thick = large.r * 0.72 + small * 0.28;
                half cover = smoothstep(0.52, 0.74, thick) * smoothstep(0.02, 0.13, up);
                color += large.g * _Stars * smoothstep(0.1, 0.5, up) * (1 - cover) * 0.8;
                color = lerp(color, lerp(_CloudLight.rgb, _CloudShade.rgb, smoothstep(0.62, 0.86, thick) * 0.7), cover * 0.78);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
