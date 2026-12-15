# ArtSource/StreetLamp/

## 用途

厂区主路上的路灯，照八十年代厂矿的样式做：防腐木电杆，脚下用铁丝绑着一截水泥帮桩；杆顶木横担带两根铁斜撑和四只白瓷针式绝缘子；横担下面一根弯钢管灯臂挑出约 1.1 米，挂深绿外壳、白瓷内壁的搪瓷伞形灯罩和乳白灯泡；两根引下线从横担绕过杆上两只瓷夹板，缠着灯臂进灯头。在后台 Blender 里建模、烘焙，替换掉原来 Industrial Harbour 包里年代不对的双臂路灯。灯不亮，没有交互。

## 内容

- `Scripts/build_street_lamp.py`：后台 Blender 建模、烘焙、导出 FBX、渲染预览，约两分钟。烘焙材质的写法照抄 `../Flagpole/Scripts/build_flagpole.py`，换成木头（杆子和横担两种纹理方向）、锈铁、搪瓷外壳、搪瓷内壁、白瓷和水泥六种。杆子按 1.2 米一段自己展 UV，其余零件用 Smart UV，再统一密度打包。`build.log`、`verification.json` 是运行输出，后者记着各件尺寸、面数和电线挂点在 Unity 本地坐标里的位置。
- `Blender/StreetLamp.blend`：源文件，贴图已打包，PreviewStudio 集合不导出。
- `Exports/StreetLamp.fbx`：一个 FBX 四个网格，`StreetLamp_Wood` 杆子和横担、`StreetLamp_Metal` 铁件搪瓷白瓷和水泥帮桩、`StreetLamp_Bulb` 灯泡、`StreetLamp_Wire` 引下线。
- `Textures/`：Wood 和 Metal 各一套 BaseColor、Roughness、Metallic、Normal 和 HDRP_Mask。灯泡和引下线不烘贴图。
- `Previews/`：Blender 渲染的整体、横担、灯头、底部四张。
- `UnityIntegration/ImportStreetLamp.cs`：设贴图导入，生成四个 HDRP/Lit 材质，给 FBX 做材质重映射，存带碰撞体和静态标记的预制体；不动场景。
- `UnityIntegration/ReplaceStreetLights.cs`：把 `路灯` 组下的 SM_StreetLight 换成预制体，并在主路相邻电杆之间拉线，生成 `StreetLamp_Lines.asset`。旧灯换完以后重跑只重建电线。

## 与其他部分的关系

- Assets 在 `Assets/Art Resources/Environment/StreetLamp/`，用法见那里的 CLAUDE.md。
- 场景对象在 `In-Scene Objects/工厂建筑群/07 标识与路灯/路灯`：`StreetLamp3`、`6`、`9`、`11`、`13`、`15`、`16`、`21`，编号沿用被替换的 `SM_StreetLight` 实例，位置不变；子对象 `电线` 是主路上 3 到 16 号之间六跨、每跨四根的电线。21 号离主路远，只有电杆没有线。
- 主路上的电杆立在两条车道样条（`工厂道路向内`、`工厂道路向外`）正中。3、13、21 号比旧灯转了 180 度，让主路上的灯都挑向外侧车道，21 号背对身后的墙。
- `../FactoryRoads/` 里早先的脚本按 `SM_StreetLight` 的名字找路灯，那些是已经跑完的记录，重跑前要改名字。

## 注意

- 尺寸：杆子地上 8.4 米、埋进地下 0.45 米，根径 270 毫米、梢径 200 毫米；横担中心 7.95 米、长 1.6 米；灯罩下沿 6.22 米；水泥帮桩顶 1.9 米。
- FBX 导入 Unity 后整体绕竖轴转了 180 度：Blender 的 -Y 是 Unity +Z，-X 是 Unity +X。灯挑向预制体的 +Z，横担在 -X 一面、沿 Z 横跨路面，电线沿 X，也就是顺着路走；帮桩在 +X 一面。
- 电线挂在绝缘子顶上，`ReplaceStreetLights.cs` 里的挂点抄自 `verification.json`；改了横担或绝缘子要一起改，再重跑拉线。弧垂按跨距的 1.2% 到 1.5%，拉线时用 Linecast 查过不碰任何碰撞体，离每根杆子轴线最近约 0.28 米。
- 动了电杆的位置或朝向要重跑 `ReplaceStreetLights.cs` 重建电线，否则线头会悬空。
- 改了 `build_street_lamp.py` 要重跑，再把 FBX 和两套 BaseColor、Normal、HDRP_Mask 拷到 Assets 下，跑 `ImportStreetLamp.cs`。Play Mode 里的观感待用户确认。
