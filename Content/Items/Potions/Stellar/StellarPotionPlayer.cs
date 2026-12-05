using CalamityEntropy.Content.Buffs;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Potions.Stellar
{
    /// <summary>太空药水的效果开关,每帧由增益写入;具体结算都在这里</summary>
    public class StellarPotionPlayer : ModPlayer
    {
        #region 调参旋钮
        public const float FlightSpeedMult = 1.1f;
        public const int WingTimeBonus = 60;            //帧
        public const int TagTimeBonus = 60;             //帧
        public const float GunDamageMult = 1.05f;
        public const int DaybreakFrames = 600;
        public const int StarcellFrames = 600;
        #endregion

        public bool SpaceParkour;
        public bool StardustLash;
        public bool ImbueSolar;
        public bool ImbueStardust;
        public bool Unerring;

        /// <summary>鞭子标记额外持续的帧数,BaseWhip 的自有标记也读它</summary>
        public int TagBonusFrames => StardustLash ? TagTimeBonus : 0;

        public static int TagBonus(Player player) => player.TryGetModPlayer(out StellarPotionPlayer p) ? p.TagBonusFrames : 0;

        public override void ResetEffects() {
            SpaceParkour = false;
            StardustLash = false;
            ImbueSolar = false;
            ImbueStardust = false;
            Unerring = false;
        }

        #region 太空跑酷大师
        public override void PostUpdateEquips() {
            //原版在 UpdateEquips 里按翅膀重写 wingTimeMax,只能在它之后加
            if (SpaceParkour && Player.wingTimeMax > 0) {
                Player.wingTimeMax += WingTimeBonus;
            }
        }

        public override void PostUpdateMiscEffects() {
            if (!SpaceParkour) {
                return;
            }
            float factor = SpaceGravityFactor(Player);
            if (factor < 1f) {
                Player.gravity /= factor;
            }
        }

        public override void PostUpdateRunSpeeds() {
            //与原版 WingAirLogicTweaks 的生效条件一致:有翅膀、在空中、没被钩爪或舌头拴住、没骑坐骑
            if (SpaceParkour && Player.wingsLogic > 0 && Player.velocity.Y != 0f && !Player.merman && !Player.mount.Active && Player.grappling[0] == -1 && !Player.tongued) {
                Player.accRunSpeed *= FlightSpeedMult;
            }
        }

        /// <summary>原版 Player.Update 里太空低重力的系数(0.25~1,颠倒世界 0.1~1),照抄同一公式</summary>
        public static float SpaceGravityFactor(Player player) {
            float size = Main.maxTilesX / 4200f;
            size *= size;
            double divisor = Main.worldSurface / (Main.remixWorld ? 1.0 : 6.0);
            float factor = (float)((player.position.Y / 16f - (60f + 10f * size)) / divisor);
            return MathHelper.Clamp(factor, Main.remixWorld ? 0.1f : 0.25f, 1f);
        }
        #endregion

        #region 百发百中
        public static bool IsGun(Item item) {
            return item.CountsAsClass(DamageClass.Ranged) && (item.useAmmo == AmmoID.Bullet || item.useAmmo == AmmoID.CandyCorn || item.useAmmo == AmmoID.Coin);
        }

        public override void ModifyWeaponDamage(Item item, ref StatModifier damage) {
            if (Unerring && IsGun(item)) {
                damage *= GunDamageMult;
            }
        }
        #endregion

        #region 武器灌注
        private bool Imbued => ImbueSolar || ImbueStardust;

        private static bool ImbuableProjectile(Projectile proj) {
            return (proj.DamageType.CountsAsClass(DamageClass.Melee) || ProjectileID.Sets.IsAWhip[proj.type]) && !proj.noEnchantments;
        }

        private void ApplyImbue(NPC target) {
            if (ImbueSolar) {
                target.AddBuff(BuffID.Daybreak, DaybreakFrames);
            }
            if (ImbueStardust) {
                target.AddBuff(ModContent.BuffType<StarcellDevour>(), StarcellFrames);
            }
        }

        public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone) {
            if (Imbued && item.DamageType.CountsAsClass(DamageClass.Melee)) {
                ApplyImbue(target);
            }
        }

        public override void MeleeEffects(Item item, Rectangle hitbox) {
            if (Imbued && item.DamageType.CountsAsClass(DamageClass.Melee) && !item.noMelee && !item.noUseGraphic) {
                EmitImbueDust(hitbox.TopLeft(), hitbox.Width, hitbox.Height, 3);
            }
        }

        public override void EmitEnchantmentVisualsAt(Projectile projectile, Vector2 boxPosition, int boxWidth, int boxHeight) {
            if (Imbued && ImbuableProjectile(projectile)) {
                EmitImbueDust(boxPosition, boxWidth, boxHeight, 4 * (1 + projectile.extraUpdates));
            }
        }

        //日耀:原版日耀碎片的焰尘带一点余烬;星尘:蓝色灵尘配偶发的金星闪
        private void EmitImbueDust(Vector2 pos, int w, int h, int chance) {
            if (!Main.rand.NextBool(chance)) {
                return;
            }
            if (ImbueSolar) {
                Dust d = Dust.NewDustDirect(pos, w, h, DustID.SolarFlare, 0f, 0f, 100, default, Main.rand.NextFloat(0.9f, 1.3f));
                d.noGravity = true;
                d.velocity *= 0.5f;
                d.velocity.Y -= 0.6f;
            }
            if (ImbueStardust) {
                Dust d = Dust.NewDustDirect(pos, w, h, DustID.DungeonSpirit, 0f, 0f, 100, default, Main.rand.NextFloat(0.8f, 1.15f));
                d.noGravity = true;
                d.velocity *= 0.3f;
                if (Main.rand.NextBool(4)) {
                    Vector2 at = pos + new Vector2(Main.rand.NextFloat(w), Main.rand.NextFloat(h));
                    PRTLoader.NewParticle<PRT_SparkleCal>(at, Main.rand.NextVector2Circular(0.6f, 0.6f), Color.White, Main.rand.NextFloat(0.18f, 0.28f))
                        .Configure(new Color(255, 214, 110), Main.rand.Next(14, 22), Main.rand.NextFloat(-0.08f, 0.08f), 1.3f);
                }
            }
        }
        #endregion

        #region 星尘鞭挞:鞭子标记
        public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers) {
            StellarTagContext.End();
            if (TagBonusFrames > 0 && ProjectileID.Sets.IsAWhip[proj.type]) {
                StellarTagContext.Begin(target, TagBonusFrames);
            }
        }

        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone) {
            if (StellarTagContext.Npc == target.whoAmI) {
                StellarTagContext.Finish(target);
            }
            if (Imbued && ImbuableProjectile(proj)) {
                ApplyImbue(target);
            }
        }

        public override void PostUpdate() {
            if (Player.whoAmI == Main.myPlayer) {
                StellarTagContext.End();
            }
        }
        #endregion
    }

    /// <summary>
    /// 一次鞭子命中的临时上下文,只活在 ModifyHitNPCWithProj → StatusNPC → OnHitNPCWithProj 这一段同步调用里,所以用静态
    /// 原版标记在 StatusNPC 里 AddBuff:已有的走 ReApply(这里直接按传入时长加奖励),新加的在 OnHit 里比对命中前的快照补上
    /// </summary>
    internal static class StellarTagContext
    {
        public static int Npc = -1;
        public static int Bonus;
        private static readonly List<int> before = new();
        private static readonly List<int> handled = new();

        public static void Begin(NPC npc, int bonus) {
            Npc = npc.whoAmI;
            Bonus = bonus;
            before.Clear();
            handled.Clear();
            for (int i = 0; i < NPC.maxBuffs; i++) {
                if (npc.buffTime[i] > 0 && BuffID.Sets.IsATagBuff[npc.buffType[i]]) {
                    before.Add(npc.buffType[i]);
                }
            }
        }

        public static bool TryReApply(int type, NPC npc, int time, int buffIndex) {
            if (Npc != npc.whoAmI || Bonus <= 0 || !BuffID.Sets.IsATagBuff[type]) {
                return false;
            }
            if (npc.buffTime[buffIndex] < time + Bonus) {
                npc.buffTime[buffIndex] = time + Bonus;
            }
            if (!handled.Contains(type)) {
                handled.Add(type);
            }
            return true;
        }

        public static void Finish(NPC npc) {
            for (int i = 0; i < NPC.maxBuffs; i++) {
                int type = npc.buffType[i];
                if (npc.buffTime[i] <= 0 || !BuffID.Sets.IsATagBuff[type]) {
                    continue;
                }
                bool fresh = !before.Contains(type) && !handled.Contains(type);
                if (fresh) {
                    npc.buffTime[i] += Bonus;
                }
                //客户端 AddBuff 先发包再改时长,服务器拿到的还是原时长,改过的要补发一次
                if ((fresh || handled.Contains(type)) && Main.netMode == NetmodeID.MultiplayerClient) {
                    NetMessage.SendData(MessageID.AddNPCBuff, -1, -1, null, npc.whoAmI, type, npc.buffTime[i]);
                }
            }
            End();
        }

        public static void End() {
            Npc = -1;
            Bonus = 0;
            before.Clear();
            handled.Clear();
        }
    }

    public class StellarTagGlobalBuff : GlobalBuff
    {
        public override bool ReApply(int type, NPC npc, int time, int buffIndex) => StellarTagContext.TryReApply(type, npc, time, buffIndex);
    }
}
