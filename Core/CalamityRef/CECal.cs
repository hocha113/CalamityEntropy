using CalamityEntropy.Common;
using System;
using Terraria;

namespace CalamityEntropy.Core.CalamityRef
{
    /// <summary>灾厄联动语义层(有灾厄读细档,无灾厄回落原版映射;禁止 using static)</summary>
    internal static class CECal
    {
        #region 进度 · 一对一

        public static bool DownedDesertScourge => CERef.Has  //荒漠灾虫(1.6)
            ? CERef.GetDowned(CERef.DownedFlag.DesertScourge)
            : NPC.downedSlimeKing;

        public static bool DownedHiveMind => CERef.Has  //腐巢意志(3.98)
            ? CERef.GetDowned(CERef.DownedFlag.HiveMind)
            : NPC.downedBoss2;

        public static bool DownedPerforator => CERef.Has  //血肉宿主(3.99)
            ? CERef.GetDowned(CERef.DownedFlag.Perforator)
            : NPC.downedBoss2;

        public static bool DownedSlimeGod => CERef.Has  //史莱姆之神(6.7)
            ? CERef.GetDowned(CERef.DownedFlag.SlimeGod)
            : EDownedBosses.downedApsychos;

        public static bool DownedCryogen => CERef.Has  //严寒之神(8.5)
            ? CERef.GetDowned(CERef.DownedFlag.Cryogen)
            : NPC.downedMechBossAny;

        public static bool DownedAquaticScourge => CERef.Has  //水澜灾虫(9.5)
            ? CERef.GetDowned(CERef.DownedFlag.AquaticScourge)
            : EDownedBosses.downedLuminaris;

        public static bool DownedBrimstoneElemental => CERef.Has  //硫火元素(10.5)
            ? CERef.GetDowned(CERef.DownedFlag.BrimstoneElemental)
            : NPC.downedMechBoss1 && NPC.downedMechBoss2 && NPC.downedMechBoss3;

        public static bool DownedPlaguebringer => CERef.Has && CERef.GetDowned(CERef.DownedFlag.Plaguebringer);  //瘟疫使者(14.5),无灾厄恒 false

        public static bool DownedRavager => CERef.Has  //蹂躏者(16.5)
            ? CERef.GetDowned(CERef.DownedFlag.Ravager)
            : NPC.downedAncientCultist;

        public static bool DownedAstrumDeus => CERef.Has  //星璇之神(17.5)
            ? CERef.GetDowned(CERef.DownedFlag.AstrumDeus)
            : NPC.downedAncientCultist;

        public static bool DownedDragonfolly => CERef.Has && CERef.GetDowned(CERef.DownedFlag.Dragonfolly);  //愚人龙(18.6),无灾厄恒 false

        public static bool DownedCeaselessVoid => CERef.Has  //无尽虚空(19.6)
            ? CERef.GetDowned(CERef.DownedFlag.CeaselessVoid)
            : EDownedBosses.downedNihilityTwin;

        public static bool DownedStormWeaver => CERef.Has  //风暴编织者(19.61)
            ? CERef.GetDowned(CERef.DownedFlag.StormWeaver)
            : EDownedBosses.downedNihilityTwin;

        public static bool DownedSignus => CERef.Has  //西格纳斯(19.62)
            ? CERef.GetDowned(CERef.DownedFlag.Signus)
            : EDownedBosses.downedNihilityTwin;

        public static bool DownedPolterghast => CERef.Has  //幽花(20)
            ? CERef.GetDowned(CERef.DownedFlag.Polterghast)
            : EDownedBosses.downedNihilityTwin;

        public static bool DownedBoomerDuke => CERef.Has && CERef.GetDowned(CERef.DownedFlag.BoomerDuke);  //老公爵(20.5),无灾厄恒 false

        public static bool DownedPrimordialWyrm => CERef.Has  //渊海灾虫(23.5)
            ? CERef.GetDowned(CERef.DownedFlag.PrimordialWyrm)
            : EDownedBosses.downedCruiser;

        #endregion

        #region 进度 · 一对多

        public static bool DownedCalamitasClone(bool ownFallback) {  //灾厄之影(11.7)
            return CERef.Has ? CERef.GetDowned(CERef.DownedFlag.CalamitasClone) : ownFallback;
        }

        public static bool DownedProvidence(bool ownFallback) {  //亵渎天神(19)
            return CERef.Has ? CERef.GetDowned(CERef.DownedFlag.Providence) : ownFallback;
        }

        public static bool DownedDoG(bool ownFallback) {  //神明吞噬者(21)
            return CERef.Has ? CERef.GetDowned(CERef.DownedFlag.DoG) : ownFallback;
        }

        public static bool DownedYharon(bool ownFallback) {  //丛林龙(22)
            return CERef.Has ? CERef.GetDowned(CERef.DownedFlag.Yharon) : ownFallback;
        }

        public static bool DownedExoMechs(bool ownFallback) {  //星流巨械(22.99)
            return CERef.Has ? CERef.GetDowned(CERef.DownedFlag.ExoMechs) : ownFallback;
        }

        public static bool DownedCalamitas(bool ownFallback) {  //至尊灾厄(23)
            return CERef.Has ? CERef.GetDowned(CERef.DownedFlag.Calamitas) : ownFallback;
        }

