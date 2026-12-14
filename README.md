# Tiny Swords: Bastion Blade（2D ARPG Demo）

基于 **Unity 2022.3 LTS (URP 2D)** 与 Pixel Frog 的 **Tiny Swords (Free Pack)** 美术资源包制作的 2D 俯视角动作角色扮演（ARPG）小游戏 Demo。

---

## 目录归类说明

```text
ARPG/
├── Assets/
│   ├── Art/
│   │   ├── TinySwords/            # 从 itch.io 获取并清理过的 Tiny Swords PNG 像素美术原素材
│   │   │   ├── Buildings/         # 城堡、箭塔、房屋等建筑素材（5 色阵营）
│   │   │   ├── Particle FX/       # 尘土、爆炸、火焰、水花等帧动画特效
│   │   │   ├── Terrain/           # 地形瓦片集、树木、灌木、岩石、羊群、金矿、资源图标
│   │   │   ├── UI Elements/       # 羊皮纸面板、按钮、血条、骑士头像、图标
│   │   │   └── Units/             # Warrior / Archer / Lancer / Monk / Pawn 单位帧动画
│   │   └── UI_Compiled/           # 自动拼接并配置 9-Slice 边框的 UI 贴图（面板/按钮/血条）
│   ├── Animations/                # 自动生成的 AnimationClip 与 AnimatorController
│   │   ├── Player/                # 蓝衣骑士（待机/奔跑/格挡/二段连斩）
│   │   ├── Enemies/               # 红衣战士、红衣弓手、紫衣牧师、黑甲枪骑 Boss
│   │   └── Environment/           # 摇曳树木、灌木、海浪泡沫、篝火、羊群
│   ├── Audio/
│   │   ├── BGM/                   # 合成的中世纪奇幻循环背景音乐
│   │   └── SFX/                   # 挥剑、重击、弹反、冲刺、射箭、爆炸、治疗、拾取、升级等音效
│   ├── Prefabs/                   # 角色、敌人、弹道、掉落物、特效预制体
│   ├── Scenes/
│   │   └── MainGame.unity         # 主场景（标题画面动态巡游 + 海岛竞技场 + 完整 HUD/菜单）
│   ├── ScriptableObjects/Config/  # 数值配置表（PlayerStats 与 4 类 EnemyData）
│   ├── Scripts/
│   │   ├── Core/                  # GameManager、CameraRig2D、YSortRenderer、Ease
│   │   ├── Player/                # PlayerController、PlayerStatsData
│   │   ├── Combat/                # HealthSystem、HitStopManager、Projectile2D、FloatingDamageText、FX
│   │   ├── Enemies/               # EnemyBase、EnemyMeleeAI、EnemyArcherAI、EnemyMonkAI、EnemyData
│   │   ├── World/                 # WaveSpawner、PickupItem、AmbientCloud
│   │   ├── Audio/                 # AudioManager（独立音乐/音效音量与暂停压低）
│   │   ├── UI/                    # GameHUD、GameShellUI
│   │   └── Editor/                # TinySwordsProjectBuilder、TinySwordsAudioSynth（一键重建）
│   └── Tilemaps/                  # 切片生成的草地、悬崖与海洋 Tile 资产
├── Docs/
│   └── Design_And_Architecture.md # 系统架构、战斗机制与扩展指南
├── RawAssets/
│   ├── Tiny_Swords_Free_Pack.zip  # 原始下载压缩包归档（不进入 Unity Assets 避免污染）
│   └── TinySwords_Aseprite/       # 原始 .aseprite 源文件归档
├── Packages/                      # Unity URP 2D 依赖清单
└── ProjectSettings/               # Unity 工程设置（Pixel Perfect、关闭 AA、60Hz 物理步长）
```

---

## 快速运行

1. 打开 **Unity Hub**，点击 **Add / 添加项目**，选择本文件夹 `c:\Users\19071\Desktop\Study\ARPG`（推荐 Unity `2022.3.62f3c1` 或同系列 2022.3 LTS）。
2. 在 Project 窗口打开 `Assets/Scenes/MainGame.unity`，点击顶部 **Play** 按钮即可试玩。
3. 如需修改素材或数值后一键重新生成切片、动画、音频与场景，可点击 Unity 顶部菜单：
   `TinySwords ARPG -> Rebuild Entire Demo Project`。
4. 如果已执行过构建验证，也可直接运行 `Builds/Windows/TinySwordsARPG.exe` 体验独立打包版本。

---

## 操作按键

| 按键 | 功能 |
|---|---|
| `W A S D` / 方向键 | 八方向移动 |
| `鼠标左键` / `J` | 剑术二段连击（支持输入缓冲与第二段重斩击退） |
| `鼠标右键` / `K`（按住） | 举盾格挡（减伤 75%）；在受击前 **0.26s 内精准举盾** 触发 **完美弹反 (PARRY!)**：零伤、震晕近战敌人或**反弹弓箭** |
| `Space` / `Left Shift` | 无敌帧闪避冲刺（带尘土特效） |
| `Q` / `E` | 旋风斩 AoE 技能（360° 范围爆发 + 强击退，4.2s 冷却） |
| `Esc` | 暂停 / 恢复游戏（可调音乐与音效音量） |

---

## 美术资源致谢

- **Tiny Swords (Free Pack)** by **Pixel Frog** — 来源：[itch.io/tiny-swords](https://pixelfrog-assets.itch.io/tiny-swords)
