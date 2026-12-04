Shader "MUD.Modules.Grids/GridHighlightArcLength"
{
    Properties
    {
        _OutlineColor ("Outline Color", Color) = (0.2, 0.65, 1, 1)
        _OutlineWidthPixels ("Outline Width (Pixels)", Float) = 2
        _OutlineDashEnabled ("Outline Dash Enabled", Float) = 0
        _OutlineDashLength ("Outline Dash Length (px)", Float) = 6
        _OutlineDashGap ("Outline Dash Gap (px)", Float) = 4
        _OutlineDashOffset ("Outline Dash Offset (px)", Float) = 0
        _OutlineDashAnimate ("Outline Dash Animate", Float) = 0
        _OutlineDashSpeed ("Outline Dash Speed (px/s)", Float) = 12
        _OutlineDashClockwise ("Outline Dash Clockwise", Float) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        Pass
        {
            Name "GridHighlightArcLengthPass"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _OutlineColor;
                float _OutlineWidthPixels;
                float _OutlineDashEnabled;
                float _OutlineDashLength;
                float _OutlineDashGap;
                float _OutlineDashOffset;
                float _OutlineDashAnimate;
                float _OutlineDashSpeed;
                float _OutlineDashClockwise;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL; // xy = offset direction in world XY, z unused
                float2 uv : TEXCOORD0;    // x = arcLengthWorld, y = side (+1/-1)
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 worldPos : TEXCOORD0;
                float arcLengthWorld : TEXCOORD1;
                float side : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.positionOS.xyz);
                float2 offsetDir = input.normalOS.xy;

                float4 clip = TransformWorldToHClip(world);
                // Clip units per pixel (assumes axis-aligned 2D view).
                float2 pixelToClip = (2.0 / max(_ScreenParams.xy, float2(1.0, 1.0))) * clip.w;
                float halfWidth = max(_OutlineWidthPixels, 0.0) * 0.5;
                float side = input.uv.y;
                clip.xy += offsetDir * halfWidth * pixelToClip * side;

                output.positionCS = clip;
                output.worldPos = world.xy;
                output.arcLengthWorld = input.uv.x;
                output.side = side;
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float4 c = _OutlineColor;
                float halfWidth = max(_OutlineWidthPixels, 0.0) * 0.5;

                // Edge AA based on side distance.
                float aa = max(fwidth(input.side * halfWidth), 0.75);
                float edgeDist = abs(input.side) * halfWidth;
                c.a *= 1.0 - smoothstep(halfWidth - aa, halfWidth + aa, edgeDist);

                if (_OutlineDashEnabled > 0.5)
                {
                    float2 fw = fwidth(input.worldPos);
                    float pxPerWorld = 1.0 / max(max(fw.x, fw.y), 0.00001);
                    float arcLengthPx = input.arcLengthWorld * pxPerWorld;

                    float dashLen = max(_OutlineDashLength, 0.1);
                    float gapLen = max(_OutlineDashGap, 0.1);
                    float period = dashLen + gapLen;
                    float dirSign = (_OutlineDashClockwise > 0.5) ? -1.0 : 1.0;
                    float anim = (_OutlineDashAnimate > 0.5) ? (_Time.y * abs(_OutlineDashSpeed) * dirSign) : 0.0;
                    float phase = frac((arcLengthPx + _OutlineDashOffset + anim) / period);
                    if (phase >= (dashLen / period))
                        discard;
                }

                if (c.a <= 0.001)
                    discard;
                return c;
            }
            ENDHLSL
        }
    }
}
