# Tiny Swords: Archipelago of Blades（大世界 2D ARPG Demo）

基于 **Unity 2022.3 LTS (URP 2D)** 与 Pixel Frog 的 **Tiny Swords (Free Pack)** 美术资源包制作的大世界俯视角动作角色扮演（ARPG）Demo，充分利用素材包全部 5 色地形瓦片、5 色阵营兵种与建筑、木桌/缎带/长剑 UI、工具图标、矿石木桩与彩蛋小黄鸭。

---

## 本次大世界版本核心特性

### 1. 五大无缝大世界群岛（5-Biome Open World）
五座风格迥异的岛屿通过宽阔草桥无缝相连，配合实时 **右上角小地图（Minimap）** 与区域切换缎带横幅：
- **中央 · Blue Bastion Sanctuary（蓝方堡垒安全区）**：出生主城，包含 **商人巴纳比（Merchant Barnaby，按 `F` 交易）** 与 **长老牧师（Elder Cleric，按 `F` 免费回满血并刷新技能冷却）**，东南浅海处还藏有一只 **神秘小黄鸭彩蛋**（靠近按 `F` 领取 `Golden Duck Charm` 传说饰品 + 120 金币）！
- **东方 · Emerald Timberwoods（翡翠林地 · 危险 Lv.1）**：黄衣强盗营地 + **可砍伐树木**（用剑砍 3 下变成树桩并掉落 `Oak Timber` 木材进入背包，40 秒后自动重生）+ 强盗头领。
- **西方 · Sunlit Goldfields（金色矿原 · 危险 Lv.2）**：红衣掠夺者营地 + **可开采金矿脉**（挥剑开采直接获得金币与高价值 `Gold Ore Nugget` 金矿石）+ 猩红领主。
- **北方 · Violet Sanctuary（紫罗兰圣殿 · 危险 Lv.3）**：紫衣狂热者、弓手、范围治疗牧师与高阶圣殿骑士。
- **南方 · Obsidian Citadel（黑曜石要塞 · 危险 Lv.4 Boss 区）**：黑铁守卫与世界 Boss **Black Lancer Commander（黑甲枪骑指挥官）**！解放全部 4 座据点触发胜利结算，支持选择 **FREE ROAM（自由继续探索）** 或开启新档。

### 2. 完整背包与装备系统（`B` / `I` / `Tab`）
- **20 格木质背包网格 + 3 个装备槽（武器 / 盾牌 / 饰品）**，采用 Tiny Swords 拼接铁角木桌（`WoodTable`）与凹槽（`WoodTable_Slots`）打造。
- **13 种独立图标道具**（5 阶品质颜色边框：Common / Uncommon / Rare / Epic / Legendary）：包括短剑、战斧、攻城战锤、传说黄金大剑（`Swords.png` 拼接）、橡木盾、神盾、探矿者鹤嘴镐（击杀额外掉金）、黄金小黄鸭饰品、烤肉、圣殿灵药、橡木原木与金矿块。
- 装备穿戴实时更新角色面板数值（攻击力、最大生命、暴击率、移动速度、格挡减伤）。
- 底部统一 **ARPG 快捷栏**：`1` 键即时吃烤肉回血，`2` 键喝圣殿灵药大回血并重置技能冷却。

### 3. 交互式商人市场（安全区靠近商人按 `F`）
- 支持 **BUY GEAR（购买装备与药水）** 与 **SELL BAG（出售背包物品）** 双页签。
- 内置 **SELL ALL ORE/WOOD（一键卖出全部木材与矿石）** 按钮，形成完整的「砍树/挖矿/打怪 → 回城卖货换金币 → 买神装/药水 → 攻略高危据点与 Boss」大世界 ARPG 循环！

---

## 操作按键

| 按键 | 功能 |
|---|---|
| `W A S D` / 方向键 | 八方向移动 |
| `鼠标左键` / `J` | 剑术二段连击（同时可用于砍树与采矿！） |
| `鼠标右键` / `K`（按住） | 举盾格挡；受击前 **0.26s 内精准举盾** 触发 **完美弹反 (PARRY!)** 震晕敌人或反弹箭矢 |
| `Space` / `Left Shift` | 无敌帧冲刺闪避 |
| `Q` / `E` | 旋风斩 AoE 技能 |
| `1` / `2` | 快捷消耗品（`1` 烤肉回血 / `2` 圣殿灵药大回血+重置冷却） |
| `B` / `I` / `Tab` | 打开 / 关闭 背包与装备界面 |
| `F` | 与附近 NPC 交互（打开商店 / 免费治疗 / 拾取海湾彩蛋） |
| `Esc` | 关闭当前界面 / 暂停游戏 |

---

## 快速启动与重建

1. **直接游玩**：解压 [TinySwordsARPG_Windows64.zip](file:///c:/Users/19071/Desktop/Study/ARPG/Builds/TinySwordsARPG_Windows64.zip) 或直接运行 `Builds/Windows/TinySwordsARPG.exe`。
2. **Unity 打开**：在 Unity Hub 中添加 `c:\Users\19071\Desktop\Study\ARPG`（Unity `2022.3.62f3c1`），打开 `Assets/Scenes/MainGame.unity` 点击 Play。
3. **一键重建**：Unity 菜单栏点击 `TinySwords ARPG -> Rebuild Entire Demo Project`。
