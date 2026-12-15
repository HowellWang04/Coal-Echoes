# Assets/Art Resources/Environment/StreetLamp/

## 用途

厂区主路上八十年代样式的木杆路灯，Unity 用的模型、贴图、材质、预制体和杆间电线。

## 内容

- `Models/StreetLamp.fbx`：杆子横担、铁件、灯泡、引下线四个网格，导入时材质按名字重映射到 `Materials/`。
- `Models/StreetLamp_Lines.asset`：主路电杆之间的电线网格，由 `ArtSource/StreetLamp/UnityIntegration/ReplaceStreetLights.cs` 生成，顶点按场景位置算好。
- `Textures/`：`StreetLamp_Wood_` 和 `StreetLamp_Metal_` 两套 BaseColor、Normal、HDRP_Mask。
- `Materials/`：`StreetLamp_Wood`、`StreetLamp_Metal`（烘焙贴图）、`StreetLamp_Glass`（灯泡，不发光）、`StreetLamp_Wire`（引下线和杆间电线），都是 HDRP/Lit，开了 Receive Decals。
- `StreetLamp.prefab`：FBX 的变体，根节点带包住杆子的 CapsuleCollider 和包住水泥帮桩的 BoxCollider，全部子对象标为静态。

## 与其他部分的关系

- 源文件、生成脚本和导入脚本在 `ArtSource/StreetLamp/`。
- 场景里是 `In-Scene Objects/工厂建筑群/07 标识与路灯/路灯` 下的 `StreetLamp*` 实例和 `电线`。

## 注意

- 原点在地面、杆子轴线上；灯挑向本地 +Z，电线沿本地 X。
- `StreetLamp_Lines.asset` 跟着电杆的场景位置走，电杆挪了要重跑 `ReplaceStreetLights.cs`。
