# ArtSource/MineHeadframe/

## 用途

矿洞平台上的钢结构矿井井架，骑在矿车轨道上，把下面的矿洞口变成井口。塔身里两根罐道从矿车的罐笼一直升到天轮下，钢丝绳绕过天轮往一侧的三角后撑走；顶上是井架房；落脚平台的钢便桥穿过站台西侧栏杆的开口接到站台，玩家可以走上去。

## 内容

- `Survey/site.json`：站台顶面高度和柱脚、后撑脚、便桥支架处的地形高度，按 `../MinePortal/layout.json` 的布局坐标取样，Blender 脚本读它。
- `Scripts/build_headframe.py`：后台 Blender 建模、导出 FBX、写 `verification.json`、存 `Blender/MineHeadframe.blend`。四柱收分塔身、罐道和罐笼、两只天轮、一侧的两榀三角后撑、带护板和格构窗带的井架房、镂空格栅的落脚平台和便桥，同时生成一份只给碰撞用的简化网格。开头的常量是布局。
- `Scripts/make_seamless_steel.py`：把站棚钢材的颜色、法线、遮罩三张图和自身错开半张交叉融合成可平铺的版本，写到 Assets 下。站棚原图四边接不上，不能直接平铺。
- `Exports/MineHeadframe.fbx`：两个网格。`MineHeadframe` 是看得见的模型，两个材质槽依次是水泥、钢材；`MineHeadframe_Collision` 是碰撞网格，只有便桥和平台的地面、两侧挡墙和井筒四周的挡墙。
- `UnityIntegration/PlaceHeadframe.cs`：Unity MCP execute_code 的一次性脚本，设 FBX 导入和贴图导入，生成 `MineHeadframe_Steel` 材质，按 layout 的 placement 重建场景对象，给材质，关掉碰撞网格的渲染并加 MeshCollider，把矿车挪到塔身中央；不保存场景。
- `Previews/`：井架还在站房东边、带皮带廊时的白天截图。

## 与其他部分的关系

- Assets 在 `Assets/Art Resources/Environment/MineHeadframe/`：`Models/MineHeadframe.fbx`、`MineHeadframe_Steel.mat` 和 `Textures/` 下的三张无缝贴图。钢材参数复制自站棚的 `Station_Steel`，色调跟站棚走，站棚改配色要重跑贴图脚本。水泥是站房基础的 `SummitFoundation_Concrete`。
- 场景对象 `In-Scene Objects/山顶矿洞/MineHeadframe`，是 FBX 实例，位置是布局坐标原点（站房坐标 u 4、v −2.5）在基础顶面高度，Y 旋转是站房转角加 placement 的 −90 度，和 `MinePortal` 同一套摆放。子对象 `MineHeadframe_Collision` 渲染关掉，挂 MeshCollider，在 Ignore Raycast 层。根节点上挂 `EchoTrigger`，是第四关可选的 B 类回响 `summit_headframe`，判定范围手填成基础顶面以上的塔身和井架房，见 `Docs/Specs/Systems/echo-system-spec.md`。
- 塔身中心在矿洞轨道上（布局坐标 u 6.5、v 22.65，即站房坐标 u −18.65、v 4），矿车是 `../MinePortal/` 的 `MineCart`，场景里沿轨道挪了 2.05 米，停在罐笼里。后撑朝布局 +u，也就是站房北边。
- 便桥在布局坐标 u 4.15 到 5.25，从布局 v 12（基础西墙）接到落脚平台，对应站房 v 1.65 到 2.75；站台西侧栏杆的开口和碰撞缺口是 `../SummitBoardwalk/Scripts/build_boardwalk.py` 的 `HEADFRAME_GAP`（栈道坐标 v = 站房 v − 12），一边改了另一边要跟着改。便桥一组支架落在端墙顶上。

## 注意

- 坐标：布局坐标 u、v、Y，原点在基础顶面，见 `../MinePortal/layout.json`。Blender (x, y, z) = (−u, −v, Y)；FBX 用 bake space transform 导出，导进 Unity 根节点没有缩放，网格坐标就是 (u, Y, v)。
- 碰撞网格必须留在 Ignore Raycast 层，`EchoTargetDetector` 的遮挡层已去掉这一层，玩家仍然被它挡住。
- 井架在站房西侧，从观景平台往回看在站房右边，离望向厂区的方向 30 多度，不在第四关山头两张主线回响的视线上。
- `PlaceHeadframe.cs` 会重建场景对象，根节点上的 `EchoTrigger` 会跟着丢，重跑后要按回响系统 Spec 里的参数重新挂。回响的判定范围是按模型坐标填的盒子，以塔身中心 `CU`、`CV` 为中心，从基础顶面到屋脊；改了塔身位置、井架房大小或高度要跟着改。
- 钢材每根杆件都有随机 UV 偏移和翻转，比例 2.4 米一个单位，立柱按层分段，防止贴图排成规律。
- 改了这一带地形或 placement 要重新取样 `Survey/site.json`（同样八个布局坐标点），再跑 `build_headframe.py`、把 FBX 拷到 Assets 下覆盖、跑 `PlaceHeadframe.cs`。
- 材质写在场景实例上，改材质要在脚本里记录成 Prefab 实例修改，不然重新导入 FBX 后会掉回默认材质。
- 没有绞车房，钢丝绳在后撑脚处到头。月夜下和 Play Mode 里还没走过便桥和平台。
