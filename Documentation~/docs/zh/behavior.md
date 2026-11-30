# 行为说明

## 坐标系统

- `WorldToCell` 只做坐标转换，不限制边界。
- `TryWorldToCell` 在转换后检查可选边界。
- `GridBounds` 使用半开区间 `[Min, MaxExclusive)`。
- `GridCoordinates` 可通过原始参数构造，也可从 `GridSettings` 构造。

## 网格渲染

- minor/major/boundary 线由 `GridURP.shader` 渲染。
- 边界显隐由 `GridRenderer.ShowBoundary` 控制。
- LOD 淡入淡出使用 `GridSettings.minimumCellPixelSize`：minor 线先淡出，major 线后淡出。

## 高亮渲染

- 高亮由 mask shader（`GridHighlightMaskURP.shader`）渲染，不使用 mesh 描边。
- 相邻选中格子会合并为一条外轮廓。
- `GridHighlightStyle.outlineWidth` 使用**屏幕像素**单位。
- 每个 layer style 可独立控制 fill/outline 开关。

## 虚线描边动画

- dash/gap/offset 使用屏幕像素单位。
- 动画沿外轮廓按 CW 或 CCW 方向流动（方案 A 边向映射）。
- 复杂合并凹角处可能出现少量相位跳变。

## Infinite 模式

- 网格可设为无限（`GridBoundsMode.Infinite`）。
- Infinite 模式下高亮使用可见窗口 mask；窗口外的选中格子仍保留在 layer 数据中，但不会绘制。
