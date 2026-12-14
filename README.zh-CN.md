# MUD Grids

[English](./README.md) | **简体中文**

用于 Unity URP 的运行时网格渲染模块，直接基于 Unity 的 `Grid` 组件绘制格子 - 支持 Rectangle、Isometric、Isometric Z as Y 和 Hexagon，可在任意平面/轴向，并可选择限定范围。

## 功能

- **以 Unity Grid 为数据源** - 直接读取 `cellSize`、`cellGap`、`cellLayout`、`cellSwizzle` 和 Grid 的 Transform，不需要维护一套平行配置。
- **任意平面/轴向** - 网格画在 Grid 格子轴张成的平面上，XY、XZ、YZ、旋转或斜基都适用。
- **正交与透视相机** - 绘制四边形由相机视野与网格平面求交得到。
- **可选有限范围** - 添加 `GridBounds` 只绘制半开区间的格子矩形；没有该组件即为无限网格。
- **可选范围描边** - `GridBoundsRenderer` 使用专用 unlit shader 绘制范围轮廓。
- **按像素淡出** - 格子随缩放变小，按屏幕像素尺寸平滑淡出；不做 LOD 换层。
- **样式控制** - 网格线、轴线、边界线各自独立的颜色和像素线宽，可选深度测试。

## 环境要求

- Unity **2022.3 LTS** 或更高版本。
- **Universal Render Pipeline (URP)**。Shader 目标为 `UniversalPipeline`（`com.unity.render-pipelines.universal` 14.0.0+）。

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

无需写代码：

1. 创建一个带 Unity `Grid` 组件的 GameObject，配置 `cellSize`、`cellGap`、`cellLayout`、`cellSwizzle`。
2. 添加 `GridRenderer`（同一 GameObject 或任意其他对象）。
3. 在 Inspector 中赋值 **Grid**、**Target Camera**、**Grid Shader**（`MUD.Modules.Grids/Grid`）。
4. 可选：添加 `GridBounds` 并在 `GridRenderer` 中引用，限定绘制范围。
5. 进入 Play Mode。

### GridRenderer 字段

| 字段 | 含义 |
|---|---|
| Grid / Bounds / Target Camera / Grid Shader | 必需引用（Bounds 可选） |
| Cell Z | 绘制哪一层格子 |
| Render Layer | `Graphics.DrawMesh` 使用的 GameObject layer |
| Depth Mode | `Always`（覆盖层）或 `LessEqual`（被场景物体遮挡） |
| Grid Visible / Show Boundary / Show Axis X/Y | 各元素显隐 |
| Line / Axis X / Axis Y / Boundary Color + Width | 颜色与屏幕像素线宽 |
| Minimum Cell Pixel Size、Fade Start/End Multiplier | 淡出阈值 |

### 读取格子坐标

```csharp
using UnityEngine;
using MUD.Modules.Grids;

public sealed class GridProbe : MonoBehaviour
{
    [SerializeField] private Grid grid;

    private void Update()
    {
        GridSpace space = GridSpace.From(grid);
        Vector2 cell = space.WorldToGrid(transform.position); // 连续格子坐标
        Vector3 world = space.GridToWorld(cell);               // 回到平面
    }
}
```

## 行为说明

- **范围**：`GridBounds` 使用 Unity 格子坐标下的半开矩形 `[MinCell, MaxCellExclusive)`。没有该组件即为无限网格。
- **Hexagon**：Unity 的六边形是点顶、包围盒为 `cellSize` 的六边形，每隔一行偏移。渲染器的范围判断使用 Unity 自己的 offset 坐标，并已与 `GridLayout.WorldToCell` 对拍验证。
- **cellGap**：Rectangle/Isometric 下格子间距为 `cellSize + cellGap`，绘制的格子为 `cellSize`；Hexagon 下绘制的六边形按 `cellGap` 缩小。
- **淡出**：线条按 `smoothstep(minimumCellPixelSize * fadeStart, minimumCellPixelSize * fadeEnd, cellPixels)` 淡出；轴线不淡出。
- **边界线**：平行四边形 layout（Rectangle/Isometric）会绘制边界线；Hexagon 由范围判断本身裁出干净的六边形边缘。

## 已知限制

- **大世界坐标精度**：mesh 顶点是世界绝对坐标。超过约 1e5 单位后 `float32` 精度（1e5 处约 0.01）会让网格线抖动。需要时的解决方案：四边形本来就每帧重建，可以改成相对相机构建，并把相机位置作为 `_ViewOrigin` uniform 传给 shader 加回来；或者把编辑的地图放在世界原点附近。
- **透视相机穿过网格平面**：部分视野角点背向平面时会使用带 padding 的兜底四边形；没有距离淡出时，其边缘可能在屏幕内可见。
- **Hexagon 描边宽度**在尖角处是近似值。
- 高亮层不在当前 Runtime 中；高亮模块暂存于 `Runtime/Legacy~`，等待基于新网格模型重建。

## 文档

- **English documentation**: [https://mudv587.github.io/com.mud.modules.grids/](https://mudv587.github.io/com.mud.modules.grids/)
- **中文文档**: [https://mudv587.github.io/com.mud.modules.grids/zh/](https://mudv587.github.io/com.mud.modules.grids/zh/)
- **变更日志**: [CHANGELOG.md](./CHANGELOG.md)

## 许可证

MIT。见 [LICENSE](./LICENSE)。
