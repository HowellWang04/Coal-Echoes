# ArtSource/Portfolio/SummitHeadframe/

## 用途

作品集里拍到山顶站的场景图，换掉改井架之前拍的旧图。不是游戏截图，是 Play Mode 里用临时相机渲染的。

## 内容

- `render_summit_shots.cs`：Unity MCP `execute_code` 的一次性脚本，只在 Play Mode 里跑。按开头的 `night` 切白天或月夜，重拍门卫室窗玻璃的反射探针，用复制 Main Camera 的临时相机按机位表逐张拍，写进 `Renders/`。白天和月夜要分两次跑，机位表里月夜那行平时注释着。
- `patch_moon_pixels.py`：把月夜图月亮中心的几个黑像素补白，拍完月夜图后对成图跑一次。
- `Renders/`：三张成图，尺寸和 Figma 里被替换的原图一致，文件和 Figma 节点同名。`6.10_Build_Summit_Headframe` 白天从观景平台后上方看栈道、站房和右边的井架；`6.12_Build_Station_Deck` 白天从站棚格栅上看栈道和回转轮；`6.26_Night_Summit_Ridge` 月夜从西北侧高处看站房和井架的剪影，栈道从左边接进来，月亮在站房上方。

## 与其他部分的关系

- 三张图放在作品集 Figma“王冠豪-总排版”`06 Scene Build, Night Ride and UI`（`641:651`）里，节点是 `1092:281`、`1092:282` 和 Night ride 下图 `1092:283`；总排版页的副本是 `1091:275`、`1091:276`、`1091:277`。
- 月夜靠 `MoonlightController.SetNight(true)`，见 `Docs/Specs/Systems/moonlight-spec.md`；模型见 `ArtSource/MineHeadframe/`。

## 注意

- 脚本开头检查 Play Mode，退出后月夜和临时相机都不留下。
- 进 Play Mode 后要先点继续游戏（或调 `MainMenuUIManager.ContinueGame()`）再跑脚本。主菜单阶段 `Opening Sky Volume` 把空气调成开场的清透状态，这时拍出来没有沙尘，脚本遇到会直接退出。
- 每张等 120 帧再读图，按 `Time.frameCount` 算；编辑器 update 比渲染帧跑得快，按 update 次数等，雾和体积光还没稳定就截了。
- 白天两张按全局 Volume 的雾层顶 450、天空转角 280 拍：山谷和站房周围有一层淡杏色沙尘，远处山脊刚露出雾顶。雾取天空颜色，天空转角一变沙尘颜色就跟着变，全局雾或天空改了以后要重拍。
- 门卫室探针不重拍的话，夜里厂区方向会有一个白亮点。
- 井架挪到站房西侧后三张都重渲了。6.11、6.13 用脚本里的原机位；6.26 原机位下井架被挤到画面右边缘，换了机位：相机在井架背着月亮方向 52 米、离基础顶面约 26 米高，看向井架往月亮方向 8 米处，视角 60 度，没写进脚本的机位表，重拍时按这个改。
