using CalamityEntropy.Content.Events.VoidDestroyerAftermath;
using System;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Core.Compat.CWRInflation
{
    /// <summary>
    /// 异界复苏联动——敌怪与 Boss 端统一通胀钩子：
    /// 1) 其余 8 大肉后/月后 Boss + 部件 + 小怪 + 休眠 Boss 在 SetDefaults 乘基础倍率 S_hp_base 与补防，
    ///    随后 CWR 的 GameModeNPC 会自动叠乘残酷 1.5× / 修罗 2.0× / 毁灭 3.0×（乘法可交换，天然联动四档难度）；
    /// 2) VoidSlime 与 VSlimeConstellation 覆写了 ApplyDifficultyAndPlayerScaling 会清零 SetDefaults 倍率，
    ///    因此在 GlobalNPC.ApplyDifficultyAndPlayerScaling 显式补回 S_hp_base × GameModeStatMult；
    /// 3) VoidSlime 每帧在 AI 里覆写 NPC.damage = ScaledContact()，因此接触伤在 ModifyHitPlayer 精准乘回；
    /// 4) VDAftermath 激活后的 37 种神圣/地牢原版余波怪同步放大血量与防御，防刷材料成纸糊。
    /// </summary>
    internal sealed class CWRBossInflation : GlobalNPC
    {
        public override bool IsLoadingEnabled(Mod mod) => CWRCompatBridge.Active;

        public override void SetDefaults(NPC npc) {
            // 1. CE 自有肉后/月后 Boss、体节、召怪、休眠 Boss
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

            // 2. VDAftermath 世界态 37 种原版神圣/地牢余波怪（残酷/修罗下 GameModeNPC 还会再乘 1.5×/2.0×）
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
            // VoidSlime 每帧把 NPC.damage 写回 ScaledContact()，绕过了 SetDefaults 与 GameModeNPC
            float mult = rule.ContactDmgMult * CWRCompatBridge.GameModeStatMult;
            if (mult != 1f) {
                modifiers.SourceDamage *= mult;
            }
        }
    }
}
