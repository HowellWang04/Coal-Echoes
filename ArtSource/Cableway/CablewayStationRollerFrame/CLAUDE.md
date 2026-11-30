# ArtSource/Cableway/CablewayStationRollerFrame/

## 用途

站口滚轮架模型，上山和下山两条缆线共用的一座托索轮架：两线正中一根立柱，顶梁向两边伸到两条缆线的内侧，各托一根顺着缆线的轮组梁，每条缆线下面四只托轮悬臂挑在轮组梁朝缆线的一面。缆线压在托轮上面走，缆线外侧和缆线正下方都没有构件，吊斗的抱索器从轮缘上面过，吊架从外侧绕下去。带两根斜撑、螺栓连接和一个混凝土脚，用在山脚站和山顶站的缆线进出口。

## 内容

- `Blender/CablewayStationRollerFrame.blend`：源文件，贴图已打包，摄影棚相机、灯光和地面留在源文件里，不导出。
- `Exports/`：FBX 和带内嵌材质的 GLB。
- `Scripts/build_roller_frame.py`、`verify_roller_frame.py`：在后台 Blender 进程里建模和检查，构建脚本读相邻站棚目录的混凝土贴图。`build.log`、`verification.log`、`verification.json`：运行输出和检查结果。
- `Textures/`：Steel、DarkSteel、Concrete 三套，各有 BaseColor、Normal、Roughness、Metallic、ORM 和 HDRP_Mask。
- `Previews/`：整体、托轮近景、正面和 GLB 回导的渲染。
- `References/Approved_Concept.png`：早先门架方案的概念图，现在的模型不照它。

## 与其他部分的关系

- Unity 资源在 `Assets/Art Resources/Environment/Cableway/CablewayStationRollerFrame/`，场景实例是 `CablewayFoothillStation` 和 `CablewaySummitStation` 下各一个 `CablewayStationRollerFrame`，都是模型的预制体实例，放在两条缆线正中，本地 X 负方向是 LineA、正方向是 LineB，本地 Z 正方向朝线路。山顶站的和 `CablewayReturnTerminal` 同一个位置，山脚站的比回转站沿缆线往回转轮方向偏 1.2 米，摆放见 `../FoothillStationPlacement/` 和 `../SummitStation/`。
- 吊斗的抱索器、C 形吊架和回转站的转运轨见 `../Tajia02_Metric15/`，吊斗通过和模型重合的检查见 `../HangerClearance/`。
- 混凝土贴图复制自 `../CablewayStationShell/`，钢材配色跟站棚一致。

## 注意

- 每只托轮是独立对象，原点在轴上，可绕本地 X 转，没有旋转动画。对象叫 `Sheave_LineA_01` 到 `_04` 和 `Sheave_LineB_01` 到 `_04`。
- Blender 里缆线沿 Y，顶梁沿 X，两条缆线在 X 正负 2 米，由脚本里的 `LINE_HALF` 定，和索道 4 米线距一致。缆线中心高由 `ROPE_Z` 定，两座站相同，托轮轮心高由它和槽底半径算出，缆线正好落在槽底。立柱底板在 Z 零，混凝土脚往下多做了 0.2 米埋进地面。名义尺寸横向 4.27 米、顺缆线 3.1 米，是配合站棚和吊斗定的建模尺寸，不是考据尺寸。
- 最外一只托轮的位置按山顶站缆线的折点算：缆线在架子中心朝线路 1.2 米处由水平折成 31 度下坡，托轮垫在折点下面，缆线贴着轮缘转过去。山脚站的缆线原本在架子中心就开始下垂，所以那里的实例往回转轮方向挪了 1.2 米，折点同样落在最外一只托轮上。挪架子、改缆线或改托轮半径后要重新对这个位置，否则缆线会悬在轮子外面折弯或切进轮槽。
- 缆线外侧不能加构件，缆线正下方在托轮底以下也不能加：吊斗的吊架在缆线外侧 0.35 米处下来，到缆线下方约 1 米才拐回正下方；轮缘顶比缆线中心低 8 毫米，抱索器的钳口贴着缆线上半从上面过。立柱也不能放到站棚一侧，LineA 站棚前沿离缆线只有约 0.64 米。
- 模型不含缆线，ORM 和 HDRP_Mask 的遮蔽通道都是全白，没有烘焙 AO。Unity 目录里 Steel 和 DarkSteel 的底色贴图是更早导入的一版，和这里 `Textures/` 的不完全相同，没有换。
- 模型没有碰撞体。山脚站在 `LineA Station Colliders` 上给立柱和顶梁各加了一个 BoxCollider，玩家可以从顶梁下面走过；山顶站的没有碰撞体。
- 改了吊斗、缆线高度、线距或这里的尺寸后，重跑 `../HangerClearance/` 的两个检查。
