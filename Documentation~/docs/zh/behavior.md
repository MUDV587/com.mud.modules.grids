# 行为说明

## 坐标约定

- `GridLayout.CellToWorld` 返回格子原点；hexagon 的格子中心有偏移，可通过 `GridLayout.GetCellCenterWorld` 获取。
- `GridSpace` 提供连续格子坐标：整数格点即格子晶格，`WorldToGrid`/`GridToWorld` 在 world 与 cell 空间之间转换。
- Hexagon 是点顶六边形，包围盒为 `cellSize`，每隔一行偏移。范围判断使用 Unity 的 offset 格子坐标，内部晶格为 axial。
- `cellGap`：Rectangle/Isometric 的格子间距包含 gap；Hexagon 的位置不包含它，绘制的六边形按 gap 缩小。
- `Isometric Z as Y`：cell Z 非零时平面会偏移；`GridSpace.From(grid, cellZ)` 采样该层。

## 渲染

- 网格由 `GridURP.shader` 绘制在相机视野四边形上。
- Rectangle/Isometric 使用平行四边形晶格；Hexagon 使用六边形 SDF，并对相邻格取最小距离，保证顶点处连续。
- 线条按格子屏幕尺寸淡出（`minimumCellPixelSize` 及其倍率）。轴线沿 Grid 自身局部轴，不淡出，并按所指的世界轴着色（X 红、Y 绿、Z 蓝）。
- 范围：平行四边形 layout 在连续坐标上裁剪，保留半个线宽使边缘线完整；Hexagon 按整格裁剪。
- 深度测试在 Material 上配置（`_ZTest`）。

## 已知限制

- 世界坐标很大时会损失 `float32` 精度（1e5 处约 0.01）。需要时的方案：四边形改为相机相对坐标，并把相机位置作为 `_ViewOrigin` uniform 传给 shader 加回来；或让地图靠近世界原点。
- 透视相机穿过网格平面时使用带 edge fade 的兜底四边形。
- Hexagon 的尖角距离是精确六边形距离的近似。
