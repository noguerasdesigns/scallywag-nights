// Lit windows, drawn additively over the facade (port of the Three.js game's ARCH window shader).
// Every building gets its own look from its seed (uv2.x = district + seed, uv2.y = height): a light palette
// (warm, cool, gold, teal, rose, blue, sodium, mint), its own share of occupied rooms, whole floors or stacks
// that are lit together, curtains and blinds, and a fifth of the rooms switch on and off over time.
// uv is in metres along the wall (x) and above the ground floor (y); floors are 3 m.
Shader "ScallywagNights/WindowGlow"
{
    Properties
    {
        _Bay ("Bay width (m)", Float) = 3
        _Win ("Window x0 x1 y0 y1 (m)", Vector) = (0.8, 2.2, 0.95, 2.4)
        _Room ("Bays per room", Float) = 1
        _Gain ("Brightness (nits)", Float) = 2.4
        _Tint ("Window tint", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" "Queue" = "Transparent-20" "RenderType" = "Transparent" }
        Pass
        {
            Name "ForwardOnly"
            Tags { "LightMode" = "ForwardOnly" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Back
            Offset -1, -1

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"

            float _Bay, _Room, _Gain;
            float4 _Win, _Tint;

            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float2 bld : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.positionCS = TransformWorldToHClip(TransformObjectToWorld(v.positionOS));
                o.uv = v.uv; o.bld = v.uv2;
                return o;
            }

            float h1(float n) { return frac(sin(n * 127.1) * 43758.5453); }
            float h2(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float3 palette(float k)
            {
                // warm, cool, gold, teal, rose, blue, sodium, mint
                if (k < 1) return float3(1.00, 0.78, 0.50);
                if (k < 2) return float3(0.80, 0.90, 1.00);
                if (k < 3) return float3(1.00, 0.84, 0.42);
                if (k < 4) return float3(0.45, 0.95, 0.90);
                if (k < 5) return float3(1.00, 0.55, 0.70);
                if (k < 6) return float3(0.45, 0.62, 1.00);
                if (k < 7) return float3(1.00, 0.62, 0.28);
                return float3(0.60, 1.00, 0.78);
            }

            float4 frag(Varyings i) : SV_Target
            {
                float seed = frac(i.bld.x), zone = floor(i.bld.x + 0.001);
                float u = i.uv.x, v = i.uv.y;
                float c = floor(u / _Bay), fx = u - c * _Bay, f = floor(v / 3.0), fy = v - f * 3.0;
                float room = floor(c / _Room);
                // window rectangle with soft edges; fades to an average far away so it never sparkles
                float e = 0.05;
                float inWin = smoothstep(_Win.x, _Win.x + e, fx) * smoothstep(_Win.y, _Win.y - e, fx) * smoothstep(_Win.z, _Win.z + e, fy) * smoothstep(_Win.w, _Win.w - e, fy);
                float lod = saturate((fwidth(u / _Bay) + fwidth(v / 3.0)) * 1.4 - 0.25);
                float cover = (_Win.y - _Win.x) / _Bay * (_Win.w - _Win.z) / 3.0;

                // building character
                float occ = lerp(0.10, 0.46, h1(seed * 7.3 + 1.0));
                occ *= zone == 3 ? 0.55 : zone == 6 ? 0.4 : zone == 1 ? 1.15 : 1.0;
                float pal = floor(h1(seed * 11.7 + 3.0) * 8.0);
                float3 tint = palette(zone == 3 || zone == 5 ? (h1(seed * 3.1) < 0.7 ? 6.0 : 0.0) : pal);
                float grouping = h1(seed * 5.9 + 2.0);

                float a = h2(float2(room, f) + seed * 37.0), a2 = h2(float2(room + 17.0, f - 9.0) + seed * 13.0);
                // a fifth of the rooms change state every minute or two
                float slot = floor(_Time.y / (50.0 + a2 * 90.0) + a * 9.0);
                float on = h2(float2(a * 91.3, a2 * 57.7) + (frac(a * 91.3) < 0.22 ? slot * 0.37 : 0.0)) < occ ? 1.0 : 0.0;
                // offices light whole floors; towers light vertical stacks
                if (grouping < 0.33) on = max(on, h1(f * 3.7 + seed * 91.0) < occ * 0.55 ? 0.85 : 0.0);
                else if (grouping < 0.55) on = max(on, h1(room * 2.3 + seed * 53.0) < occ * 0.35 ? 0.8 : 0.0);

                // inside the room: warm lamp or the building's colour, brighter near the ceiling, curtains, blinds
                float3 col = lerp(tint, float3(1.0, 0.86, 0.66), step(0.55, a2) * 0.7);
                if (a2 > 0.93) col = float3(0.4, 0.55, 1.0);                       // a television
                float wu = saturate((fx - _Win.x) / max(0.01, _Win.y - _Win.x)), wv = saturate((fy - _Win.z) / max(0.01, _Win.w - _Win.z));
                float shade = 0.45 + 0.55 * wv;
                float curtain = a * 0.45 * step(0.5, h1(a * 71.0));
                if (wu < curtain || wu > 1.0 - curtain * 0.7) shade *= 0.35;
                if (h1(a2 * 43.0) < 0.25) shade *= 0.6 + 0.4 * step(0.5, frac(fy * 9.0));
                float level = on * (0.45 + 0.55 * a);
                if (zone == 1 || zone == 2 || zone == 4)
                {
                    // Vary the illumination within each room so a lit facade reads as interiors
                    // behind glass. Fade small features into the existing distant average.
                    float fixtureX = lerp(0.24, 0.76, a2);
                    float2 fromFixture = (float2(wu, wv) - float2(fixtureX, 0.9)) * float2(1.8, 2.6);
                    float fixture = exp(-dot(fromFixture, fromFixture) * 3.6);
                    float furnitureHeight = lerp(0.12, 0.29, a);
                    float furnitureWidth = lerp(0.18, 0.42, a2);
                    float furniture = (1.0 - smoothstep(furnitureHeight, furnitureHeight + 0.045, wv)) *
                        (1.0 - smoothstep(furnitureWidth, furnitureWidth + 0.065, abs(wu - fixtureX)));
                    shade *= (0.54 + fixture * 0.48) * (1.0 - furniture * 0.44);
                    float3 ceilingColor = zone == 2 ? float3(0.86, 0.92, 1.0) : float3(1.0, 0.87, 0.70);
                    col = lerp(col, ceilingColor, 0.26);
                }

                float3 near = col * level * shade * inWin;
                float3 far = lerp(tint, float3(1.0, 0.86, 0.66), 0.35) * occ * cover * 0.55;
                float3 rgb = lerp(near, far, lod) * _Tint.rgb * _Gain * GetCurrentExposureMultiplier();
                return float4(rgb, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
