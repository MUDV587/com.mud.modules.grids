
Shader "MUD.Modules.Grids/Grid"
{
    Properties
    {
        _MinorColor ("Minor Grid Color", Color) = (0.35, 0.35, 0.35, 0.35)
        _MajorColor ("Major Grid Color", Color) = (0.55, 0.55, 0.55, 0.7)
        _BoundaryColor ("Boundary Color", Color) = (0.9, 0.9, 0.9, 1)

        _MinorWidth ("Minor Line Width (Pixels)", Float) = 1.0
        _MajorWidth ("Major Line Width (Pixels)", Float) = 1.5
        _BoundaryWidth ("Boundary Width (Pixels)", Float) = 2.0

        _GridOrigin ("Grid Origin", Vector) = (0, 0, 0, 0)
        _CellSize ("Cell Size", Vector) = (1, 1, 0, 0)

        _MajorEvery ("Major Line Interval", Float) = 5

        _BoundsMode ("Bounds Mode", Float) = 0
        _BoundsMin ("Bounds Min", Vector) = (0, 0, 0, 0)
        _BoundsMax ("Bounds Max", Vector) = (10, 10, 0, 0)

        _ShowBoundary ("Show Boundary", Float) = 1
        _ShowMajor ("Show Major", Float) = 1
        _MinCellPixelSize ("Min Cell Pixel Size", Float) = 4

        _ShowAxisX ("Show Axis X", Float) = 1
        _ShowAxisY ("Show Axis Y", Float) = 1
        _AxisXWidth ("Axis X Width (Pixels)", Float) = 2.0
        _AxisYWidth ("Axis Y Width (Pixels)", Float) = 2.0
        _AxisXColor ("Axis X Color", Color) = (0.82, 0.26, 0.26, 0.95)
        _AxisYColor ("Axis Y Color", Color) = (0.34, 0.72, 0.36, 0.95)

        _MinorFadeStart ("Minor Fade Start", Float) = 1
        _MinorFadeEnd ("Minor Fade End", Float) = 2
        _MajorFadeStart ("Major Fade Start (0=auto)", Float) = 0
        _MajorFadeEnd ("Major Fade End", Float) = 1

        _ViewCenter ("View Center", Vector) = (0, 0, 0, 0)
        _ViewHalfSize ("View Half Size", Vector) = (10, 10, 0, 0)
        _InfiniteFadeEnabled ("Infinite Fade Enabled", Float) = 1
        _InfiniteFadeStart ("Infinite Fade Start", Float) = 0.85
        _InfiniteFadeEnd ("Infinite Fade End", Float) = 1.05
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
            Name "GridPass"

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM

            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)

                float4 _MinorColor;
                float4 _MajorColor;
                float4 _BoundaryColor;

                float _MinorWidth;
                float _MajorWidth;
                float _BoundaryWidth;

                float4 _GridOrigin;
                float4 _CellSize;

                float _MajorEvery;
                float _BoundsMode;

                float4 _BoundsMin;
                float4 _BoundsMax;

                float _ShowBoundary;
                float _ShowMajor;
                float _MinCellPixelSize;

                float _ShowAxisX;
                float _ShowAxisY;
                float _AxisXWidth;
                float _AxisYWidth;
                float4 _AxisXColor;
                float4 _AxisYColor;

                float _MinorFadeStart;
                float _MinorFadeEnd;
                float _MajorFadeStart;
                float _MajorFadeEnd;

                float4 _ViewCenter;
                float4 _ViewHalfSize;
                float _InfiniteFadeEnabled;
                float _InfiniteFadeStart;
                float _InfiniteFadeEnd;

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

                float3 worldPosition = input.positionOS.xyz;

                output.positionCS =
                    TransformObjectToHClip(worldPosition);

                output.worldPos = worldPosition.xy;

                return output;
            }

            // Ben Golus "Pristine Grid" inspired line AA, adapted for pixel-width lines.
            float2 PristineGrid2D(float2 uv, float2 lineWidthUv)
            {
                lineWidthUv = saturate(lineWidthUv);
                float4 uvDDXY = float4(ddx(uv), ddy(uv));
                float2 uvDeriv = float2(length(uvDDXY.xz), length(uvDDXY.yw));
                uvDeriv = max(uvDeriv, float2(0.000001, 0.000001));

                bool2 invertLine = lineWidthUv > 0.5;
                float2 targetWidth = invertLine ? 1.0 - lineWidthUv : lineWidthUv;
                float2 drawWidth = clamp(targetWidth, uvDeriv, 0.5);
                float2 lineAA = uvDeriv * 1.5;
                float2 gridUV = abs(frac(uv) * 2.0 - 1.0);
                gridUV = invertLine ? gridUV : 1.0 - gridUV;
                float2 grid2 = 1.0 - smoothstep(drawWidth - lineAA, drawWidth + lineAA, gridUV);
                grid2 *= saturate(targetWidth / max(drawWidth, float2(0.000001, 0.000001)));
                grid2 = lerp(grid2, targetWidth, saturate(uvDeriv * 2.0 - 1.0));
                grid2 = invertLine ? 1.0 - grid2 : grid2;
                return grid2;
            }

            float PristineGridUnion(float2 uv, float2 lineWidthUv)
            {
                float2 g = PristineGrid2D(uv, lineWidthUv);
                return max(g.x, g.y);
            }

            // Single line at coordinate == 0 in the given UV space (non-repeating).
            float PristineLine1D(float coord, float lineWidthUv)
            {
                lineWidthUv = saturate(lineWidthUv);
                float uvDeriv = length(float2(ddx(coord), ddy(coord)));
                uvDeriv = max(uvDeriv, 0.000001);

                bool invertLine = lineWidthUv > 0.5;
                float targetWidth = invertLine ? 1.0 - lineWidthUv : lineWidthUv;
                float drawWidth = clamp(targetWidth, uvDeriv, 0.5);
                float lineAA = uvDeriv * 1.5;
                float gridUV = abs(coord * 2.0);
                gridUV = invertLine ? 1.0 - gridUV : gridUV;
                float g = 1.0 - smoothstep(drawWidth - lineAA, drawWidth + lineAA, gridUV);
                g *= saturate(targetWidth / max(drawWidth, 0.000001));
                g = lerp(g, targetWidth, saturate(uvDeriv * 2.0 - 1.0));
                g = invertLine ? 1.0 - g : g;
                return g;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float2 worldPos = input.worldPos;
                float2 cellSize = max(_CellSize.xy, float2(0.0001, 0.0001));
                float2 gridCoord = (worldPos - _GridOrigin.xy) / cellSize;
                float interval = max(_MajorEvery, 1.0);

                float2 pixelWorld = max(fwidth(worldPos), float2(0.000001, 0.000001));
                float2 cellPixels = max(cellSize / pixelWorld, float2(0.000001, 0.000001));
                float minCellPixels = min(cellPixels.x, cellPixels.y);

                float lodMin = max(_MinCellPixelSize, 0.1);
                float minorStart = lodMin * max(_MinorFadeStart, 0.0);
                float minorEnd = lodMin * max(_MinorFadeEnd, minorStart + 0.001);
                float majorStartMul = _MajorFadeStart > 0.0 ? _MajorFadeStart : (1.0 / interval);
                float majorStart = lodMin * majorStartMul;
                float majorEnd = lodMin * max(_MajorFadeEnd, majorStartMul + 0.001);
                float minorFade = smoothstep(minorStart, minorEnd, minCellPixels);
                float majorFade = smoothstep(majorStart, majorEnd, minCellPixels);

                bool finiteGrid = _BoundsMode > 0.5;

                if (finiteGrid)
                {
                    float maxLineWidthPx = max(max(_MinorWidth, _MajorWidth), max(max(_BoundaryWidth, _AxisXWidth), _AxisYWidth));
                    float2 margin = pixelWorld * (maxLineWidthPx * 0.5 + 0.75);
                    bool outside =
                        worldPos.x < _BoundsMin.x - margin.x ||
                        worldPos.y < _BoundsMin.y - margin.y ||
                        worldPos.x > _BoundsMax.x + margin.x ||
                        worldPos.y > _BoundsMax.y + margin.y;
                    if (outside)
                        discard;
                }

                // Minor grid (Pristine Grid AA).
                float2 minorWidthUv = max(_MinorWidth / cellPixels, 0.0);
                float2 minorG = PristineGrid2D(gridCoord, minorWidthUv) * minorFade;

                // Major grid (Pristine Grid AA).
                float2 majorWidthUv = max(_MajorWidth / (cellPixels * interval), 0.0);
                float2 majorG = PristineGrid2D(gridCoord / interval, majorWidthUv) * majorFade;
                if (_ShowMajor < 0.5)
                    majorG = 0.0;

                float2 minCellF = 0.0;
                float2 maxCellF = 0.0;
                if (finiteGrid)
                {
                    minCellF = (_BoundsMin.xy - _GridOrigin.xy) / cellSize;
                    maxCellF = (_BoundsMax.xy - _GridOrigin.xy) / cellSize;
                }

                // Finite edge lines: always visible (major strength) even when not on major interval.
                if (finiteGrid)
                {
                    float2 edgeWidthUv = max(_MajorWidth / cellPixels, 0.0);
                    float edgeX = max(PristineLine1D(gridCoord.x - minCellF.x, edgeWidthUv.x),
                                      PristineLine1D(gridCoord.x - maxCellF.x, edgeWidthUv.x));
                    float edgeY = max(PristineLine1D(gridCoord.y - minCellF.y, edgeWidthUv.y),
                                      PristineLine1D(gridCoord.y - maxCellF.y, edgeWidthUv.y));
                    majorG.x = max(majorG.x, edgeX * majorFade);
                    majorG.y = max(majorG.y, edgeY * majorFade);
                }

                float minorCoverage = max(minorG.x, minorG.y);
                float majorCoverage = max(majorG.x, majorG.y);

                float4 color = _MinorColor;
                color.a *= minorCoverage;
                float4 majorColor = _MajorColor;
                majorColor.a *= majorCoverage;

                float4 result = lerp(color, majorColor, majorColor.a);

                // Optional extra boundary line (slightly thicker/stronger overlay).
                if (finiteGrid && _ShowBoundary > 0.5)
                {
                    float2 bWidthUv = max(_BoundaryWidth / cellPixels, 0.0);
                    float bX = max(PristineLine1D(gridCoord.x - minCellF.x, bWidthUv.x),
                                   PristineLine1D(gridCoord.x - maxCellF.x, bWidthUv.x));
                    float bY = max(PristineLine1D(gridCoord.y - minCellF.y, bWidthUv.y),
                                   PristineLine1D(gridCoord.y - maxCellF.y, bWidthUv.y));
                    float boundaryCoverage = max(bX, bY);
                    float4 boundaryColor = _BoundaryColor;
                    boundaryColor.a *= boundaryCoverage;
                    result = lerp(result, boundaryColor, boundaryColor.a);
                }

                // Axes at grid origin: X axis is horizontal (y=0), Y axis is vertical (x=0).
                if (_ShowAxisX > 0.5)
                {
                    float axisXWidthUv = max(_AxisXWidth / max(cellPixels.y, 0.000001), 0.0);
                    float axisXCoverage = PristineLine1D(gridCoord.y, axisXWidthUv);
                    float4 axisX = _AxisXColor;
                    axisX.a *= axisXCoverage;
                    result = lerp(result, axisX, axisX.a);
                }
                if (_ShowAxisY > 0.5)
                {
                    float axisYWidthUv = max(_AxisYWidth / max(cellPixels.x, 0.000001), 0.0);
                    float axisYCoverage = PristineLine1D(gridCoord.x, axisYWidthUv);
                    float4 axisY = _AxisYColor;
                    axisY.a *= axisYCoverage;
                    result = lerp(result, axisY, axisY.a);
                }

                if (!finiteGrid && _InfiniteFadeEnabled > 0.5)
                {
                    float2 halfSize = max(_ViewHalfSize.xy, float2(0.0001, 0.0001));
                    float2 d = abs(worldPos - _ViewCenter.xy) / halfSize;
                    float dist = max(d.x, d.y);
                    float fadeStart = max(_InfiniteFadeStart, 0.0);
                    float fadeEnd = max(_InfiniteFadeEnd, fadeStart + 0.001);
                    float viewFade = 1.0 - smoothstep(fadeStart, fadeEnd, dist);
                    result.a *= viewFade;
                }

                return result;
            }

            ENDHLSL
        }
    }
}
