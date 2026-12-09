using CalamityEntropy.Content.Events.VoidDestroyerAftermath;
using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess;
using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace CalamityEntropy.Core.Compat.CWRInflation
{
    /// <summary>
    /// 异界复苏联动——弹幕端统一通胀钩子：
    /// 1) 42 种护甲被动 / 饰品触发 / 坐骑 / 固定伤书签友方弹幕按所属阶段乘 S_wpn；
    /// 2) Ratziel / HorizonssKey 成长仆从因以未缩放的 Item.damage 写入 originalDamage，在 ModifyHitNPC 实时应用成长倍率；
    /// 3) CE 肉后/月后 Boss 敌对弹幕按 Architecture A（已继承 NPC.damage×StatMult）/ Architecture B（硬编码）精准缩放；
    /// 4) VDAftermath 世界态 37 种原版余波敌怪发出的敌对弹幕同步放大；
    /// 5) 太阳女神（SunGoddess）全部秒杀弹幕严格豁免。
    /// </summary>
    internal sealed class CWRProjInflation : GlobalProjectile
    {
        public override bool IsLoadingEnabled(Mod mod) => CWRCompatBridge.Active;

        public override void OnSpawn(Projectile projectile, IEntitySource source) {
            if (projectile.damage <= 0) {
                return;
            }

            // 1. 友方固定伤衍生弹幕（护甲被动 / 饰品触发 / 书签仆从）
            if (projectile.friendly && !projectile.hostile) {
                float friendlyMult = CWRInflationTable.GetFriendlyProcMult(projectile);
                if (friendlyMult != 1f) {
                    projectile.damage = Math.Max(1, (int)Math.Round(projectile.damage * friendlyMult));
                    if (projectile.originalDamage > 0) {
                        projectile.originalDamage = Math.Max(1, (int)Math.Round(projectile.originalDamage * friendlyMult));
                    }
                }
                return;
            }

            // 2. 敌对弹幕缩放
            if (!projectile.hostile) {
                return;
            }

            // 太阳女神秒杀弹幕硬性豁免
            if (source is EntitySource_Parent { Entity: NPC srcNpc } && srcNpc.ModNPC is SunGoddess) {
                return;
            }

            // 2a. CE 自有敌对弹幕（含 Architecture A 与 Architecture B 基类族）
            if (CWRInflationTable.TryGetHostileProjRule(projectile, out HostileProjRule rule)) {
                float mult = rule.ScalesWithProjModeMult
                    ? rule.Mult * CWRCompatBridge.ProjModeMult
                    : rule.Mult;
                if (mult != 1f) {
                    projectile.damage = Math.Max(1, (int)Math.Round(projectile.damage * mult));
                }
                return;
            }

            // 2b. VDAftermath 世界态 37 种原版神圣/地牢余波怪发出的原版敌对弹幕
            if (VDAftermath.Active
                && source is EntitySource_Parent { Entity: NPC aftermathNpc }
                && VDAftermath.StatBoosts.ContainsKey(aftermathNpc.type)) {
                float mult = 1.35f * CWRCompatBridge.ProjModeMult;
                projectile.damage = Math.Max(1, (int)Math.Round(projectile.damage * mult));
            }
        }

        public override void ModifyHitNPC(Projectile projectile, NPC target, ref NPC.HitModifiers modifiers) {
            if (!projectile.friendly || projectile.hostile) {
                return;
            }
            GrowthWeaponKind growthMinion = CWRInflationTable.GetGrowthMinionKind(projectile);
            if (growthMinion == GrowthWeaponKind.None) {
                return;
            }
            float mult = CWRInflationTable.GetGrowthWeaponMult(growthMinion);
            if (mult != 1f) {
                modifiers.SourceDamage *= mult;
            }
        }
    }
}
