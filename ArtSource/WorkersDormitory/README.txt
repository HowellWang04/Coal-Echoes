矿区洗煤厂员工宿舍

2026年10月4日按用户确认的照片与概念方案制作。

WorkersDormitory.blend 为可编辑 Blender 源文件，建筑按米制作，原点位于地面中央。当前建筑场景名为 WorkersDormitory。WorkersDormitory_Asset 为模型，WorkersDormitory_PreviewOnly 为摄影棚地面、灯光及相机。

三层宿舍，三个入口，四组竖向阳台，共十二个阳台，其中三个开放、九个封闭。主体平面约 32 米乘 9.6 米，包含窗台、阳台和屋顶通风口的完整外包尺寸约 32.71 米乘 11.725 米乘 10.825 米。

模型包含四面砖墙、真实窗洞、分格窗框、部分缺损玻璃、浅室内遮挡、混凝土阳台、门扇、台阶、雨棚、落水管、低女儿墙及通风口。房间内部仅用于遮光，不包含可游玩的室内、楼梯、家具、碰撞体或交互。

Exports 中提供 GLB 与 FBX。两个格式的重新导入检查均通过，均有 14 个网格、106599 个三角面、UV 和材质。导出中不含摄影棚地面、灯光、相机或默认立方体。源文件保留 137 个可分别编辑的网格，导出版本按材质合并。

GLB 内嵌 PBR 材质贴图。FBX 同时保留几何与材质槽，Unity HDRP 使用时需配置 HDRP 材质。Textures 文件夹内提供底色、重建后的切线空间法线、ORM 与 HDRP Mask。HDRP Mask 的红通道为金属度，绿通道为遮蔽，蓝通道为细节遮罩，透明度通道为光滑度。Runoff 为带透明度的局部雨水痕贴图。

砖和混凝土纹理来自本项目已存在的 Industrial_Harbour 资源包。砖底色已派生为灰黄配色，保留原资源。原法线仅存储 RG 信息，宿舍法线已重建 Z 分量后再用于 Blender 和导出。本资产派生贴图延续原资源包的使用授权范围。

Previews 内的 Hero、Front、Rear、Detail 均为实际模型渲染。GLB_Verified 是导出 GLB 重新导入后渲染的结果。Reference 内的 Approved_Concept 是此前用户确认的生成概念图，Original_Reference 是原始圈画照片。

verification.json 记录重新导入检查，asset_report.json 记录规格。当前尚未放入 Unity 场景，未进行 Play Mode 验证。

需要重新生成时，在新的 Blender 进程中先执行 build_dormitory.py，再执行 finish_dormitory.py。verify_and_render.py 用于读取保存的源文件、检查两个导出格式并生成预览。这些脚本按单次资产制作流程使用。


中央入口修订

正面中央的普通门已改为双扇钢框入口大门，门洞宽 2.98 米、高 2.65 米，配套加宽混凝土门套、4.05 米宽雨棚和 3.8 米宽台阶。原门两侧的两扇底层小窗并入入口区域，上层窗户和其他入口保留。Previews 中新增 Dormitory_Entrance.png 入口近景。entrance_revision.json 记录修改范围及 109 个原有网格的几何未变检查。

后门修订

后墙中央增加净宽约 1.2 米的灰绿钢框后门，带玻璃上窗、把手、混凝土门套、紧凑台阶及小雨棚。门扇有独立门轴，默认关闭并向内开启，适应与相邻厂房之间的窄巷。门后仅清出入口空间，完整可游玩室内和开门交互尚未制作。

add_rear_door.py 在未添加后门的源模型上执行一次，保留原有材质和导出标识；apply-rear-door.cs 通过 Unity CLI 更新碰撞并验证开关状态，结果见 rear_door_scene_checks.json。GLB、FBX、Blender 源文件和主场景均已更新。



正门门轴修订

正门两扇门扇从合并网格中拆出，分别挂在 MainDoorLeft_Hinge、MainDoorRight_Hinge 下，门轴在各自门扇外缘、室内一侧，默认关闭，向内各开 80 度。add_main_door_hinges.py 在已有后门的源模型上执行一次，保留原有网格和导出名，结果见 main_door_revision.json。GLB、FBX、Blender 源文件和主场景均已更新，游戏内由 SwingDoor 在开锁后打开。


正门门厅修订

楼中线上的遮光隔墙原来从地面立起，离正门只有半米，正门打开后从两扇门中间侧着露出来。隔墙底边抬到 3.26 米，下面在两道隔墙之间加了一层暗色天花 EntranceHallCeiling，正好在底层窗洞遮挡和门楣之上，开门后看到的是一间低矮的门厅和尽头的后门。open_main_entrance_hall.py 在已拆出正门门轴的源模型上执行一次。GLB、FBX、Blender 源文件和 Unity 里的 GLB 均已更新，场景里的网格引用和碰撞不变。


阳台墙脚修订

正面四组底层封闭阳台从墙面挑出 1.5 米，底面在模型原点以上 0.36 米，下面没有东西；场景里前院地面只比原点高 0.16 米，阳台下露出一道 20 厘米的缝，远看像整栋楼悬空。场景里在每个阳台下加了一块混凝土墙脚 BayFoundation_1 到 BayFoundation_4，是宿舍楼实例下的方块，用 Dorm_Concrete 材质，带碰撞，顶面贴阳台底面，正面和两侧比阳台缩进 6 厘米，往下埋进地面。只改了场景，模型和导出没动；楼体高度、台阶和后墙都没动，后墙墙脚本来就落在模型自带的 Foundation 上。


正门旧漆

两扇正门门扇的绿漆换成带旧漆痕迹的材质，见 MainDoorAging/CLAUDE.md。
