using System;
using System.Collections.Generic;
using UnityEngine;

namespace TinySwordsARPG.Core
{
    public enum GameLanguage
    {
        SimplifiedChinese = 0,
        English = 1
    }

    public static class L10n
    {
        private const string PrefLang = "TinySwords_Language";

        private static bool _initialized;
        private static GameLanguage _current = GameLanguage.SimplifiedChinese;
        private static Font _cjkFont;

        public static GameLanguage Current
        {
            get
            {
                EnsureInit();
                return _current;
            }
        }

        public static event Action<GameLanguage> OnLanguageChanged;

        private static readonly Dictionary<string, (string en, string zh)> Table = new Dictionary<string, (string en, string zh)>
        {
            // Title & Shell
            { "game_title", ("TINY SWORDS", "微剑群岛") },
            { "game_subtitle", ("ARCHIPELAGO OF BLADES · OPEN-WORLD ARPG", "群岛之刃 · 大世界动作角色扮演") },
            { "btn_enter_world", ("ENTER THE WORLD", "进入大世界") },
            { "btn_settings", ("SETTINGS", "系统设置") },
            { "title_prompt", ("EXPLORE 5 ISLANDS · CHOP & MINE · TRADE GEAR · LIBERATE STRONGHOLDS", "探索五大岛屿 · 砍树采矿 · 交易神装 · 解放全部据点") },
            { "paused_title", ("PAUSED", "游戏暂停") },
            { "btn_resume", ("RESUME", "继续冒险") },
            { "btn_restart_world", ("RESTART WORLD", "重新开始") },
            { "btn_title_screen", ("TITLE SCREEN", "返回标题") },
            { "btn_back", ("BACK", "返回") },
            { "btn_free_roam", ("FREE ROAM", "自由探索") },
            { "btn_new_run", ("NEW RUN", "重新开局") },
            { "btn_title_short", ("TITLE", "主菜单") },
            { "end_victory", ("ARCHIPELAGO LIBERATED!", "群岛已全面解放！") },
            { "end_defeat", ("FALLEN IN BATTLE", "英勇战败") },
            { "end_stats_fmt", ("FINAL SCORE: {0}\nGOLD TREASURY: {1} G\nENEMIES SLAIN: {2}\nHERO LEVEL: LV.{3}\nSTRONGHOLDS: {4} / {5}   ·   TIME {6:00}:{7:00}", "最终得分：{0}\n当前金币：{1} G\n击败敌人：{2}\n英雄等级：LV.{3}\n解放据点：{4} / {5}   ·   用时 {6:00}:{7:00}") },

            // Settings (Display, FPS, Language, Audio)
            { "settings_title", ("SETTINGS", "系统设置") },
            { "set_language", ("LANGUAGE", "界面语言") },
            { "set_lang_name", ("English", "简体中文") },
            { "set_display_mode", ("DISPLAY MODE", "显示模式") },
            { "disp_fullscreen", ("FULLSCREEN", "全屏模式") },
            { "disp_windowed", ("WINDOWED", "窗口模式") },
            { "disp_borderless", ("BORDERLESS", "无边框窗口") },
            { "set_resolution", ("RESOLUTION", "分辨率") },
            { "set_fps_limit", ("FPS LIMIT", "帧率上限") },
            { "fps_unlimited", ("UNLIMITED", "无上限") },
            { "set_music", ("MUSIC VOLUME", "音乐音量") },
            { "set_sfx", ("SFX VOLUME", "音效音量") },

            // HUD & Objectives
            { "hud_ready", ("READY", "就绪") },
            { "hud_bag", ("BAG", "背包") },
            { "hud_combo_fmt", ("{0}x COMBO!", "{0} 连击!") },
            { "obj_progress_fmt", ("STRONGHOLDS CLEARED: {0} / {1}", "已解放据点：{0} / {1}") },
            { "obj_all_cleared", ("ALL REGIONS LIBERATED · FREE ROAM", "全部区域已解放 · 自由探索") },
            { "banner_liberated_fmt", ("LIBERATED: {0}!", "据点已解放：{0}!") },
            { "banner_levelup_fmt", ("LEVEL {0} REACHED!  +20 MAX HP  ·  +15% ATK", "升至 {0} 级！最大生命 +20 · 攻击 +15%") },

            // Zones
            { "zone_hub_name", ("Blue Bastion Sanctuary", "蓝方堡垒安全区") },
            { "zone_hub_sub", ("Safe Hub · Shop & Healer", "安全主城 · 商店与治疗") },
            { "zone_east_name", ("Emerald Timberwoods", "翡翠林地") },
            { "zone_east_sub", ("Danger Lv.1 · Chop Trees & Bandits", "危险 Lv.1 · 伐木与强盗") },
            { "zone_west_name", ("Sunlit Goldfields", "金色矿原") },
            { "zone_west_sub", ("Danger Lv.2 · Mine Gold & Raiders", "危险 Lv.2 · 采金矿与掠夺者") },
            { "zone_north_name", ("Violet Sanctuary", "紫罗兰圣殿") },
            { "zone_north_sub", ("Danger Lv.3 · Mystic Cult & Clerics", "危险 Lv.3 · 秘法教团与牧师") },
            { "zone_south_name", ("Obsidian Citadel", "黑曜石要塞") },
            { "zone_south_sub", ("Danger Lv.4 · World Boss Keep", "危险 Lv.4 · 世界 Boss 要塞") },

            // NPCs & Prompts
            { "npc_merchant_name", ("Merchant Barnaby", "商人巴纳比") },
            { "npc_merchant_prompt", ("[F] OPEN SHOP", "[F] 打开商店") },
            { "npc_healer_name", ("Elder Cleric", "长老牧师") },
            { "npc_healer_prompt", ("[F] SANCTUARY HEAL", "[F] 免费圣殿治疗") },
            { "npc_duck_name", ("Mysterious Sea Duck", "神秘海上小黄鸭") },
            { "npc_duck_prompt", ("[F] CLAIM SECRET RELIC", "[F] 领取隐藏彩蛋") },
            { "fx_sanctuary_heal", ("SANCTUARY BLESSING!", "圣殿祝福·全额恢复!") },
            { "fx_lucky_duck", ("LUCKY DUCK! +120 GOLD!", "幸运小黄鸭! +120 金币!") },
            { "fx_parry", ("PARRY!", "完美弹反!") },
            { "fx_block_fmt", ("-{0} BLOCK", "-{0} 格挡") },
            { "fx_chop", ("CHOP!", "砍伐!") },
            { "fx_mine", ("MINE!", "采矿!") },
            { "fx_skills_ready", ("SKILLS READY!", "技能冷却重置!") },
            { "fx_level_fmt", ("LEVEL {0}!", "升级 LV.{0}!") },
            { "fx_gold_fmt", ("+{0} GOLD", "+{0} 金币") },

            // Inventory & Shop
            { "bag_title", ("HERO EQUIPMENT & BAG", "英雄装备与背包") },
            { "shop_title", ("BARNABY'S BASTION MARKET", "巴纳比堡垒市场") },
            { "shop_tab_buy", ("BUY GEAR", "购买装备") },
            { "shop_tab_sell", ("SELL BAG", "出售背包") },
            { "shop_sell_all", ("SELL ALL ORE/WOOD", "一键卖矿/木材") },
            { "shop_gold_fmt", ("YOUR GOLD: {0} G", "当前金币：{0} G") },
            { "eq_weapon", ("WEAPON", "武器") },
            { "eq_shield", ("SHIELD", "盾牌") },
            { "eq_charm", ("CHARM", "饰品") },
            { "eq_empty_fmt", ("Empty {0}", "未装备{0}") },
            { "hero_stats_fmt", ("HERO LV.{0}\nATK:   {1} (+{2})\nHP:    {3} / {4}\nCRIT:  {5}%\nSPD:   {6:0.0}\nBLOCK: {7}%", "英雄等级 LV.{0}\n攻击力：{1} (+{2})\n生命值：{3} / {4}\n暴击率：{5}%\n移动速度：{6:0.0}\n格挡减伤：{7}%") },
            { "bag_select_prompt", ("SELECT AN ITEM", "请选择一件物品") },
            { "bag_select_sub", ("Click a bag slot to inspect, equip, or consume.", "点击任意背包格查看详情、穿戴或使用。") },
            { "bag_select_tip", ("Tip: Press [1] for Roast Meat, [2] for Elixir in battle.", "提示：战斗中按 [1] 吃烤肉回血，按 [2] 喝灵药。") },
            { "btn_use_equip", ("USE / EQUIP", "使用 / 装备") },
            { "btn_equip_gear", ("EQUIP GEAR", "穿戴装备") },
            { "btn_use_item", ("USE ITEM", "立即使用") },
            { "btn_sell_at_shop", ("SELL AT SHOP", "请去商店出售") },
            { "btn_drop", ("DROP", "丢弃") },
            { "shop_empty_bag", ("BAG IS EMPTY", "背包暂无物品") },
            { "shop_welcome", ("MERCHANT BARNABY", "商人巴纳比") },
            { "shop_welcome_sub", ("Browse weapons, shields, potions & sell loot.", "选购武器、盾牌、药水，或出售战利品与矿石。") },
            { "shop_welcome_tip", ("Tip: Chop trees in East woods or mine Gold in West fields!", "提示：去东方砍树或西方挖金矿可快速赚取金币！") },
            { "btn_buy_fmt", ("BUY FOR {0} G", "花费 {0} G 购买") },
            { "btn_need_fmt", ("NEED {0} G", "金币不足 ({0} G)") },
            { "btn_sell_fmt", ("SELL FOR +{0} G", "出售获得 +{0} G") },
            { "msg_bag_full", ("Bag is full!", "背包已满！") },
            { "msg_no_gold", ("Not enough Gold!", "金币不足！") },
            { "msg_hp_full", ("HP is already full!", "生命值已满！") },
            { "msg_no_mat", ("No materials to sell.", "背包里没有可出售的矿石或木材。") },
            { "msg_equipped_fmt", ("Equipped {0}", "已装备：{0}") },
            { "msg_bought_fmt", ("Purchased {0}!", "购买成功：{0}！") },
            { "msg_sold_fmt", ("Sold {0} (+{1}G)", "已出售 {0} (+{1}G)") },
            { "msg_sold_all_fmt", ("Sold {0} materials (+{1}G)!", "已一键售出 {0} 份材料 (+{1}G)！") },
            { "msg_dropped_fmt", ("Discarded {0}", "已丢弃：{0}") },
            { "meta_sell_fmt", ("{0} · {1}   ·   SELL: {2}G", "{0} · {1}   ·   售价：{2}G") },

            // Categories & Rarities
            { "cat_Weapon", ("Weapon", "武器") },
            { "cat_Shield", ("Shield", "盾牌") },
            { "cat_Accessory", ("Accessory", "饰品") },
            { "cat_Consumable", ("Consumable", "消耗品") },
            { "cat_Material", ("Material", "材料") },
            { "rar_Common", ("Common", "普通") },
            { "rar_Uncommon", ("Uncommon", "精良") },
            { "rar_Rare", ("Rare", "稀有") },
            { "rar_Epic", ("Epic", "史诗") },
            { "rar_Legendary", ("Legendary", "传说") },

            // Stat lines
            { "stat_atk_fmt", ("+{0} Attack Damage", "+{0} 攻击力") },
            { "stat_hp_fmt", ("+{0} Max HP", "+{0} 最大生命值") },
            { "stat_spd_fmt", ("+{0:0.0} Move Speed", "+{0:0.0} 移动速度") },
            { "stat_crit_fmt", ("+{0}% Crit Chance", "+{0}% 暴击率") },
            { "stat_guard_fmt", ("+{0}% Shield Block", "+{0}% 格挡减伤") },
            { "stat_gold_fmt", ("+{0} Bonus Gold / Kill", "击杀额外 +{0} 金币") },
            { "stat_heal_fmt", ("Restores {0} HP", "立即回复 {0} 点生命") },
            { "stat_reset_cd", ("Resets Dash & Whirlwind CD", "立即重置冲刺与旋风斩冷却") },
            { "stat_material_hint", ("Trade material — sell to Merchant for Gold.", "采集材料 — 可卖给安全区商人换取金币。") },

            // 13 Items (Name & Description)
            { "item_iron_blade_name", ("Knight's Iron Blade", "骑士铁剑") },
            { "item_iron_blade_desc", ("Trusted standard-issue broadsword of the Blue Bastion.", "蓝方堡垒制式宽刃铁剑，可靠耐用。") },
            { "item_steel_dirk_name", ("Swift Steel Dirk", "疾风钢匕") },
            { "item_steel_dirk_desc", ("Light razor blade prized by scouts for quick strikes and speed.", "轻巧锋利的侦察短刃，提升移速与暴击。") },
            { "item_battle_axe_name", ("Timber Battle Axe", "伐木战斧") },
            { "item_battle_axe_desc", ("Heavy steel cleaver forged to split shields and oak alike.", "沉重精钢战斧，破盾劈木无所不能。") },
            { "item_war_hammer_name", ("Bastion War Hammer", "堡垒攻城战锤") },
            { "item_war_hammer_desc", ("Crushing siege mallet that bolsters both strike power and vitality.", "重型攻城战锤，大幅提升攻击与生命上限。") },
            { "item_royal_blade_name", ("Gilded Royal Blade", "鎏金王权大剑") },
            { "item_royal_blade_desc", ("Masterwork golden greatsword of the Archipelago Kings.", "群岛国王的传世金剑，威力与暴击皆登峰造极。") },
            { "item_oak_buckler_name", ("Oak Knight Buckler", "橡木骑士盾") },
            { "item_oak_buckler_desc", ("Reinforced oak-and-steel heater shield.", "包铁橡木盾牌，增强生命与举盾减伤。") },
            { "item_aegis_shield_name", ("Aegis Bastion Shield", "圣盾·堡垒壁垒") },
            { "item_aegis_shield_desc", ("Gilded tower shield that turns away even a Lancer's charge.", "鎏金重型塔盾，可稳稳抵挡黑甲枪骑的冲锋。") },
            { "item_lucky_pickaxe_name", ("Prospector's Pick", "探矿者鹤嘴镐") },
            { "item_lucky_pickaxe_desc", ("Worn at the belt — grants +5 extra Gold on every enemy slain.", "随身佩带的幸运矿镐，每次击杀额外获得 5 金币。") },
            { "item_lucky_duck_name", ("Golden Duck Charm", "黄金小黄鸭护符") },
            { "item_lucky_duck_desc", ("A mysterious squeaky relic found in the southeastern cove.", "在东南海湾发现的神秘彩蛋护符，全属性大幅提升！") },
            { "item_roast_meat_name", ("Roast Meat", "香烤肉排") },
            { "item_roast_meat_desc", ("Hearty campfire steak. Press [1] anytime to heal 60 HP.", "香气四溢的烤肉，战斗中随时按 [1] 回复 60 生命。") },
            { "item_monk_elixir_name", ("Sanctuary Elixir", "圣殿灵药") },
            { "item_monk_elixir_desc", ("Blessed tonic. Press [2] to heal 130 HP and reset Dash & Whirlwind.", "牧师祝圣的秘药，按 [2] 回 130 血并重置技能冷却。") },
            { "item_oak_timber_name", ("Oak Timber", "橡木原木") },
            { "item_oak_timber_desc", ("Fresh lumber chopped in Emerald Timberwoods. Sell to Barnaby!", "在东方翡翠林地砍伐的优质原木，可卖给商人换金币。") },
            { "item_gold_ore_name", ("Gold Ore Nugget", "金矿原石") },
            { "item_gold_ore_desc", ("Rich gold vein chunk mined in Sunlit Goldfields. High value!", "在西方金色矿原开采的高纯度金矿石，市场售价极高。") },

            // Boss & Camp Names
            { "boss_yellow", ("Timber Bandit Chief", "林地强盗头领") },
            { "boss_red", ("Crimson Warlord", "猩红掠夺领主") },
            { "boss_purple", ("Violet Arch-Templar", "紫罗兰高阶圣殿骑士") },
            { "boss_black", ("Black Lancer Commander", "黑甲枪骑指挥官") },
            { "camp_east", ("Emerald Timberwoods Outpost", "翡翠林地前哨") },
            { "camp_west", ("Sunlit Goldfields Camp", "金色矿原营地") },
            { "camp_north", ("Violet Sanctuary Altar", "紫罗兰圣殿祭坛") },
            { "camp_south", ("Obsidian Citadel", "黑曜石要塞") },
            { "boss_phase2", ("PHASE 2 · IRON GUARD!", "二阶段 · 铁壁反击！") },
            { "boss_phase3", ("PHASE 3 · OBSIDIAN WRATH!", "三阶段 · 黑曜石狂怒！") },
            { "boss_guarding", ("SHIELD BRACE!", "举盾防反！") },
            { "boss_shockwave", ("SHOCKWAVE SLAM!", "震地冲击波！") },

            // New NPCs, Save/Load, Map, Forge, Quests, Classes, Companions, Fishing
            { "btn_continue_save", ("CONTINUE SAVE", "继续存档") },
            { "btn_save_game", ("SAVE PROGRESS", "保存进度") },
            { "msg_game_saved", ("GAME PROGRESS SAVED!", "冒险进度已保存！") },
            { "npc_smith_name", ("Blacksmith Borin", "铁匠博林") },
            { "npc_smith_prompt", ("[F] FORGE & UPGRADE", "[F] 铁匠锻造强化") },
            { "npc_quest_name", ("Captain Aldric", "悬赏官奥德里克") },
            { "npc_quest_prompt", ("[F] QUEST BOARD", "[F] 查看悬赏任务") },
            { "npc_barracks_name", ("War Master Vance", "教官万斯") },
            { "npc_barracks_prompt", ("[F] CLASSES & SQUAD", "[F] 转职与雇佣随从") },

            // Forge & Crafting
            { "forge_title", ("BORIN'S ANVIL & FORGE", "博林铁匠铺·强化与锻造") },
            { "forge_mats_fmt", ("GOLD: {0}G   ·   WOOD: {1}   ·   ORE: {2}   ·   KOI: {3}", "金币：{0}G   ·   橡木：{1}   ·   金矿：{2}   ·   锦鲤：{3}") },
            { "forge_max_level", ("Already at max upgrade level (+5)!", "已达最高强化等级 (+5)！") },
            { "forge_max_short", ("MAX +5", "已满级 +5") },
            { "forge_upg_cost_fmt", ("UPGRADE ({0}G · {1}W · {2}O)", "强化 ({0}G · {1}木 · {2}矿)") },
            { "forge_upgraded_weapon_fmt", ("Weapon forged to +{0}!", "武器成功强化至 +{0}！") },
            { "forge_upgraded_shield_fmt", ("Shield reinforced to +{0}!", "盾牌成功强化至 +{0}！") },
            { "forge_crafted_fmt", ("Crafted {0}!", "成功锻造：{0}！") },
            { "forge_missing_mat", ("Not enough Gold or Materials!", "金币或锻造材料不足！") },
            { "mat_wood_short", ("Wood", "木") },
            { "mat_ore_short", ("Ore", "矿") },
            { "mat_koi_short", ("Koi", "锦鲤") },

            // New Craft & Fishing Items
            { "item_storm_sword_name", ("Stormforged Greatsword", "雷铸巨剑") },
            { "item_storm_sword_desc", ("Hand-forged alloy blade crackling with storm energy.", "铁匠铺秘传锻造的精钢巨剑，暴击与威力出众。") },
            { "item_dragon_bulwark_name", ("Dragonscale Bulwark", "龙鳞壁垒盾") },
            { "item_dragon_bulwark_desc", ("Masterwork fortress shield forged from pure ore and timber.", "秘银与橡木打造的传奇重盾，极大幅度提升生命与格挡。") },
            { "item_angler_ring_name", ("Master Angler's Ring", "钓圣幸运指环") },
            { "item_angler_ring_desc", ("Carved from golden koi scales — boosts speed, crit & loot.", "黄金锦鲤鳞片镶嵌的幸运指环，提升移速、暴击与掉金。") },
            { "item_silver_fish_name", ("Fresh Silver Fish", "鲜嫩银鱼") },
            { "item_silver_fish_desc", ("Caught along the island piers. Restores 45 HP or sell for Gold.", "海岸垂钓所得的鲜鱼，可回复 45 血或卖给商人。") },
            { "item_golden_koi_name", ("Golden Koi", "黄金锦鲤") },
            { "item_golden_koi_desc", ("Rare golden fish prized by Blacksmiths & Merchants alike!", "罕见的黄金锦鲤，高价出售或用于铁匠铺打造幸运指环！") },

            // Quests
            { "quests_title", ("ROYAL QUEST BOARD", "王国悬赏任务板") },
            { "quest_reward_fmt", ("REWARD: {0}", "任务奖励：{0}") },
            { "q_btn_accept", ("ACCEPT", "接取任务") },
            { "q_btn_active", ("IN PROGRESS", "进行中") },
            { "q_btn_claim", ("CLAIM!", "领取奖励") },
            { "q_btn_done", ("COMPLETED", "已完成") },
            { "quest_ready_fmt", ("QUEST READY: {0} (Return to Captain!)", "任务达成：{0}（回主城领奖！）") },
            { "quest_completed_fmt", ("QUEST COMPLETE: {0}!", "完成悬赏：{0}！") },
            { "q_lumber_title", ("Watchtower Timber", "修缮瞭望塔木材") },
            { "q_lumber_desc", ("Chop trees in Emerald Timberwoods and gather 6 Oak Timber.", "前往东方翡翠林地砍伐树木，收集 6 份橡木原木。") },
            { "q_lumber_obj", ("Oak Timber: {0}/{1}", "橡木原木：{0}/{1}") },
            { "q_ore_title", ("Goldfields Prospector", "金色矿原采矿委托") },
            { "q_ore_desc", ("Mine glowing Gold Veins in Sunlit Goldfields for 4 Gold Ore.", "前往西方金色矿原开采闪光矿脉，收集 4 块金矿原石。") },
            { "q_ore_obj", ("Gold Ore: {0}/{1}", "金矿原石：{0}/{1}") },
            { "q_fish_title", ("Coastal Angler", "群岛海钓试炼") },
            { "q_fish_desc", ("Cast your line at any shoreline fishing pier and catch 3 fish.", "在任意海岸钓鱼点按 F 下竿垂钓，成功钓起 3 次渔获。") },
            { "q_fish_obj", ("Catches: {0}/{1}", "成功垂钓：{0}/{1}") },
            { "q_east_title", ("Clear Timberwoods", "清剿翡翠林地强盗") },
            { "q_east_desc", ("Defeat the Yellow Bandit outpost and Chief in the East.", "消灭东方翡翠林地的黄衣强盗营地与头领。") },
            { "q_east_obj", ("East Outpost: {0}/{1}", "解放东方营地：{0}/{1}") },
            { "q_north_title", ("Purge Violet Cult", "净化紫罗兰圣殿") },
            { "q_north_desc", ("Clear the Violet Sanctuary clerics and Arch-Templar in the North.", "攻破北方紫罗兰圣殿的教团牧师与高阶圣殿骑士。") },
            { "q_north_obj", ("North Altar: {0}/{1}", "净化北方圣殿：{0}/{1}") },
            { "q_boss_title", ("Slay the Black Lancer", "讨伐黑甲枪骑指挥官") },
            { "q_boss_desc", ("Conquer the Obsidian Citadel in the South and defeat its Boss.", "进攻南方黑曜石要塞，击败多阶段世界 Boss 黑甲枪骑。") },
            { "q_boss_obj", ("World Boss: {0}/{1}", "讨伐世界 Boss：{0}/{1}") },

            // Classes & Companions
            { "barracks_title", ("CLASS HALL & SQUAD BARRACKS", "职业切换与随从兵营") },
            { "class_0_name", ("Sword Warrior", "剑盾骑士") },
            { "class_0_desc", ("2-Hit Combo · Parry · Whirlwind", "二段连斩 · 盾牌弹反 · 旋风斩") },
            { "class_1_name", ("Marksman Archer", "游侠弓箭手") },
            { "class_1_desc", ("Ranged Arrows · Fast · 5-Arrow Volley", "远程连射 · 高移速暴击 · 五箭齐发") },
            { "class_2_name", ("Royal Lancer", "皇家枪骑兵") },
            { "class_2_desc", ("Long Reach · Heavy Armor · Lance Charge", "超长枪刺 · 高格挡 · 冲锋破阵") },
            { "class_active", ("ACTIVE", "当前职业") },
            { "class_switch", ("SWITCH", "切换职业") },
            { "comp_0_name", ("Blue Archer Ally", "蓝衣弓箭随从") },
            { "comp_0_desc", ("Ranged fire support from afar", "远程风筝输出，自动点射敌人") },
            { "comp_1_name", ("Blue Lancer Ally", "蓝衣枪骑随从") },
            { "comp_1_desc", ("Heavy vanguard tank & melee striker", "前排重装冲锋，替主角吸引火力") },
            { "comp_2_name", ("Blue Monk Ally", "蓝衣牧师随从") },
            { "comp_2_desc", ("Follows & heals you during combat", "随队跟随，战斗中定时为主角回血") },
            { "comp_hired", ("IN SQUAD", "已在队伍中") },
            { "comp_hire_fmt", ("HIRE {0}G", "雇佣 {0}G") },

            // Fishing & World Map
            { "fish_spot_name", ("Fishing Pier", "海边钓鱼点") },
            { "fish_prompt", ("[F] CAST LINE", "[F] 抛竿钓鱼") },
            { "fish_waiting", ("Waiting for bite...", "正在等待鱼儿咬钩...") },
            { "fish_bite_now", ("BITE! PRESS [F] / [SPACE]!", "咬钩了！快按 [F] 或 [空格] 提竿！") },
            { "fish_treasure", ("SUNKEN CHEST! +35 GOLD!", "钓起沉船宝箱! +35 金币!") },
            { "fish_escaped", ("The fish got away...", "鱼儿跑掉了...") },
            { "map_title", ("ARCHIPELAGO WORLD MAP", "微剑群岛 · 大世界地图") },
            { "map_ft_hint", ("Click Blue Bastion or any Liberated Stronghold to Fast Travel!  [M] Close", "点击安全区或任意已解放据点即可快速传送！按 [M] 关闭") },
            { "map_travel", ("FAST TRAVEL", "点击传送") },
            { "map_locked", ("LOCKED", "未解放") },
            { "hud_map", ("MAP", "地图") },
            { "hud_quest_tracker_hdr", ("ACTIVE QUEST", "当前悬赏") },
            { "hud_quest_ready_tag", ("READY TO CLAIM!", "可回城领奖！") }
        };

