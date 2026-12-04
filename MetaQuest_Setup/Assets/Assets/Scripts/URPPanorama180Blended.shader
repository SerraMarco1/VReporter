Shader "Custom/URPPanorama180Blended"
{
    Properties
    {
        [MainTexture] _BaseMap("Panorama 180 Texture", 2D) = "black" {}
        _BlendRange("Sfumatura Bordi Laterali", Range(0.01, 0.2)) = 0.05
        _VFOV("Vertical FOV dell'Immagine (Gradi)", Float) = 50.0
        _VOffset("Spostamento Verticale Altezza", Range(-0.5, 0.5)) = 0.0
        _BlendRangeV("Sfumatura Bordi Verticali", Range(0.01, 0.2)) = 0.02
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Front 

        Pass
        {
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
                float3 positionOS   : TEXCOORD1; // Iniettiamo la posizione locale per il calcolo angolare
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Texture2D _BaseMap;
            SamplerState sampler_BaseMap;
            float _BlendRange;
            float _VFOV;
            float _VOffset;
            float _BlendRangeV;

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.positionOS = input.positionOS.xyz; // Passiamo la posizione OS al fragment shader
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                
                // Normalizziamo la posizione locale per trattarla come un vettore direzione dal centro della sfera
                float3 localPos = normalize(input.positionOS);
                
                // Calcoliamo l'angolo orizzontale esatto rispetto all'asse Z Forward
                // atan2(x, z) restituisce 0 al centro perfetto, valori positivi a destra e negativi a sinistra
                float theta = atan2(localPos.x, localPos.z);
                
                // Vincolo 180 gradi frontali: tagliamo tutto ciò che esce dall'intervallo [-90°, +90°] (ovvero [-pi/2, +pi/2])
                float halfPi = 1.570796327f;
                if (theta < -halfPi || theta > halfPi)
                {
                    discard;
                }

                float2 mappedUV;
                // Rimappiamo matematicamente l'arco visivo [-pi/2, pi/2] nello spazio UV orizzontale [0.0, 1.0] della texture
                mappedUV.x = (theta / halfPi) * 0.5f + 0.5f;

                // 2. CORREZIONE ASSE VERTICALE (Resta basata su uv.y per linearità della mesh)
                float verticalScaleFactor = 180.0f / _VFOV;
                mappedUV.y = (input.uv.y - 0.5f) * verticalScaleFactor + 0.5f + _VOffset;

                // Ritaglio protettivo verticale
                if (mappedUV.y > 1.0f || mappedUV.y < 0.0f)
                {
                    discard;
                }

                // 3. CALCOLO DELLE SFUMATURE DINAMICHE DEI BORDI (Alpha Blending)
                float alpha = 1.0f;

                // Sfumatura orizzontale corretta e centrata
                if (mappedUV.x < _BlendRange)
                    alpha *= smoothstep(0.0f, _BlendRange, mappedUV.x);
                else if (mappedUV.x > (1.0f - _BlendRange))
                    alpha *= smoothstep(1.0f, 1.0f - _BlendRange, mappedUV.x);

                // Sfumatura verticale
                if (mappedUV.y < _BlendRangeV)
                    alpha *= smoothstep(0.0f, _BlendRangeV, mappedUV.y);
                else if (mappedUV.y > (1.0f - _BlendRangeV))
                    alpha *= smoothstep(1.0f, 1.0f - _BlendRangeV, mappedUV.y);

                float4 color = _BaseMap.Sample(sampler_BaseMap, mappedUV);
                color.a *= alpha;
                return color;
            }
            ENDHLSL
        }
    }
}