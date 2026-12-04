# 示例

在 Unity Package Manager 中导入 **Grid Demos**。

## 包含场景

- **GridDemo** - 单场景 Demo，包含左侧功能列表、中间 GameView、右侧参数面板。

## 页面

- **Quick Start** - 最小 `GridRenderer` + `GridHighlightRenderer` 接入示例。
- **Grid Rendering** - minor/major/boundary 线、边界模式、cell size、origin、boundary 开关。
- **Bounds & Coordinates** - 屏幕到 cell hover、边界检查、world center/bounds 显示。
- **Bounds Edit** - 拖拽 4 条边 / 4 个角调整有限边界，带 UGUI handle 和光标反馈。
- **Highlights** - hover/selection/static 层、范围选择、layer 查询 API、finite/infinite 切换。
- **LOD Fade** - `minimumCellPixelSize` 预设控制缩放 LOD/fade。
- **Style Showcase** - fill/outline 开关、outline width、opacity、颜色预设。
- **Dash Outline** - 虚线/动画描边、dash/gap/offset/speed/CW-CCW 控制。
- **Outline Modes** - `MaskLocal / Sdf / GeometryArcLength` 描边渲染模式对比。

## 预览

### Grid Rendering

![Grid Rendering](../images/demo-rendering.png)

### Highlights

![Highlights](../images/demo-highlights.png)

### LOD Fade

![LOD Fade](../images/demo-lod-fade.png)

### Style Showcase

![Style Showcase](../images/demo-style-showcase.png)

### Dash Outline

![Dash Outline](../images/demo-dash-outline.png)
