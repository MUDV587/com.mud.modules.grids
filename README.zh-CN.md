# MUD Grids

[English](./README.md) | **简体中文**

用于 Unity URP 的正交 XY 网格运行时模块，提供网格渲染、坐标转换和高亮功能。

## 功能

- **网格渲染** - 基于 Shader 的 minor/major/boundary 网格线，支持 finite/infinite 边界、运行时显隐/origin/cell size 控制。
- **坐标转换** - `GridCoordinates` 支持 world/cell/screen 转换、可选 `GridBounds` 约束、clamp 和 cell/world bounds 计算。
- **高亮层** - 基于 Mask 的 `GridHighlightRenderer`，支持相邻格子合并描边、分层样式、屏幕像素描边宽度和 layer 查询/管理 API。
- **样式控制** - 独立的 fill/outline 开关、outline width、opacity、虚线描边、dash offset/gap/length，以及 CW/CCW 动画流动。
- **LOD 淡入淡出** - minor/major 网格线根据 cell 屏幕像素尺寸平滑淡入淡出（`GridSettings.minimumCellPixelSize`）。
- **示例** - 单场景 Demo，包含功能页、参数面板和简单 2D 相机控制器。

## 预览

### Grid Rendering

![Grid Rendering](Documentation~/docs/images/demo-rendering.png)

### Highlights

![Highlights](Documentation~/docs/images/demo-highlights.png)

### Dash Outline

![Dash Outline](Documentation~/docs/images/demo-dash-outline.png)

## 环境要求

- Unity **2022.3 LTS** 或更高版本。
- **Universal Render Pipeline (URP)**。包内 Shader 目标为 `UniversalPipeline`（`com.unity.render-pipelines.universal` 14.0.0+）。

## 安装

### Package Manager（Git URL）

1. 打开 **Window > Package Manager**。
2. 点击 **+**。
3. 选择 **Add package from git URL...**。
4. 输入：

```text
https://github.com/MUDV587/com.mud.modules.grids.git#v0.1.0
```

### manifest.json

在 `Packages/manifest.json` 中添加：

```json
"com.mud.modules.grids": "https://github.com/MUDV587/com.mud.modules.grids.git#v0.1.0"
```

## 快速开始

在正交相机上添加 `GridRenderer` 和 `GridHighlightRenderer`：

```csharp
using UnityEngine;
using MUD.Modules.Grids;

public sealed class GridExample : MonoBehaviour
{
    [SerializeField] private GridRenderer gridRenderer;
    [SerializeField] private GridHighlightRenderer highlightRenderer;

    private void Awake()
    {
        if (gridRenderer == null) gridRenderer = GetComponent<GridRenderer>();
        if (highlightRenderer == null) highlightRenderer = GetComponent<GridHighlightRenderer>();

        GridSettings s = gridRenderer.Settings;
        s.boundsMode = GridBoundsMode.Finite;
        s.minCell = new Vector2Int(-5, -4);
        s.sizeInCells = new Vector2Int(10, 8);
        s.cellSizeX = 1f;
        s.cellSizeY = 1f;
        s.origin = Vector2.zero;
        s.majorLineEvery = 5;
        s.minimumCellPixelSize = 4f;
        s.Validate();
        gridRenderer.SetSettings(s);
        gridRenderer.ShowBoundary = true;

        highlightRenderer.CreateLayer("Selection", new GridHighlightStyle
        {
            fillEnabled = true,
            fillColor = new Color(0.2f, 0.65f, 1f, 0.25f),
            outlineEnabled = true,
            outlineColor = new Color(0.2f, 0.65f, 1f, 1f),
            outlineWidth = 2f, // 屏幕像素
            outlineDashEnabled = true,
            outlineDashLength = 6f,
            outlineDashGap = 4f,
            outlineDashAnimate = true,
            outlineDashSpeed = 12f,
            outlineDashClockwise = true
        });
        highlightRenderer.SetCells("Selection", new[]
        {
            new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1)
        });
    }
}
```

## 独立使用坐标系统

`GridCoordinates` 可以不依赖渲染组件单独使用：

```csharp
var coords = new GridCoordinates(
    origin: Vector2.zero,
    cellSize: new Vector2(1f, 1f),
    hasBounds: true,
    bounds: GridBounds.FromMinSize(Vector2Int.zero, new Vector2Int(10, 10)));

Vector2Int cell = coords.WorldToCell(worldPosition);
Vector3 center = coords.GetCellCenterWorld(cell);
bool inside = coords.TryWorldToCell(worldPosition, out Vector2Int hitCell);
```

`GridCoordinateSystem` 保留为过时兼容别名；建议使用 `GridCoordinates`。

## 行为说明

- **Shader 边界**：网格边界由 grid shader 渲染。通过 `GridRenderer.ShowBoundary` 和 `GridSettings.boundaryColor/boundaryLineWidth` 控制。
- **高亮描边宽度**：`GridHighlightStyle.outlineWidth` 使用**屏幕像素**单位。旧的 world-unit 小数值可能会显得很细。
- **LOD 淡入淡出**：`minimumCellPixelSize` 控制 minor/major 线在 cell 变小时淡出。`maximumCellPixelSize` 当前保留未使用。
- **边界**：`GridBounds` 使用半开区间 `[Min, MaxExclusive)`。`GridSettings.GetBounds()` 和 `CreateCoordinates()` 提供便捷桥接。
- **Infinite 高亮**：Infinite 模式使用可见窗口 mask；窗口外选中的格子仍保留在 layer 数据中，但不会绘制。
- **虚线动画**：虚线描边动画使用边向映射（方案 A）。CW/CCW 方向正确，但复杂合并凹角处可能出现少量相位跳变。

## 示例

在 Package Manager 中导入 **Grid Demos** 并打开 `GridDemo.unity`。单场景 Demo 包含以下页面：

- **Quick Start** - 最小 GridRenderer + 高亮接入。
- **Grid Rendering** - minor/major/boundary 线、边界模式、cell size、origin、boundary 开关。
- **Bounds & Coordinates** - 屏幕到 cell hover、边界检查、world center/bounds 显示。
- **Bounds Edit** - 拖拽 4 条边 / 4 个角调整有限边界，带 UGUI handle 和光标反馈。
- **Highlights** - hover/selection/static 层、范围选择、layer 查询 API、finite/infinite 切换。
- **LOD Fade** - `minimumCellPixelSize` 预设控制缩放 LOD/fade。
- **Style Showcase** - fill/outline 开关、outline width、opacity、颜色预设。
- **Dash Outline** - 虚线/动画描边、dash/gap/offset/speed/CW-CCW 控制。
- **Outline Modes** - `MaskLocal / Sdf / GeometryArcLength` 描边渲染模式对比。

## 文档

- **English documentation**: [https://mudv587.github.io/com.mud.modules.grids/](https://mudv587.github.io/com.mud.modules.grids/)
- **中文文档**: [https://mudv587.github.io/com.mud.modules.grids/zh/](https://mudv587.github.io/com.mud.modules.grids/zh/)
- **变更日志**: [CHANGELOG.md](./CHANGELOG.md)

## 许可证

MIT。见 [LICENSE](./LICENSE)。
