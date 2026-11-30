# ArtSource/MinePortal/

## 用途

第四关山顶站西侧坡上封死的矿洞口和洞口前的平台，交代运煤索道的煤从山里的矿上来。水泥端墙带拱门，两侧翼墙，拱门钉着旧木板、中间一道锈铁栅门，600 毫米轨距的轨道从门下伸出来，穿过平台到矸石堆边的木车挡，轨道上停着一辆空矿车。端墙背靠站房基础西墙，洞口朝西；从观景平台往回看在站房右边，不挡望向厂区的视线；平台只看不走。

## 内容

- `layout.json`：洞口和平台的布局，地形脚本、Blender 脚本和 `../MineHeadframe/` 都读它。布局坐标 u、v、高度相对基础顶面，是洞口和井架建模用的坐标；`placement` 把它摆到站房上：站房坐标 = `offset_uv` + 布局坐标转 `turn_deg`（−90 度时布局 v 朝站房西、布局 u 朝站房前），布局 v = 12 正好是基础西墙。洞口坐标 X = u − 原点 u，Z = v − 原点 v，洞口朝 +Z。里面还有原点、平台地面高度（−11.5）、端墙宽深高和北半边的斜顶、拱门、两道翼墙的角度长度高度、墙厚、翼墙伸进端墙的长度、平台多边形、挖填坡度和轨道终点。
- `Scripts/survey.cs`：Unity MCP execute_code 的一次性脚本，导出站房朝向、基础顶面和四角，以及站房东侧 0.5 米间距的地形高度到 `Survey/terrain_heights.json`，是洞口原来在东边时选址用的，之后的脚本不读它。
- `Scripts/sculpt_terrain.cs`：按 layout 改地形。平台内压平（向外 1% 排水），平台外按 1.6 的坡向上切、按 1.0 的坡向外填，墙后只填不削；端墙块里和翼墙前 1.2 米压到地面或墙顶以下，起坡藏在墙体里。站房坐标 u > −9 的地方只抬不降（基础侧壁停在原地面），u > −7.5 且 v > 11.5 的栈道平桥柱脚一带不动。同时改 Main、Draft 两份地形、MapMagic 边缘缓存和固定高度源的两份矩阵，再对齐地形材质。处理窗口连带站房东边原来的平台一带，每次先从 `Before/` 还原原始高度再算，可以反复跑；不保存场景。
- `Before/`：改地形前的原始高度，窗口盖住站房东西两侧，`Tile_0_-1_Main.json`、`Tile_0_-1_Draft.json` 是地形窗口，`*.source.json` 是高度源矩阵窗口。
- `Scripts/build_portal.py`：后台 Blender 建模、导出 FBX、写 `verification.json`、存 `Blender/MinePortal.blend`，几秒钟。木板和枕木按栈道的旧木板扫描逐块贴 UV，水泥按 3 米、锈铁按 0.5 米一个 UV 单位做平面投影，和复用的材质对上。
- `Exports/MinePortal.fbx`：两个网格。`MinePortal` 是墙、封板、栅门、轨道和车挡，四个材质槽依次是水泥、木板、锈铁、黑；`MineCart` 是矿车，只有锈铁。
- `UnityIntegration/PlacePortal.cs`：设 FBX 导入（不导材质和动画），按 layout 的 placement 重建场景里的 `MinePortal`，按槽位换材质，设静态标记；不保存场景。
- `Scripts/build_rock_face.cs`：给陡坎盖一层三向投影岩面薄壳的一次性脚本，窗口写死在站房东边原来端墙和基础之间那段。洞口挪到西侧后，超过 60 度的地形格点几乎都藏在端墙和翼墙的墙体里，没有再盖薄壳；场景里原来的薄壳已删掉，Assets 下 `RockFace/` 的网格和材质没有用到。
- `Previews/`：洞口还在东边时的截图，`unity-day-*` 是白天，`unity-night-*` 是第四关的月夜。

## 与其他部分的关系

- Assets 是 `Assets/Art Resources/Environment/MinePortal/Models/MinePortal.fbx`。洞口的材质全用现成的：水泥是站房基础的 `SummitFoundation_Concrete`，木板是栈道的 `SummitBoardwalk_WeatheredWood`，锈铁是驱动电机的 `Motor_RustySteel`，封板后面的黑是厂外隧道的 `TunnelBlack`。
- 场景对象 `In-Scene Objects/山顶矿洞/MinePortal`，是 FBX 实例，位置是 layout 原点（站房坐标 u −11、v 4），Y 旋转是站房的转角加 placement 的 −90 度；没有碰撞体。
- 端墙背面贴着站房基础西墙（`../Cableway/SummitStation/`），栈道平桥（`../SummitBoardwalk/`）从基础后沿出发，在洞口东北方向约 6 米外。
- 平台上立着骑在轨道上的井架，见 `../MineHeadframe/`，井架模型用同一套布局坐标；矿车在场景里沿轨道挪到了井架中央，重跑 `PlacePortal.cs` 后要再跑 `PlaceHeadframe.cs` 把它挪回去。便桥支架落在端墙顶上，端墙改位置要跟着核对。
- 改的地形是 `Tile_0_-1` 的 Main 和 Draft，高度源是 `SheepRange_Native_Main`、`_Draft`。

## 注意

- 地形格子约 1 米，所以端墙块做成近 3 米深、翼墙 2 米厚、翼墙伸进端墙 1.5 米，地形的起坡都落在墙体里；墙改薄或去掉伸进去的一段，墙面前会戳出地形尖角，墙角会露缝。
- FBX 的子网格按材质第一次出现的顺序排，`build_portal.py` 建网格前按槽位排序面，Unity 里子网格顺序才和槽位一致，`PlacePortal.cs` 按这个顺序给材质。
- 改 layout 后依次跑 `build_portal.py`、把 FBX 拷到 Assets 下覆盖、跑 `PlacePortal.cs`、跑 `sculpt_terrain.cs`，再按 `../MineHeadframe/` 的步骤重新取样、重建和放置井架，保存场景。改了 placement 还要同步 `../SummitBoardwalk/Scripts/build_boardwalk.py` 的 `HEADFRAME_GAP`。
- 端墙北半边从 X = 1.7 起斜降到 5.6 米，贴着北侧较高的坡；两道翼墙对称，70 度、4 米长、从墙顶降到 3 米。平台往西是填方，最远端填了约 4 米。
- 洞口原本做在站房东北角下面，从观景平台望厂区时井架挡在视线上，所以整组挪到了西侧，东边的地形已经按 `Before/` 还原。
- Draft 地形格子粗，窗口边上有个样本变了约 0.3 米，只影响远处的低精度地形。
- 没有挂回响，也没有游戏文字。Play Mode 里还没在月夜下近看过西侧的洞口和平台。
