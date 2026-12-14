Shader "MUD.Modules.Grids/Grid"
{
    Properties
    {
        _GridOrigin ("Grid Origin", Vector) = (0, 0, 0, 0)
        _DualU ("Dual U", Vector) = (1, 0, 0, 0)
        _DualV ("Dual V", Vector) = (0, 1, 0, 0)
        _LocalAxisU ("Local Axis U", Vector) = (1, 0, 0, 0)
        _LocalAxisV ("Local Axis V", Vector) = (0, 1, 0, 0)
        _LocalE1 ("Local E1", Vector) = (1, 0, 0, 0)
        _LocalE2 ("Local E2", Vector) = (0, 1, 0, 0)
        _HexCenter ("Hex Center", Vector) = (0.25, 0.5, 0, 0)
        _Layout ("Layout (0=parallelogram, 1=hex)", Float) = 0
        _CellSize ("Cell Size", Vector) = (1, 1, 0, 0)
        _CellGap ("Cell Gap", Vector) = (0, 0, 0, 0)
        _BoundsMode ("Bounds Mode", Float) = 0
        _BoundsMin ("Bounds Min", Vector) = (0, 0, 0, 0)
        _BoundsMax ("Bounds Max", Vector) = (0, 0, 0, 0)
        _LineColor ("Line Color", Color) = (0.45, 0.47, 0.5, 0.45)
        _LineWidth ("Line Width (px)", Float) = 1
        _AxisUColor ("Axis X Color", Color) = (0.84, 0.28, 0.28, 0.95)
        _AxisVColor ("Axis Y Color", Color) = (0.36, 0.74, 0.38, 0.95)
        _AxisXWidth ("Axis X Width (px)", Float) = 2
        _AxisYWidth ("Axis Y Width (px)", Float) = 2
        _ShowAxisX ("Show Axis X", Float) = 1
        _ShowAxisY ("Show Axis Y", Float) = 1
        _MinCellPixelSize ("Min Cell Pixel Size", Float) = 4
        _FadeStartMultiplier ("Fade Start Multiplier", Float) = 1
        _FadeEndMultiplier ("Fade End Multiplier", Float) = 2
        _ZTest ("ZTest", Float) = 8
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
            ZTest [_ZTest]
            Cull Off

            HLSLPROGRAM

            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _GridOrigin;
                float4 _DualU;
                float4 _DualV;
                float4 _LocalAxisU;
                float4 _LocalAxisV;
                float4 _LocalE1;
                float4 _LocalE2;
                float4 _HexCenter;
                float _Layout;
                float4 _CellSize;
                float4 _CellGap;
                float _BoundsMode;
                float4 _BoundsMin;
                float4 _BoundsMax;
                float4 _LineColor;
                float _LineWidth;
                float4 _AxisUColor;
                float4 _AxisVColor;
                float _AxisXWidth;
                float _AxisYWidth;
                float _ShowAxisX;
                float _ShowAxisY;
                float _MinCellPixelSize;
                float _FadeStartMultiplier;
                float _FadeEndMultiplier;
                float _ZTest;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 worldPos : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                // The mesh is generated in world space and drawn with an identity matrix.
                float3 world = input.positionOS.xyz;
                output.positionCS = TransformObjectToHClip(world);
                output.worldPos = world;
                return output;
            }

            // Single line at coordinate == 0. Never inverts, so a sub-pixel cell size
            // cannot turn the axis into a full-screen fill.
            float SimpleLine1D(float coord, float widthPixels)
            {
                float deriv = max(length(float2(ddx(coord), ddy(coord))), 0.000001);
                float halfWidth = max(widthPixels * deriv * 0.5, deriv * 0.5);
                float aa = deriv * 0.5;
                return 1.0 - smoothstep(halfWidth - aa, halfWidth + aa, abs(coord));
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float3 worldPos = input.worldPos;
                float3 delta = worldPos - _GridOrigin.xyz;
                float2 gridCoord = float2(dot(delta, _DualU.xyz), dot(delta, _DualV.xyz));
                float2 dGrid = max(fwidth(gridCoord), float2(0.000001, 0.000001));

                // Grid-local frame of the plane: axes follow the Grid transform, not the cell lattice.
                float3 gridLocal = gridCoord.x * _LocalAxisU.xyz + gridCoord.y * _LocalAxisV.xyz;
                float3 e1 = _LocalE1.xyz;
                float3 e2 = _LocalE2.xyz;
                float localX = dot(gridLocal, e1);
                float localY = dot(gridLocal, e2);

                float2 cellPixels = 1.0 / dGrid;
                float pitchPixels = min(cellPixels.x, cellPixels.y);
                float fadeStart = _MinCellPixelSize * _FadeStartMultiplier;
                float fadeEnd = _MinCellPixelSize * max(_FadeEndMultiplier, _FadeStartMultiplier + 0.001);
                float fade = smoothstep(fadeStart, fadeEnd, pitchPixels);

                int2 cell;
                float lines;

                if (_Layout > 0.5)
                {
                    // Hexagon: distance to the nearest lattice edge. Taking the minimum |sd|
                    // over neighboring cells is continuous everywhere (a single cell's sd is
                    // not, since each cell measures its own nearest edge).
                    int2 baseCell = (int2)floor(gridCoord - _HexCenter.xy + 0.5);
                    float2 halfExtents = float2(
                        max(0.0001, (_CellSize.x - _CellGap.x) * 0.5),
                        max(0.0001, (_CellSize.y - _CellGap.y) * 0.5));
                    float invNorm = rsqrt(halfExtents.y * halfExtents.y + 4.0 * halfExtents.x * halfExtents.x);
                    float twoAB = 2.0 * halfExtents.x * halfExtents.y;
                    float bestAbsSd = 1e30;
                    float bestScore = 1e30;
                    int2 bestCell = baseCell;
                    [unroll] for (int dj = -1; dj <= 1; dj++)
                    {
                        [unroll] for (int di = -1; di <= 1; di++)
                        {
                            int2 candidate = baseCell + int2(di, dj);
                            float2 d = gridCoord - ((float2)candidate + _HexCenter.xy);
                            float3 localDelta = d.x * _LocalAxisU.xyz + d.y * _LocalAxisV.xyz;
                            float x1 = dot(localDelta, e1);
                            float x2 = dot(localDelta, e2);
                            float2 p = abs(float2(x1, x2));
                            float edgeDist = p.x - halfExtents.x;
                            float slantDist = (p.x * halfExtents.y + p.y * 2.0 * halfExtents.x - twoAB) * invNorm;
                            float sd = max(edgeDist, slantDist);
                            bestAbsSd = min(bestAbsSd, abs(sd));
                            float score = sd <= 0.0 ? -1000.0 + sd : abs(sd);
                            if (score < bestScore)
                            {
                                bestScore = score;
                                bestCell = candidate;
                            }
                        }
                    }
                    // Axial cell -> Unity offset cell for bounds checks.
                    cell = int2(bestCell.x + (int)floor(bestCell.y * 0.5), bestCell.y);

                    // Pixel footprint from the smooth grid coordinates. sd has a kink at cell
                    // borders (V shape), so fwidth(sd) collapses there and would erase the line.
                    float pixelLocal = max(
                        length(dGrid.x * _LocalAxisU.xyz),
                        length(dGrid.y * _LocalAxisV.xyz));
                    float aa = max(pixelLocal, 0.000001);
                    float halfWidth = _LineWidth * aa * 0.5;
                    lines = 1.0 - smoothstep(halfWidth - aa * 0.5, halfWidth + aa * 0.5, bestAbsSd);
                }
                else
                {
                    float2 cellF = floor(gridCoord);
                    cell = (int2)cellF;
                    float2 frac = gridCoord - cellF;

                    float2 gap = saturate(_CellGap.xy / max(_CellSize.xy + _CellGap.xy, float2(0.0001, 0.0001)));
                    float2 half = gap * 0.5;
                    float2 distToEdge = min(frac - half, 1.0 - half - frac);
                    float2 absDist = abs(distToEdge);

                    float2 halfWidth = _LineWidth * dGrid * 0.5;
                    float2 aa = dGrid * 0.5;
                    float2 line2 = 1.0 - smoothstep(halfWidth - aa, halfWidth + aa, absDist);
                    lines = max(line2.x, line2.y);
                }

                if (_BoundsMode > 0.5)
                {
                    if (_Layout > 0.5)
                    {
                        if (cell.x < _BoundsMin.x || cell.y < _BoundsMin.y
                            || cell.x >= _BoundsMax.x || cell.y >= _BoundsMax.y)
                            discard;
                    }
                    else
                    {
                        // Keep half a line width outside the bounds so the edge line is not clipped.
                        float2 margin = dGrid * (_LineWidth * 0.5);
                        if (gridCoord.x < _BoundsMin.x - margin.x || gridCoord.x > _BoundsMax.x + margin.x
                            || gridCoord.y < _BoundsMin.y - margin.y || gridCoord.y > _BoundsMax.y + margin.y)
                            discard;
                    }
                }

                float axisX = _ShowAxisX > 0.5 ? SimpleLine1D(localY, _AxisXWidth) : 0.0;
                float axisY = _ShowAxisY > 0.5 ? SimpleLine1D(localX, _AxisYWidth) : 0.0;

                float4 result = _LineColor;
                result.a *= lines * fade;

                float4 axisXColor = _AxisUColor;
                axisXColor.a *= axisX;
                result = lerp(result, axisXColor, axisXColor.a);

                float4 axisYColor = _AxisVColor;
                axisYColor.a *= axisY;
                result = lerp(result, axisYColor, axisYColor.a);

                return result;
            }

            ENDHLSL
        }
    }
}

