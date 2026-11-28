// The glass of an old television, drawn over the finished picture at full screen sharpness.
// One full-screen quad that multiplies what is under it (0.5 = unchanged, brighter = brighter):
//  - scanlines that bow with the curve of the tube, bright in the middle and dark between;
//  - a red/green/blue phosphor stripe mask;
//  - dark, rounded corners and a black rounded edge like the tube's bezel;
//  - a soft band rolling down the screen, a slight mains flicker and a little grain.
// Driven by CrtScreen.cs.
Shader "Retro/CRT Glass"
{
    Properties
    {
        _Lines ("Scanlines down the screen", Float) = 240
        _LineDark ("Scanline darkness", Range(0, 1)) = 0.6
        _LineGlow ("Scanline centre boost", Range(0, 1)) = 0.35
        _Mask ("Phosphor stripe strength", Range(0, 1)) = 0.22
        _Curve ("Tube curve", Range(0, 0.3)) = 0.09
        _Corner ("Corner darkness", Range(0, 2)) = 0.9
        _Band ("Rolling band", Range(0, 0.5)) = 0.07
        _Flicker ("Flicker", Range(0, 0.2)) = 0.025
        _Grain ("Grain", Range(0, 0.3)) = 0.06
        _Clock ("Clock (set by script)", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Overlay" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        ZWrite Off ZTest Always Cull Off
        Blend DstColor SrcColor      // result = picture * this * 2

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float _Lines, _LineDark, _LineGlow, _Mask, _Curve, _Corner, _Band, _Flicker, _Grain, _Clock;

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            half4 frag(Varyings i) : SV_Target
            {
                // -1..1 across the screen, bulged like the face of a tube.
                float2 c = i.uv * 2 - 1;
                float2 bulge = c * (1 + _Curve * float2(c.y * c.y, c.x * c.x));

                // Scanlines follow the bulge, so they bow towards the edges.
                float row = (bulge.y * 0.5 + 0.5) * _Lines;
                float beam = 0.5 + 0.5 * cos(row * 6.2831853);
                beam = beam * beam;
                float light = lerp(1 - _LineDark, 1 + _LineGlow, beam);

                // Phosphor stripes: every third screen pixel leans red, green or blue.
                float stripe = fmod(floor(i.positionCS.x), 3);
                float3 mask = float3(stripe == 0, stripe == 1, stripe == 2);
                float3 col = light * lerp(float3(1, 1, 1), 0.55 + mask * 1.35, _Mask);

                // A soft bright band rolling slowly down, mains flicker, grain.
                float band = frac(i.uv.y + _Clock * 0.13);
                col *= 1 + _Band * smoothstep(0.12, 0, abs(band - 0.5));
                col *= 1 + _Flicker * sin(_Clock * 55);
                float2 cell = floor(i.positionCS.xy * 0.5);
                col *= 1 + _Grain * (Hash(cell + floor(_Clock * 30) * 17.3) - 0.5);

                // Darker towards the corners, then the black rounded edge of the tube.
                float2 a = abs(bulge);
                col *= saturate(1 - _Corner * (pow(a.x, 4) + pow(a.y, 4)) * 0.5);
                float2 q = a - (1 - 0.08);
                float edge = length(max(q, 0)) - 0.08;       // rounded rectangle
                col *= smoothstep(0.012, -0.012, edge);

                return half4(col * 0.5, 1);
            }
            ENDHLSL
        }
    }
}
