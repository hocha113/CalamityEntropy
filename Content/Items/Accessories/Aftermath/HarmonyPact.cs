using CalamityEntropy.Content.Items.Ammo;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Accessories.Aftermath
{
    public class HarmonyPact : ModItem
    {
        public const float MagicDamage = 0.12f;
        public const float MagicCrit = 5f;

        public override void SetDefaults() {
            Item.width = 34;
            Item.height = 36;
            Item.accessory = true;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.sellPrice(gold: 25);
        }

        public override void UpdateAccessory(Player player, bool hideVisual) {
            player.GetDamage(DamageClass.Magic) += MagicDamage;
            player.GetCritChance(DamageClass.Magic) += MagicCrit;
            //魔力病减半走仓库共用的持续时间减半,与其它来源不叠加
            player.Entropy().halfManaSick = true;
            player.GetModPlayer<HarmonyPactPlayer>().Pact = Item;
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient(ItemID.FragmentNebula, 5)
                .AddIngredient<WraithSoulEssence>(15)
                .AddIngredient<BlazingSunlight>(15)
                .AddTile(TileID.TinkerersWorkbench)
                .Register();
        }
    }

    /// <summary>魔法伤害命中时从目标处迸出两颗星辰;魔法暴击回魔。两者各有 20 帧冷却,都只在拥有者端结算</summary>
    public class HarmonyPactPlayer : ModPlayer
    {
        public const int StarCooldown = 20;             //帧
        public const int StarDamage = 125;              //无职业,按魔法加成放大
        public const float StarKnockback = 2f;
        public const int MaxStars = 18;
        public const float StarBurstSpeed = 7f;         //像素每帧
        public const int ManaRestore = 4;
        public const int ManaCooldown = 20;

        public Item Pact;
        private int starTimer;
        private int manaTimer;

        public override void ResetEffects() {
            Pact = null;
        }

        public override void PostUpdate() {
            if (starTimer > 0) {
                starTimer--;
            }
            if (manaTimer > 0) {
                manaTimer--;
            }
        }

        public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone) => OnMagicHit(target, hit);

        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone) {
            if (proj.type != ModContent.ProjectileType<HarmonyPactStar>()) {
                OnMagicHit(target, hit);
            }
        }

        private void OnMagicHit(NPC target, NPC.HitInfo hit) {
            if (Pact == null || Player.whoAmI != Main.myPlayer || !hit.DamageType.CountsAsClass(DamageClass.Magic)) {
                return;
            }
            if (hit.Crit && manaTimer <= 0 && Player.statMana < Player.statManaMax2) {
                manaTimer = ManaCooldown;
                Player.statMana = Math.Min(Player.statMana + ManaRestore, Player.statManaMax2);
                Player.ManaEffect(ManaRestore);
            }
            if (starTimer > 0) {
                return;
            }
            int type = ModContent.ProjectileType<HarmonyPactStar>();
            int room = MaxStars;
            foreach (Projectile p in Main.ActiveProjectiles) {
                if (p.owner == Player.whoAmI && p.type == type) {
                    room--;
                }
            }
            if (room <= 0) {
                return;
            }
            starTimer = StarCooldown;
            IEntitySource source = Player.GetSource_Accessory(Pact);
            int damage = (int)Player.GetTotalDamage(DamageClass.Magic).ApplyTo(StarDamage);
            int crit = (int)Math.Round(Player.GetTotalCritChance(DamageClass.Magic));
            Vector2 dir = Main.rand.NextVector2Unit();
            for (int i = 0; i < Math.Min(2, room); i++) {
                Vector2 vel = (i == 0 ? dir : -dir.RotatedByRandom(0.6f)) * StarBurstSpeed;
                int index = Projectile.NewProjectile(source, target.Center, vel, type, damage, StarKnockback, Player.whoAmI, target.whoAmI + 1);
                if (index >= 0 && index < Main.maxProjectiles) {
                    Main.projectile[index].CritChance = crit;
                }
            }
        }
    }

    /// <summary>
    /// 调和契约的白色星辰,贴图借原版夜光弹幕 931。先迸开减速,再追向 ai[0] - 1 号敌人(失效就找最近的)
    /// 无职业伤害;收束态、同步、曳光沿用弹药基类
    /// </summary>
    public class HarmonyPactStar : TracerAmmoProj
    {
        public const int BurstFrames = 12;              //迸开减速的帧数
        public const float BurstDrag = 0.9f;
        public const float HomingSpeed = 15f;           //像素每帧
        public const float HomingLerp = 0.08f;
        public const float SearchRange = 1100f;
        public const int RetargetInterval = 10;         //帧
        public static readonly Color Body = new(214, 228, 255);
        public static readonly Color Shade = new(20, 16, 34);
        private static readonly SoundStyle HitSound = SoundID.Item9 with { Volume = 0.3f, Pitch = 0.4f, PitchVariance = 0.2f, MaxInstances = 3, SoundLimitBehavior = SoundLimitBehavior.IgnoreNew };

        private int timer;
        private int target = -1;

        protected override int Updates => 1;
        protected override int Lifetime => 180;

        protected override void SetAmmoDefaults() {
            Projectile.width = Projectile.height = 16;
            Projectile.DamageType = DamageClass.Generic;
            Projectile.tileCollide = false;
        }

        //目标序号由生成方写进 ai[0],不清
        public override void OnSpawn(IEntitySource source) { }

        protected override AmmoTracer CreateTracer() => new(12, 10f, Body) { CoreColor = Color.White };

        protected override void FlightAI() {
            if (timer == 0) {
                target = (int)Projectile.ai[0] - 1;
            }
            timer++;
            if (timer <= BurstFrames) {
                Projectile.velocity *= BurstDrag;
            }
            else {
                if (!Valid(target) || timer % RetargetInterval == 0) {
                    int nearest = FindNearest();
                    if (nearest >= 0 && (!Valid(target) || nearest != target)) {
                        target = nearest;
                    }
                }
                if (Valid(target)) {
                    Vector2 want = (Main.npc[target].Center - Projectile.Center).SafeNormalize(Forward) * HomingSpeed;
                    Projectile.velocity = Vector2.Lerp(Projectile.velocity, want, HomingLerp);
                }
            }
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
            Lighting.AddLight(Projectile.Center, Body.ToVector3() * 0.4f);
        }

        private bool Valid(int index) => index >= 0 && index < Main.maxNPCs && Main.npc[index].active && Main.npc[index].CanBeChasedBy(Projectile);

        private int FindNearest() {
            int best = -1;
            float bestDist = SearchRange;
            foreach (NPC npc in Main.ActiveNPCs) {
                if (!npc.CanBeChasedBy(Projectile)) {
                    continue;
                }
                float d = Vector2.Distance(npc.Center, Projectile.Center);
                if (d < bestDist) {
                    bestDist = d;
                    best = npc.whoAmI;
                }
            }
            return best;
        }

        //阴阳星芒:暗色四角星垫底,白色星芒叠在上面,两者各自随机转角
        protected override void ImpactFX(Vector2 at, Vector2 forward, bool onTile) {
            SoundEngine.PlaySound(HitSound, at);
            PRTLoader.NewParticle<PRT_SparkleCal>(at, Vector2.Zero, Shade, 1f).Configure(Color.Transparent, 12, 0f, 1f, false);
            PRTLoader.NewParticle<PRT_SparkleCal>(at, Vector2.Zero, Color.White, 0.75f).Configure(Body, 12, 0f, 2f);
            for (int i = 0; i < 4; i++) {
                Vector2 dir = (-forward).RotatedBy(Main.rand.NextFloat(-1.2f, 1.2f));
                PRTLoader.NewParticle<PRT_GlowSparkCal>(at, dir * Main.rand.NextFloat(3f, 7f), i % 2 == 0 ? Color.White : Body, Main.rand.NextFloat(0.011f, 0.016f))
                    .Configure(false, Main.rand.Next(8, 12), new Vector2(0.3f, 1.4f));
            }
        }

        protected override void DrawBody(Color lightColor, float opacity) {
            if (opacity <= 0f) {
                return;
            }
            Main.instance.LoadProjectile(ProjectileID.FairyQueenMagicItemShot);
            Texture2D tex = TextureAssets.Projectile[ProjectileID.FairyQueenMagicItemShot].Value;
            Texture2D flare = TextureAssets.Extra[98].Value;
            Vector2 pos = Projectile.Center - Main.screenPosition;
            //照原版夜光的画法:本体半透明,外加十字纺锤光,强度带一点闪烁
            float pulse = 1f + 0.2f * MathF.Cos(Main.GlobalTimeWrappedHourly * 18f + Projectile.whoAmI);
            Main.spriteBatch.Draw(tex, pos, null, (Color.White with { A = 127 }) * opacity, Projectile.rotation, tex.Size() / 2f, 0.9f, SpriteEffects.None, 0f);
            Color cross = (Body with { A = 0 }) * (0.8f * pulse * opacity);
            Vector2 fo = flare.Size() / 2f;
            Main.spriteBatch.Draw(flare, pos, null, cross, 0f, fo, new Vector2(0.2f, 1.6f) * pulse, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(flare, pos, null, cross, MathHelper.PiOver2, fo, new Vector2(0.2f, 1.1f) * pulse, SpriteEffects.None, 0f);
        }
    }
}
