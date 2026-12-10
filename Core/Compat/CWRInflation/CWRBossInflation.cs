using CalamityEntropy.Content.Events.VoidDestroyerAftermath;
using System;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Core.Compat.CWRInflation
{
    /// <summary>
    /// CWR 联动敌怪与 Boss 通胀:普通 Boss 在 SetDefaults 乘基础倍率(CWR GameModeNPC 自动叠乘难度),
    /// 覆写缩放的 Boss 在 ApplyDifficultyAndPlayerScaling 补乘,每帧覆写接触伤的在 ModifyHitPlayer 乘回
    /// </summary>
    internal sealed class CWRBossInflation : GlobalNPC
    {
        public override bool IsLoadingEnabled(Mod mod) => CWRCompatBridge.Active;

        public override void SetDefaults(NPC npc) {
            //CE 肉后/月后 Boss、体节、召怪与休眠 Boss
            if (CWRInflationTable.TryGetBossRule(npc, out BossRule rule)) {
                if (rule.DefenseBonus != 0) {
                    npc.defense += rule.DefenseBonus;
                }
                if (!rule.OverridesScaling) {
                    CWRCompatBridge.RefreshModeTier();
                    float hpMult = rule.SkipsGameModeNPC
                        ? rule.HpBaseMult * CWRCompatBridge.GameModeStatMult
                        : rule.HpBaseMult;
                    if (hpMult != 1f && npc.lifeMax > 5) {
                        npc.lifeMax = Math.Max(1, (int)Math.Round(npc.lifeMax * hpMult));
                    }
                    if (!rule.ContactOverwrittenInAI && npc.damage > 0) {
                        float dmgMult = rule.SkipsGameModeNPC
                            ? rule.ContactDmgMult * CWRCompatBridge.GameModeStatMult
                            : rule.ContactDmgMult;
                        if (dmgMult != 1f) {
                            npc.damage = Math.Max(1, (int)Math.Round(npc.damage * dmgMult));
                        }
                    }
                }
                npc.life = npc.lifeMax;
                npc.defDamage = npc.damage;
                npc.defDefense = npc.defense;
                return;
            }

            //VDAftermath 余波原版怪(GameModeNPC 会再叠乘难度)
            if (VDAftermath.Active && VDAftermath.StatBoosts.ContainsKey(npc.type)) {
                if (npc.lifeMax > 5) {
                    npc.lifeMax = Math.Max(1, (int)Math.Round(npc.lifeMax * 2.20f));
                }
                if (npc.damage > 0) {
                    npc.damage = Math.Max(1, (int)Math.Round(npc.damage * 1.15f));
                }
                npc.defense += 15;
                npc.life = npc.lifeMax;
                npc.defDamage = npc.damage;
                npc.defDefense = npc.defense;
            }
        }

        public override void ApplyDifficultyAndPlayerScaling(NPC npc, int numPlayers, float balance, float bossAdjustment) {
            if (!CWRInflationTable.TryGetBossRule(npc, out BossRule rule) || !rule.OverridesScaling) {
                return;
            }
            CWRCompatBridge.RefreshModeTier();
            float hpMult = rule.HpBaseMult * CWRCompatBridge.GameModeStatMult;
            if (hpMult != 1f && npc.lifeMax > 5) {
                npc.lifeMax = Math.Max(1, (int)Math.Round(npc.lifeMax * hpMult));
                npc.life = npc.lifeMax;
            }
        }

        public override void ModifyHitPlayer(NPC npc, Player target, ref Player.HurtModifiers modifiers) {
            if (!CWRInflationTable.TryGetBossRule(npc, out BossRule rule) || !rule.ContactOverwrittenInAI) {
                return;
            }
            //VoidSlime 每帧覆写 NPC.damage,绕过 SetDefaults 与 GameModeNPC
            float mult = rule.ContactDmgMult * CWRCompatBridge.GameModeStatMult;
            if (mult != 1f) {
                modifiers.SourceDamage *= mult;
            }
        }
    }
}
