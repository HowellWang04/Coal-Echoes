# ArtSource/NeedleGrass/

## 用途

芨芨草草墩的生成脚本、厂门外的摆放脚本和检查截图。芨芨草是贺兰山脚下常见的大株丛生草，直立成墩，比 RockyDesert 包里那种细枝枯草大得多，用来让厂门外的地面不只有一种植物。

## 内容

- `Scripts/make_needle_grass.py`：用 Python 生成三种大小的草墩，每根草叶是一条细长的面片，每种两级 LOD，写成 OBJ；草叶贴图是程序画的四种色调竖条，颜色取自包里 `T_DeadGrass_A1` 的平均色。改了参数重跑后，在 Unity 里重新导入 OBJ 即可，预制体不用重做。
- `place-gate-needle-grass.cs`：通过 Unity MCP 执行的 Editor 方法体，固定随机种子，重跑会删掉旧的 `门口芨芨草` 并生成同样的布局。
- `tussock-close.png`：三丛草墩的近景。`after-eye.png`：出生点看厂门。`after-road.png`：从门外土路远处看厂门。`after-cover.png`：作品集封面机位。

## 与其他部分的关系

- 生成结果在 `Assets/Art Resources/Environment/NeedleGrass/`：`NeedleGrass_01` 到 `03` 三个预制体（约 1.5、1.25、0.95 米高），各自的 LOD0、LOD1 两个 OBJ，贴图 `T_NeedleGrass` 和材质 `M_NeedleGrass`。材质从 `MI_DeadGrass_A` 复制了透明裁剪、双面和透射设置，但不引用包里的贴图，新克隆的仓库里也能显示。
- 主场景 `In-Scene Objects/工厂大门/门口芨芨草` 下约 100 丛，沿用 `../FactoryGateGrass/` 的墙体坐标系和厂门连接路中线，避开原有枯草。
- 摩托车和玩家出生点的位置从场景里读；封面机位抄自 `../Portfolio/GateCover/render_gate_cover.cs`，改了封面机位要同步。

## 注意

- 只放门外：路中线 6.2 米内、门洞前 9 米、门卫室外 2.4 米、摩托车 2.6 米、出生点 2.2 米、两张宣传画 3.2 米内不放；从封面机位看会挡住摩托车的位置也不放。
- 草墩之间至少隔 1.1 米，离枯草至少 0.8 米；随机分布成小片，墙根和远处路肩另外补种。
- 草叶法线统一朝上偏外，和包里枯草改过法线后的光照一致。LOD1 去掉约三分之二的草叶、剩下的加宽，不投影；画面上约 1.2% 高时剔除。
- 草叶没有碰撞，也没有风吹摆动。
