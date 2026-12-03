// Scansione del sonar a schermo intero: dalla profondità ricostruisce la posizione nel mondo di ogni pixel e
// colora l'anello che si allarga dalla sorgente (bordo netto davanti, coda che sfuma dietro) con una griglia in
// coordinate mondo, indipendente dalla topologia delle mesh. Additivo, prima del post-processing (bloom e nebbia).
// Parametri globali scritti da Deeploration.Environment.SonarPing, disegnato da Deeploration.Rendering.SonarScanFeature.
Shader "Hidden/Deeplonauts/SonarScan"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off

        Pass
        {
            Name "SonarScan"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float4 _SonarCenter;  // xyz: sorgente, w: raggio attuale del fronte (m)
            float4 _SonarColor;   // rgb: colore, a: intensità
            float4 _SonarShape;   // x: spessore della coda (m), y: spessore del bordo (m), z: distanza massima dalla camera (m)
            float4 _SonarGrid;    // x: passo (m), y: spessore delle linee (frazione del passo), z: quantità della griglia, w: quantità della coda piena

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                half4 original = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
                if (_SonarColor.a <= 0.0) return original;

                float rawDepth = SampleSceneDepth(uv);
                #if UNITY_REVERSED_Z
                if (rawDepth <= 0.0) return original; // cielo/acqua aperta
                #else
                rawDepth = lerp(UNITY_NEAR_CLIP_VALUE, 1, rawDepth);
                if (rawDepth >= 1.0) return original;
                #endif
                float3 world = ComputeWorldSpacePosition(uv, rawDepth, UNITY_MATRIX_I_VP);

                float d = distance(world, _SonarCenter.xyz);
                float behind = _SonarCenter.w - d;             // > 0 dentro il fronte
                float tail = _SonarShape.x;
                if (behind < -_SonarShape.y || behind > tail) return original;

                // Bordo d'attacco netto e coda che si spegne verso la sorgente.
                float edge = exp(-abs(behind) / max(_SonarShape.y, 0.01));
                float trail = behind > 0.0 ? pow(1.0 - behind / tail, 2.0) : 0.0;

                // Griglia in coordinate mondo; le linee dell'asse lungo la normale riempirebbero la faccia: pesate via.
                float3 n = abs(normalize(cross(ddy(world), ddx(world))));
                float3 g = frac(world / max(_SonarGrid.x, 0.05));
                float3 dist = min(g, 1.0 - g);
                float3 w = fwidth(world / max(_SonarGrid.x, 0.05)) + _SonarGrid.y;
                float3 lines = 1.0 - smoothstep(_SonarGrid.y * 0.5, w, dist);
                lines *= saturate(1.0 - n * 1.2);
                float grid = saturate(max(lines.x, max(lines.y, lines.z)));

                float fade = 1.0 - saturate(distance(world, GetCameraPositionWS()) / max(_SonarShape.z, 1.0));
                // Coda: tinge verso il colore (funziona anche con colori scuri, es. cabernet). Bordo: luce sommata, l'alpha ne è l'intensità.
                float stain = saturate(trail * (_SonarGrid.w + grid * _SonarGrid.z) * fade);
                float3 rgb = lerp(original.rgb, _SonarColor.rgb, stain);
                rgb += _SonarColor.rgb * (_SonarColor.a * 1.5 * edge * fade);
                return half4(rgb, original.a);
            }
            ENDHLSL
        }
    }
}
