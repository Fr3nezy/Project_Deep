// Vetro CRT del display del casco, davanti alla UI del menu. Un solo quad: scurisce ciò che ha dietro (righe, ombra del
// telaio) con l'alpha e ci somma i riflessi con il colore. Niente curvatura: il cursore deve coincidere con le voci.
// I valori per istanza (_Reveal, _Strength, _Clock) li scrive HelmetDisplay.
Shader "Deeplonauts/HelmetScreenGlass"
{
    Properties
    {
        _Glow ("Fondo acceso dei fosfori", Color) = (0.05, 0.036, 0.018, 1)
        _LineCount ("Righe sull'altezza", Float) = 270
        _Lines ("Forza delle righe", Range(0, 1)) = 0.22
        _Roll ("Banda che scorre", Range(0, 0.3)) = 0.05
        _Shade ("Ombra del telaio", Range(0, 1)) = 0.6
        _ShadeWidth ("Larghezza ombra (parte dell'altezza)", Range(0.01, 0.4)) = 0.09
        [HDR] _Reflection ("Riflesso", Color) = (0.1, 0.1, 0.09, 1)
        _Parallax ("Scorrimento del riflesso", Range(0, 2)) = 0.6
        _Rim ("Riflesso di taglio", Range(0, 1)) = 0.25
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+50" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend One SrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Glow;
                half4 _Reflection;
                float _LineCount;
                half _Lines, _Roll, _Shade, _ShadeWidth, _Parallax, _Rim;
                float _Reveal, _Strength, _Clock;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 viewOS : TEXCOORD1; };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);
                o.uv = input.uv;
                float3 view = GetWorldSpaceViewDir(ws);
                o.viewOS = float3(dot(view, normalize(unity_ObjectToWorld._m00_m10_m20)),
                                  dot(view, normalize(unity_ObjectToWorld._m01_m11_m21)),
                                  dot(view, normalize(unity_ObjectToWorld._m02_m12_m22)));
                return o;
            }

            // Rettangolo sfumato, centrato in c e largo s.
            half Box(float2 p, float2 c, float2 s, float soft)
            {
                float2 d = smoothstep(s + soft, s - soft, abs(p - c));
                return d.x * d.y;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                clip(_Reveal - i.uv.y);
                float2 p = float2(i.uv.x * (16.0 / 9.0), i.uv.y);

                // Righe: spariscono prima di diventare più fitte dei pixel.
                float row = i.uv.y * _LineCount;
                half visible = saturate(2.0 - fwidth(row) * 4.0);
                half dark = _Lines * visible * (0.5 - 0.5 * cos(row * TWO_PI));
                half roll = _Roll * smoothstep(0.75, 1.0, frac(i.uv.y + _Clock * 0.07));

                // Ombra del telaio: lo schermo sta sotto il bordo.
                float2 edge = min(p, float2(16.0 / 9.0, _Reveal) - p);
                half shade = 1.0 - _Shade * exp(-min(edge.x, edge.y) / _ShadeWidth * 2.5);
                half keep = (1.0 - dark) * (1.0 - roll) * shade;

                // Riflesso: una finestra a due ante in alto a sinistra, inclinata. Scorre con l'angolo di vista.
                float3 v = normalize(i.viewOS);
                float2 r = p - v.xy / max(abs(v.z), 0.2) * _Parallax;
                r.x += r.y * 0.45;
                half window = Box(r, float2(0.66, 0.8), float2(0.2, 0.42), 0.1) + 0.6 * Box(r, float2(1.08, 0.8), float2(0.12, 0.42), 0.1);
                window *= i.uv.y * i.uv.y;
                half rim = _Rim * pow(1.0 - abs(v.z), 2.0);

                half3 add = _Glow.rgb * keep + _Reflection.rgb * (window + rim);
                return half4(add * _Strength, lerp(1.0, keep, _Strength));
            }
            ENDHLSL
        }
    }
}
