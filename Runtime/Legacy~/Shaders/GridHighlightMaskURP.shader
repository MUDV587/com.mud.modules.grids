Shader "MUD.Modules.Grids/GridHighlightMask"
{
    Properties
    {
        _MaskTex ("Mask Texture", 2D) = "white" {}
        _FillColor ("Fill Color", Color) = (0.2, 0.65, 1, 0.25)
        _OutlineColor ("Outline Color", Color) = (0.2, 0.65, 1, 1)
        _OutlineWidthPixels ("Outline Width (Pixels)", Float) = 2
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
            Name "GridHighlightMaskPass"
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
                float4 _MaskSize; // x=width, y=height, z=1/width, w=1/height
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
                // Bias boundary pixels into the lower cell to avoid 1px seam/gap at exact cell edges.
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

                // Edge type: 0=none, 1=top, 2=bottom, 3=left, 4=right
                int edgeType = 0;
                bool outlineEdge = false;

                if (occupied > 0.5)
                {
                    if (!left && nearLeft) edgeType = 3;
                    if (!right && nearRight) edgeType = 4;
                    if (!down && nearBottom) edgeType = 2;
                    if (!up && nearTop) edgeType = 1;

                    outlineEdge = edgeType != 0;

                    // Concave inner corners (S2): inherit dominant edge phase/direction.
                    if (!outlineEdge)
                    {
                        bool upLeft = SampleMask(maskPixel + int2(-1, 1)) > 0.5;
                        bool upRight = SampleMask(maskPixel + int2(1, 1)) > 0.5;
                        bool downLeft = SampleMask(maskPixel + int2(-1, -1)) > 0.5;
                        bool downRight = SampleMask(maskPixel + int2(1, -1)) > 0.5;

                        bool concave = false;
                        bool cornerVertical = false;
                        if (up && left && !upLeft && nearTop && nearLeft) { concave = true; cornerVertical = (distLeft / max(outlineWorld.x, 0.00001)) <= (distTop / max(outlineWorld.y, 0.00001)); edgeType = cornerVertical ? 3 : 1; }
                        else if (up && right && !upRight && nearTop && nearRight) { concave = true; cornerVertical = (distRight / max(outlineWorld.x, 0.00001)) <= (distTop / max(outlineWorld.y, 0.00001)); edgeType = cornerVertical ? 4 : 1; }
                        else if (down && left && !downLeft && nearBottom && nearLeft) { concave = true; cornerVertical = (distLeft / max(outlineWorld.x, 0.00001)) <= (distBottom / max(outlineWorld.y, 0.00001)); edgeType = cornerVertical ? 3 : 2; }
                        else if (down && right && !downRight && nearBottom && nearRight) { concave = true; cornerVertical = (distRight / max(outlineWorld.x, 0.00001)) <= (distBottom / max(outlineWorld.y, 0.00001)); edgeType = cornerVertical ? 4 : 2; }

                        outlineEdge = concave;
                    }
                }
                else
                {
                    // Outside outline for convex outer corners/edges: draw in empty cells adjacent to occupied cells.
                    if (up && nearTop) edgeType = 2;          // bottom edge of occupied cell above
                    if (down && nearBottom) edgeType = 1;     // top edge of occupied cell below
                    if (left && nearLeft) edgeType = 4;       // right edge of occupied cell left
                    if (right && nearRight) edgeType = 3;     // left edge of occupied cell right

                    outlineEdge = edgeType != 0;

                    if (!outlineEdge)
                    {
                        bool upLeft = SampleMask(maskPixel + int2(-1, 1)) > 0.5;
                        bool upRight = SampleMask(maskPixel + int2(1, 1)) > 0.5;
                        bool downLeft = SampleMask(maskPixel + int2(-1, -1)) > 0.5;
                        bool downRight = SampleMask(maskPixel + int2(1, -1)) > 0.5;

                        bool convexCorner = false;
                        // Use a single edgeType for the whole outside convex corner to avoid a diagonal dash seam.
                        // Pick the incoming CW edge so phase is continuous with that adjacent outside strip.
                        if (upLeft && !up && !left && nearTop && nearLeft) { convexCorner = true; edgeType = 1; }       // top edge (+X) turns to right edge
                        else if (upRight && !up && !right && nearTop && nearRight) { convexCorner = true; edgeType = 2; } // bottom edge (-X) turns to left edge
                        else if (downLeft && !down && !left && nearBottom && nearLeft) { convexCorner = true; edgeType = 3; } // left edge (+Y) turns to top edge
                        else if (downRight && !down && !right && nearBottom && nearRight) { convexCorner = true; edgeType = 4; } // right edge (-Y) turns to bottom edge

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
                    if (edgeType == 1) coordCW = worldPos.x * pxPerWorldX;        // top: CW -> +X
                    else if (edgeType == 2) coordCW = -worldPos.x * pxPerWorldX;   // bottom: CW -> -X
                    else if (edgeType == 3) coordCW = worldPos.y * pxPerWorldY;    // left: CW -> +Y
                    else coordCW = -worldPos.y * pxPerWorldY;                      // right: CW -> -Y

                    // frac((coord + v*t)/period) moves pattern in -v direction; use -1 for +CW flow.
                    float dirSign = (_OutlineDashClockwise > 0.5) ? -1.0 : 1.0;
                    float anim = (_OutlineDashAnimate > 0.5) ? (_Time.y * abs(_OutlineDashSpeed) * dirSign) : 0.0;
                    float phase = frac((coordCW + _OutlineDashOffset + anim) / period);
                    if (phase >= (dashLen / period))
                        drawOutline = false;
                }

                if (drawOutline)
                    return _OutlineColor;
                if (occupied > 0.5 && fillEnabled)
                    return _FillColor;
                discard;
                return float4(0, 0, 0, 0);
            }

            ENDHLSL
        }
    }
}
