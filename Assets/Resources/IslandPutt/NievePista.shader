Shader "IslandPutt/Nieve en pista"
{
    Properties { _Tiempo ("Tiempo", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off
            Offset -1, -1
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Tiempo;
            CBUFFER_END

            struct Input { float3 position : POSITION; float3 normal : NORMAL; };
            struct Output
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                float up : TEXCOORD1;
                half fog : TEXCOORD2;
            };

            Output Vert(Input v)
            {
                Output o;
                o.world = TransformObjectToWorld(v.position);
                o.position = TransformWorldToHClip(o.world);
                o.up = TransformObjectToWorldNormal(v.normal).y;
                o.fog = ComputeFogFactor(o.position.z);
                return o;
            }

            float RandomCell(float2 p)
            {
                // Integer hash shared with SnowCourse so physics and rendering agree.
                uint h = asuint((int)p.x) * 73856093u ^ asuint((int)p.y) * 19349663u;
                h = (h ^ (h >> 16)) * 0x7feb352du;
                h = (h ^ (h >> 15)) * 0x846ca68bu;
                return ((h ^ (h >> 16)) & 65535u) / 65535.0;
            }

            float DriftNoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(RandomCell(i), RandomCell(i + float2(1,0)), f.x),
                            lerp(RandomCell(i + float2(0,1)), RandomCell(i + 1), f.x), f.y);
            }

            half4 Frag(Output i) : SV_Target
            {
                float2 p = i.world.xz;
                float grain = DriftNoise(p * 2.1);
                float field = .66 * DriftNoise(p * .24) + .24 * DriftNoise(p * .71) + .10 * grain;
                float phase = _Tiempo * .15708 + 1.6 * (DriftNoise(p * .035) - .5);
                float depth = .57 * (.5 - .5 * cos(phase));
                float cover = smoothstep(field - .08, field + .09, depth);
                cover *= smoothstep(.25, .7, i.up) * smoothstep(0, .12, depth);
                half3 snow = lerp(half3(.63,.76,.85), half3(.91,.96,1), cover) * (.94 + .06 * grain);
                return half4(MixFog(snow, i.fog), .87 * cover);
            }
            ENDHLSL
        }
    }
}
