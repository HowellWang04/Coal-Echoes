# ArtSource/Portfolio/GateCover/

## 用途

作品集第一页封面、厂门场景图和情绪曲线、流程截图里的几张新图，都带上围墙上的两张旧宣传画。场景图是编辑模式下用临时相机渲染的，手持相机、日记和地图三张是 Play Mode 里拍的。

## 内容

- `render_gate_cover.cs`：Unity MCP `execute_code` 的一次性脚本，从离地约 0.6 米的低机位稍微仰着顺围墙看，海报、厂门和摩托车都在画面里，直接按封面 2200×600 的比例出图。
- `render_gate_shots.cs`：同样的做法，按机位表渲染其余场景图。
- `make_cover_newspaper.py`：把主菜单截图贴到一张三维网格纸上，中缝下凹、被风吹出波浪、右上和左下两个角卷起露出纸背，转好角度投影后放进开头 `BOX` 框住的摩托车上方，生成透明底的 `Renders/1.2_Cover_Newspaper.png` 和叠好的 `cover_newspaper_preview`；弯曲、卷角、转角和光照都是开头的常量，坐标是封面 Frame 的像素，参数是一张主菜单截图，现在的报纸用的是拍 13.2 时 Play Mode 截的 4K 主菜单，原图没进仓库，重做时用 `../GameScreenshots/Renders/13.2_Newspaper_Menu.png` 或重拍一张。
- `Renders/`：用在 Figma 里的图和 Figma 节点同名，见 `Docs/ai-rules/portfolio-figma-naming-rules.md`。`1.1_Cover_Gate_Posters` 是第一页封面，`1.2_Cover_Newspaper` 是叠在它上面的报纸，`4.1_Curve_Gate` 是情绪曲线第一个节点，`13.6_Mountain_Road_Map` 是 207 里拿起山路图、开着翻译、浮窗停在约定那句话上的 Play Mode 截图，拍法见 `../GameScreenshots/CLAUDE.md`，`6.21_Build_Wall_Posters` 是沿围墙看，海报在近处、厂门在远处。没用在 Figma 里的保留原名：`menu_newspaper_before` 是去沙尘前的主菜单，`image149_handheld`、`image144_explore`、`image150_diary` 是情绪曲线旧版的三张，`image131_gate_wide` 是厂门全景，个人网站 Coal Echoes 页的背景和完整游玩视频封面 `hero-gate.webp` 是它原尺寸 3840 宽转成的 WebP（质量 88），尺寸不缩是为了高分屏上不糊，`image200_motorcycle` 是摩托车在前景、海报和厂门在后面。

## 与其他部分的关系

- 放在作品集 Figma“王冠豪-总排版”里：封面 `995:127` 在 `01 Cover`（`641:426`），“总排版”页里另有一份封面 `1051:133` 和报纸 `1051:135`（在 `1051:132`），换图时两处一起换，6.22 `985:111` 在 `06 Scene Build, Night Ride and UI`（`641:651`）；封面图上面依次是左侧压暗渐变 `Text Shade`（`972:88`）、报纸 `995:128`，再上面是文字；封面图、渐变和报纸都和 Frame 一样大、贴着原点放，`04 Emotional Curve and Summary`（`641:518`）只用 `977:92`，其余节点见 `../EmotionCurve/`，山路图 `834:118` 在 `13 Game Screenshots`（`800:49`）。
- 海报见 `ArtSource/WallPosters/`。

## 注意

- 两个脚本都隐藏手持相机模型层，结束时销毁临时相机，场景不留改动。
- 三张场景图的旧图是更早的布置拍的，摩托车朝向和墙画位置都变过，新图只保留构图意图，不是同机位。
