# ArtSource/Portfolio/EmotionCurve/

## 用途

作品集 `04 Emotional Curve and Summary` 情绪曲线五个节点的配图，节点按剧本和设计文档的情绪基调排，从失落和好奇，经亲近、期待，落到山头的遗憾，最后是释然。

## 内容

- `render_ride_up.cs`：Unity MCP `execute_code` 的一次性脚本，只在 Play Mode 里跑，点 Continue 后用，白天从吊斗里人眼位置拍上山。
- `Renders/`：文件和 Figma 节点同名。`4.2_Curve_Room_207` 是站在门口看 207，`4.3_Curve_Ride_Up` 是白天上山，`4.4_Curve_Ridge_Last_Page` 是月夜观景平台上翻开的日记最后一页，`4.5_Curve_Ending` 是月夜从平台看井架和月亮。第一个节点用 `../GateCover/Renders/4.1_Curve_Gate.png`。

## 与其他部分的关系

- 放在 Figma `04 Emotional Curve and Summary`（`641:518`）：4.1 是 `977:92`，4.2 是 `836:129`，4.3 是 `978:93`，4.4 是 `1092:295`（总排版页副本 `1092:302`），4.5 是 `1092:284`（总排版页副本 `1091:278`），曲线是 `836:119`，由 SVG 生成。
- 月夜和第四关见 `Docs/Specs/Systems/moonlight-spec.md`、`Docs/Specs/Levels/level-four-spec.md`。

## 注意

- 第三关的情绪基调在设计文档里还是待定，曲线写的 Anticipation 是按剧情推断的，定稿后要对一遍。
- 4.4 没有脚本：先备份存档，把 `Progress.json` 改成第四关，`usedPoints` 写上 `summit_arrival`（否则是白天）和 `summit_lookout`（出生在观景平台），独白记作已播；进 Play Mode 调 `MainMenuUIManager.ContinueGame()`，几秒后打开 Player's Panel 翻到日记第 4 页，把右上角任务提示缩到 0，用 `ScreenCapture` 截 Game 视图再缩到 1920×1080，最后还原存档。UI 是屏幕叠加层，临时相机拍不到。
- 4.5 当时没留机位，从旧图里月亮和井架的位置反推出来：观景平台中央人眼位置（-2700.43, -202.72, -972.49），朝向 149.5 度、往上抬 2 度，视角 70 度，1572 × 876。井架挪到站房西侧后按这个机位重渲，`Renders/` 和 Figma 都已换成新图。
- 山头节点用日记而不是拉近的宿舍楼，因为平台上看宿舍楼会隔着井架，见 `../../MineHeadframe/CLAUDE.md`。
