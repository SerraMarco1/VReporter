Shader "Custom/URPStereoscopicSBS"
{
    Properties
    {
        [MainTexture] _BaseMap("Video Texture (RenderTexture)", 2D) = "black" {}
        _StereoMode("Stereo Mode (1=SBS Stereo, 0=Mono 360)", Float) = 1.0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        LOD 100
        
        Cull Front 

        Pass
        {
            Name "ForwardLit"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS   : POSITION;
                float2 uv           : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS   : SV_POSITION;
                float2 uv           : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Texture2D _BaseMap;
            SamplerState sampler_BaseMap;
            float _StereoMode;

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 finalUV = input.uv;
                
                // Se la modalità Stereo è attiva (> 0.5) scompone gli occhi, altrimenti esegue il wrapping Mono completo
                if (_StereoMode > 0.5f)
                {
                    if (unity_StereoEyeIndex == 0)
                    {
                        finalUV.x = input.uv.x * 0.5f; 
                    }
                    else
                    {
                        finalUV.x = (input.uv.x * 0.5f) + 0.5f; 
                    }
                }

                float4 color = _BaseMap.Sample(sampler_BaseMap, finalUV);
                return color;
            }
            ENDHLSL
        }
    }
}