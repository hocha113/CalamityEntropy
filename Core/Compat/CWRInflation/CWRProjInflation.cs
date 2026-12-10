using CalamityEntropy.Content.Events.VoidDestroyerAftermath;
using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess;
using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace CalamityEntropy.Core.Compat.CWRInflation
{
    /// <summary>CWR 联动弹幕通胀:缩放友方固定伤衍生、成长仆从、CE 敌对弹幕与 VDAftermath 原版弹幕,豁免太阳女神</summary>
    internal sealed class CWRProjInflation : GlobalProjectile
    {
        public override bool IsLoadingEnabled(Mod mod) => CWRCompatBridge.Active;

        public override void OnSpawn(Projectile projectile, IEntitySource source) {
            if (projectile.damage <= 0) {
                return;
            }

            //友方固定伤衍生弹幕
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

            if (!projectile.hostile) {
                return;
            }

            //豁免太阳女神秒杀弹幕
            if (source is EntitySource_Parent { Entity: NPC srcNpc } && srcNpc.ModNPC is SunGoddess) {
                return;
            }

            //CE 敌对弹幕
            if (CWRInflationTable.TryGetHostileProjRule(projectile, out HostileProjRule rule)) {
                float mult = rule.ScalesWithProjModeMult
                    ? rule.Mult * CWRCompatBridge.ProjModeMult
                    : rule.Mult;
                if (mult != 1f) {
                    projectile.damage = Math.Max(1, (int)Math.Round(projectile.damage * mult));
                }
                return;
            }

            //VDAftermath 余波怪发出的原版敌对弹幕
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
