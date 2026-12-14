# 快速开始

## 绘制网格

1. 创建一个带 Unity `Grid` 组件的 GameObject，配置 cell size、gap、layout、swizzle。
2. 添加 `GridRenderer`（同一 GameObject 或任意其他对象）。
3. 在 Inspector 中赋值 **Grid**、**Target Camera**、**Grid Material**（使用 `MUD.Modules.Grids/Grid` shader 的 Material）以及一个临时 **Mesh**。
4. 可选：在 Grid 上添加 `GridBounds` 并在 `GridRenderer` 中引用，限定绘制范围。
5. 可选：添加 `GridBoundsRenderer`，赋值使用 `MUD.Modules.Grids/GridBounds` 的 Material 和临时 Mesh，绘制范围轮廓。
6. 进入 Play Mode。

运行时不会创建任何资源：material 和 mesh 都是你自己的资产。

## GridRenderer 字段

| 字段 | 含义 |
|---|---|
| Grid / Bounds / Target Camera / Grid Material / Grid Mesh | 引用（Bounds 可选） |
| Cell Z | 绘制哪一层格子 |
| Render Layer | `Graphics.DrawMesh` 使用的 GameObject layer |
| Grid Visible / Show Axis X/Y | 元素显隐 |
| Line / Axis X / Axis Y Color + Width | 颜色与屏幕像素线宽 |
| Minimum Cell Pixel Size、Fade Start/End Multiplier | 淡出阈值 |

深度测试在 Material 上配置（`_ZTest`）：覆盖层用 `Always`，需要被场景物体遮挡用 `LessEqual`。

## GridBounds

- `MinCell` 和 `SizeInCells` 定义 Unity 格子坐标下的半开矩形 `[MinCell, MaxCellExclusive)`。
- 停用该组件（或移除）即为无限网格。
- Hexagon 使用 Unity 的 offset 格子坐标。

## 读取格子坐标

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
