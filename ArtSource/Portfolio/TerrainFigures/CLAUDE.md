# ArtSource/Portfolio/TerrainFigures/

## 用途

作品集 `09 Terrain Pipeline` 画板的地形图和场景图：三阶段俯视对比和山顶放大图，都带上矿井井架；右侧三张是场景里渲染的山谷。

## 内容

- `render_terrain_figures.py`：matplotlib 脚本，读 `TerrainReferences/` 下的高度数据和本目录的地点数据，写两张图。参数依次是仓库根目录、输出目录、`site_features.json`。依赖在 `Library/GradientTerrainExampleTools/python-deps`。
- `site_features.json`：厂房、围墙、塔架、站房、栈道、矿洞、观景台、厂门和厂区路线的坐标，`headframe` 一项是井架塔身四角、便桥和后撑，已按井架挪到站房西侧后的位置更新，皮带廊已拆掉；脚本里 `gallery` 有才画。
- `render_valley_shots.cs`：Unity MCP `execute_code` 的一次性脚本，编辑模式下用 Main Camera 的临时副本按机位表渲染三张山谷图。
- `Renders/`：文件和 Figma 节点同名。`9.2_Factory_Three_Stages_Top_Down.png` 和 `9.3_Summit_Detail.png` 尺寸和 Figma 里的原图一致，井架挪到站房西侧后按新数据重出，Figma 已换；`9.4_Rendered_Valley_1` 是从厂区东边山脊上越过厂区沙尘看索道那片山，`9.5_Rendered_Valley_2` 是从公路东北侧上空约 30 米横看公路和去厂门的岔路，岔路弯上山坡、尽头隐约是厂区围墙；`9.6_Rendered_Valley_3` 是公路中段上空约 30 米顺公路看。

## 与其他部分的关系

- 放在 Figma `09 Terrain Pipeline`（`725:276`）里，9.2 是 `1092:286`，9.3 是 `1092:285`（总排版页副本 `1091:279`、`1092:280`），9.4 到 9.6 是 `995:129` 到 `995:131`。
- 井架坐标来自 `ArtSource/MineHeadframe/Scripts/build_headframe.py` 的布局常量，按 `ArtSource/MinePortal/layout.json` 的 placement 换算到世界坐标。

## 注意

- 三阶段图比例太小，井架和矿洞共用一个三角标记，图例写 Mine portal and headframe；山顶图按真实尺寸画塔身、便桥和后撑，“Mine headframe” 标签放在井架西边，避开站房。
- 井架挪位后要重算 `site_features.json` 的 `headframe`。
- 全局雾是贴谷底的雾层，相机离公路一百米左右往下看时公路整片发白，所以 9.5 和 9.6 放在离路面约 30 米；这个高度上编辑模式和 Play Mode 点 Continue 后渲出来一样。
