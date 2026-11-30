# ArtSource/WorkersDormitory/MainDoorAging/

## 用途

宿舍楼正门两扇门扇的旧漆材质。门原来和窗框共用纯色的 `Dorm_FrameGreen`，近看太新。

## 内容

- `make_door_textures.py`：生成门的底色、法线和 HDRP 遮罩三张贴图。底子是 Industrial Harbour 素材包里的旧漆钢板实拍贴图 `T_OldPaintSteel`，染成门原来的绿色；门脚的积尘、玻璃下沿往下的流痕、把手旁的手磨痕、门脚和两扇门对缝处的掉漆，都取自这张实拍自身的斑驳和划痕，只按高度和离把手的远近决定放在哪，不用噪声函数。在仓库根目录运行。
- `apply-door-material.cs`：导入三张贴图，建材质 `Dorm_MainDoor_OldPaint`，换到场景里两扇门扇的绿漆子网格上；可重跑。

## 与其他部分的关系

- 贴图和材质在 `Assets/Art Resources/Environment/WorkersDormitory/MainDoor/`。
- 场景对象是 `WorkersDormitory/MainDoorLeft_Hinge.001`、`MainDoorRight_Hinge.001` 下的两扇门扇，只换第一个材质槽，玻璃和灰色把手不动；换材质是场景实例上的覆盖，glb 里的原材质没动，窗框仍用 `Dorm_FrameGreen`。
- 材质是 HDRP/Lit 的物体空间三向投影，从门卫室墙面材质复制，做法见 `../../Guardhouse/PolyHaven/CLAUDE.md`。

## 注意

- 一张图盖住两扇门：宽 2.84 米，两扇门的对缝在正中，高 2.55 米，从门底到门顶。门扇网格的物体空间里对缝在 x = 0、门底在 y = 0.48，材质的 Tiling 和 Offset 按这个对位。门的尺寸、门扇网格的原点或玻璃下沿、把手的位置变了，脚本开头的常量和 `apply-door-material.cs` 里的三个尺寸要一起改，否则积尘和磨痕会错位。
- 门扇自带的 UV 是盒式投影，铺不了整扇门的图，只能用三向投影。
- 重新导出 `WorkersDormitory.glb` 后，如果门扇的子网格顺序或材质名变了，场景里的替换会失效，要重跑 `apply-door-material.cs`。
- 主菜单的宿舍楼干净外观（见 `../CleanAging/`）按材质对应关系替换，新材质不在对应表里，门在干净阶段也是旧漆；门在菜单画面里很小，没有另做干净版。
