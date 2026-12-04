// Niebla baja que se arrastra sobre el suelo del cementerio, de derecha a izquierda.
// NO es un efecto de pantalla: se dibuja sobre varias capas horizontales (quads apilados) que el script
// S9_Niebla crea encima de cada Plane. Asi la niebla existe en el mundo, solo arriba del piso.
// - El patron es ruido (fbm) en coordenadas de MUNDO: las dos manzanas se ven continuas.
// - Mas densa abajo y se desvanece con la altura (_Altura).
// - Se suaviza donde toca paredes/piedras usando la profundidad de la escena (sin lineas duras).
Shader "Custom/NieblaSuelo"
{
    Properties
    {
        _Color ("Color de la niebla", Color) = (0.75, 0.8, 0.85, 1)
        _Velocidad ("Velocidad (unidades/seg, + = hacia la izquierda)", Range(-5, 5)) = 0.4
        _Densidad ("Densidad", Range(0, 1)) = 0.6
        _Escala ("Tamano de los bancos de niebla", Range(0.01, 1)) = 0.15
        _Altura ("Altura de la niebla", Range(0.1, 5)) = 1.2
        _Suelo ("Altura del suelo (mundo, lo pone el script)", Float) = 0
        _Suavizado ("Suavizado contra objetos", Range(0.01, 2)) = 0.5
        _Capas ("Numero de capas (lo pone el script)", Float) = 8
    }
    SubShader
    {
        // antes que los demas transparentes (sprites): se dibuja despues de lo opaco (respeta paredes)
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-50" "RenderType"="Transparent" "IgnoreProjector"="True" }

        Pass
        {
            Name "Niebla"
            Cull Off
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float  _Velocidad;
                float  _Densidad;
                float  _Escala;
                float  _Altura;
                float  _Suelo;
                float  _Suavizado;
                float  _Capas;
            CBUFFER_END

            struct Attributes { float4 posOS : POSITION; };
            struct Varyings
            {
                float4 posCS     : SV_POSITION;
                float3 posWS     : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
            };

            // ---------- ruido ----------
            float hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            // value noise suave (interpolacion cubica entre 4 esquinas)
            float ruido(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = hash(i);
                float b = hash(i + float2(1, 0));
                float c = hash(i + float2(0, 1));
                float d = hash(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            // fbm: varias octavas de ruido, cada una mas chica y mas rapida (se ve como humo)
            float fbm(float2 p, float t)
            {
                float v = 0.0, amp = 0.5;
                for (int k = 0; k < 4; k++)
                {
                    v += amp * ruido(p + float2(t * (1.0 + 0.35 * k), 0.0));
                    p = p * 2.03 + float2(17.1, 9.2);
                    amp *= 0.5;
                }
                return v;
            }

            Varyings vert (Attributes v)
            {
                Varyings o;
                o.posWS = TransformObjectToWorld(v.posOS.xyz);
                o.posCS = TransformWorldToHClip(o.posWS);
                o.screenPos = ComputeScreenPos(o.posCS);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                // 0 en el piso, 1 en el techo de la niebla
                float h = saturate((i.posWS.y - _Suelo) / _Altura);

                // desplazamiento en X con el tiempo: sumar a la coordenada hace que el patron viaje hacia -X (izquierda)
                float t = _Time.y * _Velocidad * _Escala;
                float2 uv = i.posWS.xz * _Escala;
                uv += float2(0.0, h * 1.7);                       // cada capa un poco distinta (no se ven copias)
                float n = fbm(uv, t);
                n = smoothstep(0.3, 0.85, n);                     // bancos de niebla con huecos entre ellos

                // mas densa abajo, se desvanece hacia arriba
                float alturaFade = (1.0 - h) * (1.0 - h);

                // suavizado donde la capa atraviesa paredes/piedras: compara con la profundidad de la escena
                float2 suv = i.screenPos.xy / i.screenPos.w;
                float escena = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                float yo = i.screenPos.w;                         // profundidad (eye) de este pixel de niebla
                float contacto = saturate((escena - yo) / _Suavizado);

                // densidad total repartida entre las capas (cambiar # de capas no cambia lo espesa que se ve)
                float total = saturate(n * alturaFade * _Densidad);
                float a = 1.0 - pow(1.0 - total, 1.0 / max(_Capas, 1.0));

                return half4(_Color.rgb, a * contacto * _Color.a);
            }
            ENDHLSL
        }
    }
}