        private static void EnsureInit()
        {
            if (_initialized) return;
            _initialized = true;
            int saved = PlayerPrefs.GetInt(PrefLang, (int)GameLanguage.SimplifiedChinese);
            _current = saved == (int)GameLanguage.English ? GameLanguage.English : GameLanguage.SimplifiedChinese;
        }

        public static void SetLanguage(GameLanguage lang)
        {
            EnsureInit();
            if (_current == lang) return;
            _current = lang;
            PlayerPrefs.SetInt(PrefLang, (int)_current);
            PlayerPrefs.Save();
            OnLanguageChanged?.Invoke(_current);
        }

        public static void ToggleLanguage()
        {
            SetLanguage(Current == GameLanguage.SimplifiedChinese ? GameLanguage.English : GameLanguage.SimplifiedChinese);
        }

        public static string Get(string key, string fallback = "")
        {
            EnsureInit();
            if (string.IsNullOrEmpty(key)) return fallback;
            if (Table.TryGetValue(key, out var pair))
            {
                return _current == GameLanguage.SimplifiedChinese ? pair.zh : pair.en;
            }
            return string.IsNullOrEmpty(fallback) ? key : fallback;
        }

        public static string Format(string key, params object[] args)
        {
            string fmt = Get(key);
            try { return string.Format(fmt, args); }
            catch { return fmt; }
        }

        public static Font GetCjkFont()
        {
            if (_cjkFont != null) return _cjkFont;
            try
            {
                _cjkFont = Font.CreateDynamicFontFromOSFont(
                    new[] { "Microsoft YaHei", "SimHei", "PingFang SC", "Noto Sans CJK SC", "Segoe UI", "Arial" }, 28);
            }
            catch
            {
                _cjkFont = null;
            }
            if (_cjkFont == null) _cjkFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_cjkFont == null) _cjkFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return _cjkFont;
        }

        public static int ValidateCompleteness(out int emptyEntries)
        {
            emptyEntries = 0;
            foreach (var kv in Table)
            {
                if (string.IsNullOrWhiteSpace(kv.Value.en) || string.IsNullOrWhiteSpace(kv.Value.zh))
                {
                    emptyEntries++;
                }
            }
            return Table.Count;
        }
    }
}