        #endregion

        #region 难度与事件

        public static bool IsRevengeance => CERef.Has ? CERef.GetRevengeance() : Main.expertMode;
        public static bool IsDeathMode => CERef.Has ? CERef.GetDeathMode() : Main.masterMode;  //不与 EntropyMode 叠加
        public static bool IsBossRushActive => CERef.Has && CERef.GetBossRushActive();
        public static bool DownedBossRush => CERef.Has && CERef.GetDowned(CERef.DownedFlag.BossRush);

        #endregion

        #region 群系

        public static bool ZoneAstral(Player player, bool ownFallback) {
            return CERef.Has ? CERef.GetZoneAstral(player) : ownFallback;
        }

        public static bool ZoneSulphur(Player player, bool ownFallback) {
            return CERef.Has ? CERef.GetZoneSulphur(player) : ownFallback;
        }

        public static bool ZoneAbyssLayer4(Player player, bool ownFallback) {
            return CERef.Has ? CERef.GetZoneAbyssLayer4(player) : ownFallback;
        }

        #endregion

        #region NPC 状态

        public static bool NPCEnraged(NPC npc) {
            return CERef.Has ? CERef.GetNPCEnraged(npc) : false;
        }

        public static bool NPCIncreasingDefenseOrDR(NPC npc) {
            return CERef.Has ? CERef.GetNPCIncreasingDefenseOrDR(npc) : false;
        }

        public static float GetDisplayDR(NPC npc) {
            return CERef.Has ? CERef.GetNPCDR(npc) : 0f;
        }

        #endregion

        #region 灾厄表现层注册

        /// <summary>把自有 Boss 从属部件加入灾厄血条排除表(无灾厄时空操作)</summary>
        public static void ExcludeFromCalBossBar(int npcType) {
            if (!CERef.Has || npcType <= 0) {
                return;
            }
            CERef.Call("ExcludeBossFromHealthBar", npcType);
        }

        #endregion

        #region 灾厄装备旗标写入

        //以下均为灾厄每帧复位的装备旗标,须每帧写入(无灾厄时空操作)

        /// <summary>血神圣杯:+25% 生命上限与伤害延迟结算</summary>
        public static void GrantChaliceOfTheBloodGod(Player player, bool showHeart) {
            if (!CERef.Has) {
                return;
            }
            CERef.SetChaliceOfTheBloodGod(player, true);
            CERef.SetChaliceHeartStyle(player, showHeart);
        }

        /// <summary>阴阳吸星石:受击光环、移速跳跃、荆棘与命中回血</summary>
        public static void GrantAbsorber(Player player) {
            if (!CERef.Has) {
                return;
            }
            CERef.SetAbsorber(player, true);
        }

        /// <summary>辐辉:按缺失生命动态再生与 DoT 削减</summary>
        public static void GrantRadiance(Player player) {
            if (!CERef.Has) {
                return;
            }
            CERef.SetPurity(player, true);
        }

        /// <summary>仅同步灾厄飞行条显示,翼力由调用方补充</summary>
        public static void GrantInfiniteFlight(Player player) {
            if (!CERef.Has) {
                return;
            }
            CERef.SetInfiniteFlight(player, true);
        }

        /// <summary>写入灾厄深渊三项视野量(strength 0-1)</summary>
        public static void GrantAbyssVision(Player player, float strength) {
            if (!CERef.Has || strength <= 0f) {
                return;
            }
            strength = Math.Clamp(strength, 0f, 1f);
            CERef.AddAbyssDarkness(player, -1.5f * strength);                 //减黑暗强度
            CERef.AddAbyssGlowMultiplier(player, 2f * strength);              //主光环半径倍率
            CERef.AddAbyssFlashlightWidthMultiplier(player, 0.5f * strength); //手电筒光束宽度
        }

        #endregion

        /// <summary>双注册守卫:灾厄在场且所需灾厄类型均已解析</summary>
        public static bool CalChainReady(params int[] calTypes) {
            if (!CERef.Has) {
                return false;
            }
            if (calTypes == null) {
                return true;
            }
            for (int i = 0; i < calTypes.Length; i++) {
                if (calTypes[i] <= 0) {
                    return false;
                }
            }
            return true;
        }
    }

    internal static class CECalRecipeExtensions
    {
        /// <summary>灾厄在场且该内容存在时用灾厄原料,否则回落自有/原版原料</summary>
        public static Recipe AddCalOrOwn(this Recipe recipe, int calType, int ownType, int stack = 1) {
            if (!CERef.Has || calType <= 0) {
                return recipe.AddIngredient(ownType, stack);
            }
            return recipe.AddIngredient(calType, stack);
        }

        public static Recipe AddCalOrOwn(this Recipe recipe, int calType, int calStack, int ownType, int ownStack) {
            if (!CERef.Has || calType <= 0) {
                return recipe.AddIngredient(ownType, ownStack);
            }
            return recipe.AddIngredient(calType, calStack);
        }

        public static Recipe AddCalTileOrOwn(this Recipe recipe, int calTileType, int ownTileType) {
            if (!CERef.Has || calTileType <= 0) {
                return recipe.AddTile(ownTileType);
            }
            return recipe.AddTile(calTileType);
        }
    }
}
