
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
        _MinCellPixelSize ("Min Cell Pixel Size", Float) = 4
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
                float _MinCellPixelSize;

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

            float LineCoverage(float distanceInPixels, float width)
            {
                float aa = max(fwidth(distanceInPixels), 0.75);

                return 1.0 - smoothstep(
                    width * 0.5 - aa,
                    width * 0.5 + aa,
                    distanceInPixels
                );
            }

            float GridLineDistance(float coordinate)
            {
                float nearestLine =
                    abs(frac(coordinate + 0.5) - 0.5);

                float pixelScale = max(fwidth(coordinate), 0.000001);

                return nearestLine / pixelScale;
            }

            float MajorLineDistance(float coordinate, float interval)
            {
                float majorCoordinate = coordinate / interval;

                float nearestLine =
                    abs(frac(majorCoordinate + 0.5) - 0.5);

                float pixelScale =
                    max(fwidth(majorCoordinate), 0.000001);

                return nearestLine / pixelScale;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float2 worldPos = input.worldPos;

                float2 cellSize = max(_CellSize.xy, float2(0.0001, 0.0001));

                float2 gridCoord =
                    (worldPos - _GridOrigin.xy) / cellSize;

                float interval = max(_MajorEvery, 1.0);

                float2 pixelWorld = max(fwidth(worldPos), float2(0.000001, 0.000001));
                float2 cellPixels = cellSize / pixelWorld;
                float minCellPixels = min(cellPixels.x, cellPixels.y);
                float lodMin = max(_MinCellPixelSize, 0.1);
                float minorFade = smoothstep(lodMin, lodMin * 2.0, minCellPixels);
                float majorFade = smoothstep(lodMin / interval, lodMin, minCellPixels);

                // Infinite = 0, Finite = 1
                bool finiteGrid = _BoundsMode > 0.5;

                if (finiteGrid)
                {
                    bool outside =
                        worldPos.x < _BoundsMin.x ||
                        worldPos.y < _BoundsMin.y ||
                        worldPos.x > _BoundsMax.x ||
                        worldPos.y > _BoundsMax.y;

                    if (outside)
                        discard;
                }

                // Minor grid lines
                float minorX = GridLineDistance(gridCoord.x);
                float minorY = GridLineDistance(gridCoord.y);

                float minorDistance = min(minorX, minorY);

                float minorCoverage =
                    LineCoverage(minorDistance, _MinorWidth) * minorFade;

                // Major grid lines
                float majorX =
                    MajorLineDistance(gridCoord.x, interval);

                float majorY =
                    MajorLineDistance(gridCoord.y, interval);

                float majorDistance = min(majorX, majorY);

                float majorCoverage =
                    LineCoverage(majorDistance, _MajorWidth) * majorFade;

                // Draw minor lines first, then major lines.
                float4 color = _MinorColor;
                color.a *= minorCoverage;

                float4 majorColor = _MajorColor;
                majorColor.a *= majorCoverage;

                float4 result = lerp(
                    color,
                    majorColor,
                    majorColor.a
                );

                // Finite grid boundary
                if (finiteGrid && _ShowBoundary > 0.5)
                {
                    float2 distanceToBoundary = min(
                        abs(worldPos - _BoundsMin.xy),
                        abs(worldPos - _BoundsMax.xy)
                    );

                    float2 pixelScale = max(
                        fwidth(worldPos),
                        float2(0.000001, 0.000001)
                    );

                    float boundaryDistance = min(
                        distanceToBoundary.x / pixelScale.x,
                        distanceToBoundary.y / pixelScale.y
                    );

                    float boundaryCoverage =
                        LineCoverage(
                            boundaryDistance,
                            _BoundaryWidth
                        );

                    float4 boundaryColor = _BoundaryColor;
                    boundaryColor.a *= boundaryCoverage;

                    result = lerp(
                        result,
                        boundaryColor,
                        boundaryColor.a
                    );
                }

                return result;
            }

            ENDHLSL
        }
    }
}
