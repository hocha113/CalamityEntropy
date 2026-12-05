using CalamityEntropy.Content.Buffs;
using CalamityEntropy.Content.Particles;
using CalamityEntropy.Content.Particles.CalamityPorts;
using CalamityEntropy.Core.Dash;
using InnoVault.PRT;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Accessories.Aftermath
{
    /// <summary>破晓护盾:太阳女神宝藏袋 100%,专家物品</summary>
    [AutoloadEquip(EquipType.Shield)]
    public class DaybreakAegis : ModItem
    {
        public const int LifeBonus = 40;
        public const int DashDamage = 2000;             //冲撞与破晓爆炸共用,吃近战加成
        public const float DashKnockback = 9f;          //原版日耀冲刺同值
        public const int DashImmuneFrames = 12;
        public const int FlareBurnFrames = 180;
        //距离与观感对齐原版日耀冲刺(初速 21.9、×0.985 衰减,地面约 25 格、空中约 31 格)
        public const int DashDuration = 30;
        public const float DashDistance = 28 * 16f;
        public const float DashCurve = 0.7f;
        //策划「每秒只能猛冲一次」:时长加锁定正好 60 帧
        public const int DashCooldown = 60 - DashDuration;

        public static readonly int[] ImmuneBuffs = { BuffID.OnFire, BuffID.OnFire3, BuffID.Burning, BuffID.ShadowFlame, BuffID.CursedInferno, BuffID.Daybreak };

        public override void SetDefaults() {
            Item.width = 38;
            Item.height = 52;
            Item.accessory = true;
            Item.defense = 10;
            Item.expert = true;
            Item.rare = ItemRarityID.Expert;
            Item.value = Item.sellPrice(gold: 30);
        }

        public override void UpdateAccessory(Player player, bool hideVisual) {
            player.noKnockback = true;
            player.statLifeMax2 += LifeBonus;
            foreach (int buff in ImmuneBuffs) {
                player.buffImmune[buff] = true;
            }
            player.buffImmune[ModContent.BuffType<FlareBurn>()] = true;
            player.GetModPlayer<DaybreakAegisPlayer>().Aegis = Item;
            player.GetModPlayer<CEDashPlayer>().Offer(CEDashRegistry.Get<DaybreakAegisDash>());
        }
    }

    public class DaybreakAegisPlayer : ModPlayer
    {
        /// <summary>本帧装备着的护盾,给破晓爆炸当生成来源</summary>
        public Item Aegis;

        public override void ResetEffects() {
            Aegis = null;
        }
    }

    /// <summary>
    /// 破晓冲刺:穿敌,撞中的每个敌人吃一次冲撞伤害与耀斑灼烧;每次冲刺第一次撞中时在那个敌人身上引发破晓爆炸
    /// 身前焰盾与身后火羽是两粒 <see cref="PRT_DaybreakAegisFlame"/>,本地与远端在 OnStart 各建一对,存进 EffectData
    /// </summary>
    public class DaybreakAegisDash : CEDashEffect
    {
        public const int SmokePerFrame = 2;
        public static readonly Color Gold = new(255, 214, 120);
        public static readonly Color Ember = new(255, 120, 36);
        private static readonly SoundStyle IgniteSound = SoundID.Item20 with { Volume = 0.55f, Pitch = -0.25f, PitchVariance = 0.1f, MaxInstances = 2 };
        private static readonly SoundStyle HitSound = SoundID.Item74 with { Volume = 0.45f, Pitch = 0.1f, PitchVariance = 0.15f, MaxInstances = 3, SoundLimitBehavior = SoundLimitBehavior.IgnoreNew };

        public override string ID => "DaybreakAegisDash";
        public override int Priority => 16;
        public override bool HitsEnemies => true;
        public override int Duration => DaybreakAegis.DashDuration;
        public override float Distance => DaybreakAegis.DashDistance;
        public override int Cooldown => DaybreakAegis.DashCooldown;
        public override float Curve => DaybreakAegis.DashCurve;

        private sealed class Flames
        {
            public PRT_DaybreakAegisFlame Trail;
            public PRT_DaybreakAegisFlame Shield;
        }

        public override void OnStart(Player player, CEDashState state) {
            if (Main.dedServ) {
                return;
            }
            CEUtils.PlaySound("Dash2", Main.rand.NextFloat(0.8f, 0.9f), player.Center, 6, 0.55f);
            SoundEngine.PlaySound(IgniteSound, player.Center);
            state.EffectData = new Flames {
                Trail = PRT_DaybreakAegisFlame.Spawn(player, state.Direction, true),
                Shield = PRT_DaybreakAegisFlame.Spawn(player, state.Direction, false),
            };
            Vector2 back = -state.Direction;
            PRTLoader.NewParticle<PRT_ShineParticle>(player.Center, Vector2.Zero, Ember, 1.1f).Configure(1f, true, PRTDrawModeEnum.AdditiveBlend, 0f, 10);
            for (int i = 0; i < 12; i++) {
                Vector2 vel = back.RotatedByRandom(0.7f) * Main.rand.NextFloat(4f, 11f);
                PRTLoader.NewParticle<PRT_GlowSparkCal>(player.Center + Main.rand.NextVector2Circular(12f, 18f), vel, Color.Lerp(Ember, Gold, Main.rand.NextFloat()), Main.rand.NextFloat(0.018f, 0.028f))
                    .Configure(false, Main.rand.Next(12, 18), new Vector2(0.35f, 1.4f));
            }
        }

        public override void OnVisuals(Player player, CEDashState state) {
            if (Main.dedServ) {
                return;
            }
            if (state.EffectData is Flames flames) {
                flames.Trail?.Feed(player, state);
                flames.Shield?.Feed(player, state);
            }
            float intensity = 1f - state.Progress;
            Vector2 axis = state.Direction;
            Vector2 side = axis.RotatedBy(MathHelper.PiOver2);
            //炽热尾流:发光烟团从身后翻出来,随冲刺收束变少
            for (int i = 0; i < SmokePerFrame; i++) {
                if (Main.rand.NextFloat() > 0.35f + 0.65f * intensity) {
                    continue;
                }
                Vector2 pos = player.Center - axis * Main.rand.NextFloat(6f, 18f) + side * Main.rand.NextFloat(-14f, 14f);
                Vector2 vel = -axis * Main.rand.NextFloat(1f, 3f) + side * Main.rand.NextFloat(-0.8f, 0.8f);
                PRTLoader.NewParticle<PRT_HeavySmokeCal>(pos, vel, Color.Lerp(Ember, Gold, Main.rand.NextFloat(0.6f)), Main.rand.NextFloat(0.32f, 0.5f))
                    .Configure(0.75f, Main.rand.Next(20, 28), 0.02f, true);
            }
            if (Main.rand.NextFloat() < 0.4f + 0.6f * intensity) {
                Vector2 vel = (-axis).RotatedByRandom(0.5f) * Main.rand.NextFloat(3f, 8f);
                PRTLoader.NewParticle<PRT_GlowSparkCal>(player.Center + side * Main.rand.NextFloat(-16f, 16f), vel, Main.rand.NextBool(3) ? Color.White : Gold, Main.rand.NextFloat(0.014f, 0.022f))
                    .Configure(false, Main.rand.Next(10, 16), new Vector2(0.35f, 1.4f));
            }
            Lighting.AddLight(player.Center, Ember.ToVector3() * (0.6f + 0.6f * intensity));
        }

        public override void OnEnd(Player player, CEDashState state) {
            if (state.EffectData is Flames flames) {
                flames.Trail?.End();
                flames.Shield?.End();
            }
        }

        public override void OnHit(Player player, NPC npc, CEDashState state, ref CEDashHit hit) {
            npc.AddBuff(ModContent.BuffType<FlareBurn>(), DaybreakAegis.FlareBurnFrames);
            if (state.HitCount == 1 && player.whoAmI == Main.myPlayer) {
                SpawnBlast(player, npc, state);
            }
            if (!Main.dedServ) {
                SoundEngine.PlaySound(HitSound, npc.Center);
                Vector2 axis = state.Direction;
                for (int i = 0; i < 8; i++) {
                    Vector2 vel = (-axis).RotatedByRandom(0.9f) * Main.rand.NextFloat(4f, 10f);
                    PRTLoader.NewParticle<PRT_GlowSparkCal>(npc.Center, vel, i % 3 == 0 ? Color.White : Color.Lerp(Ember, Gold, Main.rand.NextFloat()), Main.rand.NextFloat(0.02f, 0.03f))
                        .Configure(false, Main.rand.Next(10, 15), new Vector2(0.35f, 1.4f));
                }
            }
            hit.Damage = DaybreakAegis.DashDamage;
            hit.Knockback = DaybreakAegis.DashKnockback;
            hit.PlayerImmuneFrames = DaybreakAegis.DashImmuneFrames;
            hit.DamageClass = DamageClass.Melee;
        }

        //伤害在这里预套近战加成,暴击率也照近战给;弹幕随生成包同步
        private static void SpawnBlast(Player player, NPC npc, CEDashState state) {
            Item aegis = player.GetModPlayer<DaybreakAegisPlayer>().Aegis;
            var source = aegis != null ? player.GetSource_Accessory(aegis) : player.GetSource_FromThis();
            int damage = (int)player.GetTotalDamage(DamageClass.Melee).ApplyTo(DaybreakAegis.DashDamage);
            float knockback = player.GetTotalKnockback(DamageClass.Melee).ApplyTo(DaybreakAegis.DashKnockback);
            int index = Projectile.NewProjectile(source, npc.Center, state.Direction, ModContent.ProjectileType<DaybreakAegisBlast>(), damage, knockback, player.whoAmI);
            if (index >= 0 && index < Main.maxProjectiles) {
                Main.projectile[index].CritChance = (int)Math.Round(player.GetTotalCritChance(DamageClass.Melee));
            }
        }
    }
}
