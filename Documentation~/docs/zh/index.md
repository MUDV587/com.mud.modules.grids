# MUD Grids

`MUD.Modules.Grids` 是一个用于 Unity URP 的正交 XY 网格运行时模块，提供网格渲染、坐标转换和高亮功能。

它包含基于 Shader 的网格渲染、可独立使用的坐标系统（支持可选边界），以及基于 Mask 的高亮渲染器（支持分层样式）。

![Grid Rendering](../images/demo-rendering.png)

## 特性

- 基于 Shader 的 minor/major/boundary 网格线渲染
- Finite/Infinite 边界，`GridBounds` 使用半开区间
- 可独立使用的 `GridCoordinates`，支持 world/cell/screen 转换
- 基于 Mask 的高亮，支持相邻合并描边、填充/描边开关、虚线/动画描边
- 基于 cell 屏幕像素尺寸的 LOD 淡入淡出
- 可直接运行的示例场景

## 包信息

- **包名**：`com.mud.modules.grids`
- **Unity**：2022.3 LTS+
- **依赖**：`com.unity.render-pipelines.universal`
