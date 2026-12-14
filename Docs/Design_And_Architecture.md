# Tiny Swords: Bastion Blade — 系统设计与架构文档

## 1. 核心玩法循环（Core Loop）

- **目标**：守护蓝方海岛堡垒，抵御 3 波逐步升级的敌军攻势并击败最终 Boss **Black Lancer Commander（黑甲枪骑指挥官）**。
- **战斗动词**：移动走位 + 剑术二段连击 + 举盾格挡 / 完美弹反（可反弹箭矢）+ 无敌帧冲刺 + 旋风斩技能。
- **成长与续航**：击败敌人掉落 **金币（Gold）** 与 **烤肉（Meat）**；金币提供分数与经验（XP），升级自动提升最大生命值（+20 Max HP）、恢复血量并增强 15% 攻击力；烤肉即时回复生命。
- **胜负与重开**：清空 3 波触发 **Victory** 结算，生命归零触发 **Defeat** 结算；均支持一键无残留重新开始（`SceneManager.LoadScene` 干净重载）。

---

## 2. 敌人生态与波次设计

| 敌人类型 | 美术素材 | 行为特征 |
|---|---|---|
| **Crimson Raider** (`EnemyMeleeAI`) | Red Warrior | 近战追击、攻击前金光预警（便于弹反）、近身突刺 |
| **Crimson Marksman** (`EnemyArcherAI`) | Red Archer | 保持中远距离风筝走位，近身会自动后撤，发射可被玩家完美弹反的箭矢 |
| **Violet Cleric** (`EnemyMonkAI`) | Purple Monk | 远离玩家，优先寻找受伤友军并引导范围治疗光环（高优先级击杀目标） |
| **Black Lancer Commander** (`EnemyMeleeAI`, Boss) | Black Lancer | 第 3 波 Boss，拥有独立顶部 Boss 血条、高击退抗性、远距离枪刺突进与高额掉落 |

---

## 3. 技术架构要点

### 3.1 2D URP 与 Pixel-Perfect 渲染
- 所有 Tiny Swords 贴图统一配置为：`FilterMode = Point`、`PPU = 64`、关闭 `MipMap`、无压缩 (`Uncompressed`)、`MaxSize = 4096`（防止 `3840x320` 的 `Lancer_Idle` 与 `3072x192` 的 `Water Foam` 被降采样导致切片错位）。
- 摄像机挂载 URP 原生 `UnityEngine.Rendering.Universal.PixelPerfectCamera`（`assetsPPU = 64`, `refResolution = 640x360`），全局关闭 Anti-Aliasing 与 Anisotropic Filtering。
- 物理固定步长 `Time.fixedDeltaTime = 1/60f`，所有动态 `Rigidbody2D` 开启 `Interpolate`，摄像机在 `LateUpdate` 跟踪以消除像素抖动。

### 3.2 2.5D 俯视角深度排序 (`YSortRenderer`)
- 所有角色、树木、灌木、建筑、岩石、掉落物位于同一 `Entities` Sorting Layer，通过 `sortingOrder = RoundToInt(-y * 100)` 实时或静态排序，实现自然的前后遮挡关系。

### 3.3 打击感与反馈层 (`Game Feel`)
- **顿帧 (`HitStopManager`)**：使用 `Time.unscaledDeltaTime` 驱动短时 `timeScale = 0.05`，同时与 `GameManager.State == Paused` 互锁，避免顿帧破坏暂停状态。
- **屏幕震动 (`CameraRig2D`)**：基于 Perlin 噪声与平方衰减（Trauma²）的镜头震动，叠加在平滑跟随与前瞻偏移之上。
- **缓动工具 (`Ease`)**：默认运行于 `unscaledDeltaTime`，确保暂停菜单、过渡淡入淡出、升级弹窗在 `timeScale = 0` 时依旧丝滑。
- **音频系统 (`AudioManager`)**：使用编辑器合成的 16 个无损 16-bit PCM WAV 音效与循环 BGM，内置 ±8% 音高随机防止重复听觉疲劳，暂停时音乐自动衰减约 -6 dB。

### 3.4 自动化构建管线 (`TinySwordsProjectBuilder`)
- 使用 `ISpriteEditorDataProvider` + `ISpriteNameFileIdDataProvider` 规范化切片。
- 自动将 Tiny Swords 模块化 UI 散图（`RegularPaper`、`BigBlueButton`、`BigRedButton`、`BigBar_Base`）拼接为紧凑的 9-Slice 贴图，解决直接拉伸出现透明缝隙的问题。
- 可在 Unity Editor 中一键全量重建资产、动画、预制体与场景，便于二次开发与数值迭代。
