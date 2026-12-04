Shader "MUD.Modules.Grids/GridHighlightSdf"
{
    Properties
    {
        _MaskTex ("Mask Texture", 2D) = "white" {}
        _FillColor ("Fill Color", Color) = (0.2, 0.65, 1, 0.25)
        _OutlineColor ("Outline Color", Color) = (0.2, 0.65, 1, 1)
        _OutlineWidthPixels ("Outline Width (Pixels)", Float) = 2
        _OutlineCornerStyle ("Outline Corner Style (0=Round,1=Chamfer,2=Square)", Float) = 0
        _OutlineCornerRadius ("Outline Corner Radius (px)", Float) = 0
        _FillEnabled ("Fill Enabled", Float) = 1
        _OutlineEnabled ("Outline Enabled", Float) = 1
        _OutlineDashEnabled ("Outline Dash Enabled", Float) = 0
        _OutlineDashLength ("Outline Dash Length (px)", Float) = 6
        _OutlineDashGap ("Outline Dash Gap (px)", Float) = 4
        _OutlineDashOffset ("Outline Dash Offset (px)", Float) = 0
        _OutlineDashAnimate ("Outline Dash Animate", Float) = 0
        _OutlineDashSpeed ("Outline Dash Speed (px/s)", Float) = 12
        _OutlineDashClockwise ("Outline Dash Clockwise", Float) = 1
        _GridOrigin ("Grid Origin", Vector) = (0, 0, 0, 0)
        _CellSize ("Cell Size", Vector) = (1, 1, 0, 0)
        _MaskOriginCell ("Mask Origin Cell", Vector) = (0, 0, 0, 0)
        _MaskSize ("Mask Size", Vector) = (1, 1, 1, 1)
        _BoundsMin ("Bounds Min", Vector) = (0, 0, 0, 0)
        _BoundsMax ("Bounds Max", Vector) = (1, 1, 0, 0)
        _UseBounds ("Use Bounds", Float) = 0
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
            Name "GridHighlightSdfPass"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MaskTex);
            SAMPLER(sampler_MaskTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _FillColor;
                float4 _OutlineColor;
                float _OutlineWidthPixels;
                float _OutlineCornerStyle;
                float _OutlineCornerRadius;
                float _FillEnabled;
                float _OutlineEnabled;
                float _OutlineDashEnabled;
                float _OutlineDashLength;
                float _OutlineDashGap;
                float _OutlineDashOffset;
                float _OutlineDashAnimate;
                float _OutlineDashSpeed;
                float _OutlineDashClockwise;
                float4 _GridOrigin;
                float4 _CellSize;
                float4 _MaskOriginCell;
                float4 _MaskSize;
                float4 _BoundsMin;
                float4 _BoundsMax;
                float _UseBounds;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 worldPos : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(world);
                output.worldPos = world.xy;
                return output;
            }

            float SampleMask(int2 maskPixel)
            {
                if (maskPixel.x < 0 || maskPixel.y < 0 || maskPixel.x >= (int)_MaskSize.x || maskPixel.y >= (int)_MaskSize.y)
                    return 0.0;
                float2 uv = (float2(maskPixel) + 0.5) * _MaskSize.zw;
                return SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, uv).r;
            }

            float CornerDistance(float2 d, float cornerStyle, float radiusPx, float outlineW)
            {
                d = abs(d);
                float dSquare = max(d.x, d.y);
                if (cornerStyle > 1.5) // Square
                    return dSquare;
                float r = radiusPx > 0.01 ? radiusPx : outlineW;
                float t = saturate(r / max(outlineW, 0.001));
                if (cornerStyle > 0.5) // Chamfer
                {
                    float dChamfer = max(d.x, d.y) + (sqrt(2.0) - 1.0) * min(d.x, d.y);
                    return lerp(dSquare, dChamfer, t);
                }
                return lerp(dSquare, length(d), t); // Round
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float2 worldPos = input.worldPos;

                if (_UseBounds > 0.5)
                {
                    if (worldPos.x < _BoundsMin.x || worldPos.y < _BoundsMin.y ||
                        worldPos.x > _BoundsMax.x || worldPos.y > _BoundsMax.y)
                        discard;
                }

                float2 cellSize = max(_CellSize.xy, float2(0.0001, 0.0001));
                float2 pixelWorld = float2(
                    max(fwidth(worldPos.x), 0.00001),
                    max(fwidth(worldPos.y), 0.00001)
                );
                float2 gridEps = pixelWorld / cellSize * 0.01;
                float2 gridCoord = (worldPos - _GridOrigin.xy) / cellSize;
                float2 gridCoordAdjusted = gridCoord - gridEps;
                int2 cell = (int2)floor(gridCoordAdjusted);
                int2 maskPixel = cell - (int2)_MaskOriginCell.xy;

                float occupied = SampleMask(maskPixel);
                float2 outlineWorld = pixelWorld * max(_OutlineWidthPixels, 0.0);

                bool up = SampleMask(maskPixel + int2(0, 1)) > 0.5;
                bool down = SampleMask(maskPixel + int2(0, -1)) > 0.5;
                bool left = SampleMask(maskPixel + int2(-1, 0)) > 0.5;
                bool right = SampleMask(maskPixel + int2(1, 0)) > 0.5;

                float2 cellFrac = frac(gridCoordAdjusted);
                float distLeft = cellFrac.x * cellSize.x;
                float distRight = (1.0 - cellFrac.x) * cellSize.x;
                float distBottom = cellFrac.y * cellSize.y;
                float distTop = (1.0 - cellFrac.y) * cellSize.y;

                bool nearLeft = distLeft <= outlineWorld.x;
                bool nearRight = distRight <= outlineWorld.x;
                bool nearBottom = distBottom <= outlineWorld.y;
                bool nearTop = distTop <= outlineWorld.y;

                int edgeType = 0;
                bool outlineEdge = false;
                float edgeDist = 1e6;

                if (occupied > 0.5)
                {
                    if (!left && nearLeft) { edgeType = 3; edgeDist = min(edgeDist, distLeft); }
                    if (!right && nearRight) { edgeType = 4; edgeDist = min(edgeDist, distRight); }
                    if (!down && nearBottom) { edgeType = 2; edgeDist = min(edgeDist, distBottom); }
                    if (!up && nearTop) { edgeType = 1; edgeDist = min(edgeDist, distTop); }
                    outlineEdge = edgeType != 0;

                    if (!outlineEdge)
                    {
                        bool upLeft = SampleMask(maskPixel + int2(-1, 1)) > 0.5;
                        bool upRight = SampleMask(maskPixel + int2(1, 1)) > 0.5;
                        bool downLeft = SampleMask(maskPixel + int2(-1, -1)) > 0.5;
                        bool downRight = SampleMask(maskPixel + int2(1, -1)) > 0.5;
                        bool concave = false;
                        bool cornerVertical = false;
                        float outlineW = max(outlineWorld.x, outlineWorld.y);
                        if (up && left && !upLeft && nearTop && nearLeft)
                        {
                            float cDist = CornerDistance(float2(distLeft, distTop), _OutlineCornerStyle, _OutlineCornerRadius, outlineW);
                            if (cDist <= outlineW) { concave = true; cornerVertical = (distLeft / max(outlineWorld.x, 0.00001)) <= (distTop / max(outlineWorld.y, 0.00001)); edgeType = cornerVertical ? 3 : 1; edgeDist = cDist; }
                        }
                        else if (up && right && !upRight && nearTop && nearRight)
                        {
                            float cDist = CornerDistance(float2(distRight, distTop), _OutlineCornerStyle, _OutlineCornerRadius, outlineW);
                            if (cDist <= outlineW) { concave = true; cornerVertical = (distRight / max(outlineWorld.x, 0.00001)) <= (distTop / max(outlineWorld.y, 0.00001)); edgeType = cornerVertical ? 4 : 1; edgeDist = cDist; }
                        }
                        else if (down && left && !downLeft && nearBottom && nearLeft)
                        {
                            float cDist = CornerDistance(float2(distLeft, distBottom), _OutlineCornerStyle, _OutlineCornerRadius, outlineW);
                            if (cDist <= outlineW) { concave = true; cornerVertical = (distLeft / max(outlineWorld.x, 0.00001)) <= (distBottom / max(outlineWorld.y, 0.00001)); edgeType = cornerVertical ? 3 : 2; edgeDist = cDist; }
                        }
                        else if (down && right && !downRight && nearBottom && nearRight)
                        {
                            float cDist = CornerDistance(float2(distRight, distBottom), _OutlineCornerStyle, _OutlineCornerRadius, outlineW);
                            if (cDist <= outlineW) { concave = true; cornerVertical = (distRight / max(outlineWorld.x, 0.00001)) <= (distBottom / max(outlineWorld.y, 0.00001)); edgeType = cornerVertical ? 4 : 2; edgeDist = cDist; }
                        }
                        outlineEdge = concave;
                    }
                }
                else
                {
                    if (up && nearTop) { edgeType = 2; edgeDist = min(edgeDist, distTop); }
                    if (down && nearBottom) { edgeType = 1; edgeDist = min(edgeDist, distBottom); }
                    if (left && nearLeft) { edgeType = 4; edgeDist = min(edgeDist, distLeft); }
                    if (right && nearRight) { edgeType = 3; edgeDist = min(edgeDist, distRight); }
                    outlineEdge = edgeType != 0;
                    if (!outlineEdge)
                    {
                        bool upLeft = SampleMask(maskPixel + int2(-1, 1)) > 0.5;
                        bool upRight = SampleMask(maskPixel + int2(1, 1)) > 0.5;
                        bool downLeft = SampleMask(maskPixel + int2(-1, -1)) > 0.5;
                        bool downRight = SampleMask(maskPixel + int2(1, -1)) > 0.5;
                        bool convexCorner = false;
                        float outlineW = max(outlineWorld.x, outlineWorld.y);
                        if (upLeft && !up && !left && nearTop && nearLeft)
                        {
                            float cDist = CornerDistance(float2(distLeft, distTop), _OutlineCornerStyle, _OutlineCornerRadius, outlineW);
                            if (cDist <= outlineW) { convexCorner = true; edgeType = 1; edgeDist = cDist; }
                        }
                        else if (upRight && !up && !right && nearTop && nearRight)
                        {
                            float cDist = CornerDistance(float2(distRight, distTop), _OutlineCornerStyle, _OutlineCornerRadius, outlineW);
                            if (cDist <= outlineW) { convexCorner = true; edgeType = 2; edgeDist = cDist; }
                        }
                        else if (downLeft && !down && !left && nearBottom && nearLeft)
                        {
                            float cDist = CornerDistance(float2(distLeft, distBottom), _OutlineCornerStyle, _OutlineCornerRadius, outlineW);
                            if (cDist <= outlineW) { convexCorner = true; edgeType = 3; edgeDist = cDist; }
                        }
                        else if (downRight && !down && !right && nearBottom && nearRight)
                        {
                            float cDist = CornerDistance(float2(distRight, distBottom), _OutlineCornerStyle, _OutlineCornerRadius, outlineW);
                            if (cDist <= outlineW) { convexCorner = true; edgeType = 4; edgeDist = cDist; }
                        }
                        outlineEdge = convexCorner;
                    }
                    if (!outlineEdge)
                        discard;
                }

                bool fillEnabled = _FillEnabled > 0.5;
                bool outlineEnabled = _OutlineEnabled > 0.5;
                bool drawOutline = outlineEdge && outlineEnabled;

                if (drawOutline && _OutlineDashEnabled > 0.5)
                {
                    float dashLen = max(_OutlineDashLength, 0.1);
                    float gapLen = max(_OutlineDashGap, 0.1);
                    float period = dashLen + gapLen;
                    float pxPerWorldX = 1.0 / max(fwidth(worldPos.x), 0.00001);
                    float pxPerWorldY = 1.0 / max(fwidth(worldPos.y), 0.00001);
                    float coordCW;
                    if (edgeType == 1) coordCW = worldPos.x * pxPerWorldX;
                    else if (edgeType == 2) coordCW = -worldPos.x * pxPerWorldX;
                    else if (edgeType == 3) coordCW = worldPos.y * pxPerWorldY;
                    else coordCW = -worldPos.y * pxPerWorldY;
                    float dirSign = (_OutlineDashClockwise > 0.5) ? -1.0 : 1.0;
                    float anim = (_OutlineDashAnimate > 0.5) ? (_Time.y * abs(_OutlineDashSpeed) * dirSign) : 0.0;
                    float phase = frac((coordCW + _OutlineDashOffset + anim) / period);
                    if (phase >= (dashLen / period))
                        drawOutline = false;
                }

                float aa = max(pixelWorld.x, pixelWorld.y);
                if (drawOutline)
                {
                    float4 c = _OutlineColor;
                    // Smooth outer edge of outline for SDF mode.
                    float outlineOuter = max(outlineWorld.x, outlineWorld.y);
                    float alpha = 1.0 - smoothstep(outlineOuter - aa, outlineOuter, edgeDist);
                    c.a *= saturate(alpha);
                    return c;
                }
                if (occupied > 0.5 && fillEnabled)
                {
                    float4 c = _FillColor;
                    // Smooth fill edge when outline is disabled.
                    if (!outlineEnabled)
                    {
                        float edge = min(min(distLeft, distRight), min(distTop, distBottom));
                        float a = smoothstep(0.0, aa, edge);
                        c.a *= a;
                    }
                    return c;
                }
                discard;
                return float4(0, 0, 0, 0);
            }

            ENDHLSL
        }
    }
}
