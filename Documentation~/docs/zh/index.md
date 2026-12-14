# MUD Grids

`MUD.Modules.Grids` 在 Unity URP 中运行时绘制 Unity `Grid` 组件的网格：支持 Rectangle、Isometric、Isometric Z as Y、Hexagon，可在任意平面/轴向，并可选择限定范围与范围描边。

## 特性

- 以 Unity `Grid` 为数据源：直接读取 `cellSize`、`cellGap`、`cellLayout`、`cellSwizzle` 和 Transform
- 任意平面/轴向，支持正交与透视相机
- 可选有限范围（`GridBounds`）和范围描边（`GridBoundsRenderer`）
- 按屏幕像素尺寸淡出，不做 LOD 换层
- 网格线与轴线样式可配置，可选深度测试

## 包信息

- **包名**：`com.mud.modules.grids`
- **Unity**：2022.3 LTS+
- **依赖**：`com.unity.render-pipelines.universal`
