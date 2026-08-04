Shader "CrookedMap/Retro Halftone"
{
    Properties
    {
        _ColorLevels ("Color Levels", Range(2, 16)) = 6
        _HalftoneScale ("Halftone Cell Size", Range(1, 8)) = 2
        _DitherStrength ("Halftone Strength", Range(0, 1)) = 0.65
        _ScanlineStrength ("Scanline Strength", Range(0, 0.5)) = 0.10
        _ScanlineSpacing ("Scanline Spacing", Range(1, 6)) = 2
        _NoiseStrength ("Print Grain", Range(0, 0.2)) = 0.025
        _RGBSplit ("RGB Split (Pixels)", Range(0, 3)) = 0.35
        _VignetteStrength ("Vignette", Range(0, 0.5)) = 0.08
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            Name "RetroHalftone"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/GlobalSamplers.hlsl"

            TEXTURE2D_X(_BlitTexture);
            float4 _BlitTexture_TexelSize;
            float4 _BlitScaleBias;

            struct Attributes
            {
                uint vertexID : SV_VertexID;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = GetFullScreenTriangleVertexPosition(input.vertexID);
                float2 uv = GetFullScreenTriangleTexCoord(input.vertexID);
                output.texcoord = uv * _BlitScaleBias.xy + _BlitScaleBias.zw;
                return output;
            }

            float _ColorLevels;
            float _HalftoneScale;
            float _DitherStrength;
            float _ScanlineStrength;
            float _ScanlineSpacing;
            float _NoiseStrength;
            float _RGBSplit;
            float _VignetteStrength;

            static const float Bayer4[16] =
            {
                 0.0,  8.0,  2.0, 10.0,
                12.0,  4.0, 14.0,  6.0,
                 3.0, 11.0,  1.0,  9.0,
                15.0,  7.0, 13.0,  5.0
            };

            float BayerThreshold(float2 pixelPosition)
            {
                int2 cell = int2(floor(pixelPosition / max(_HalftoneScale, 1.0))) & 3;
                return (Bayer4[cell.y * 4 + cell.x] + 0.5) / 16.0 - 0.5;
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float3 SampleWithSplit(float2 uv)
            {
                float2 texel = _BlitTexture_TexelSize.xy;
                float2 offset = float2(_RGBSplit * texel.x, 0.0);
                float r = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + offset).r;
                float g = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).g;
                float b = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv - offset).b;
                return float3(r, g, b);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float2 pixel = uv * _BlitTexture_TexelSize.zw;
                float3 source = SampleWithSplit(uv);

                float threshold = BayerThreshold(pixel) * _DitherStrength;
                float levels = max(_ColorLevels - 1.0, 1.0);
                float3 color = floor(saturate(source) * levels + 0.5 + threshold) / levels;

                float spacing = max(round(_ScanlineSpacing), 1.0);
                float scanlinePhase = fmod(floor(pixel.y), spacing);
                float scanline = step(max(spacing - 1.0, 0.5), scanlinePhase);
                color *= 1.0 - _ScanlineStrength * scanline;

                float grain = Hash21(floor(pixel / max(_HalftoneScale, 1.0))) - 0.5;
                color += grain * _NoiseStrength;

                float2 centered = uv * 2.0 - 1.0;
                float vignette = saturate(dot(centered, centered) * 0.5);
                color *= 1.0 - vignette * _VignetteStrength;

                return half4(saturate(color), 1.0);
            }
            ENDHLSL
        }
    }
}
