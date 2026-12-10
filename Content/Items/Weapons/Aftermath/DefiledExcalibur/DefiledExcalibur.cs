using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.Aftermath.DefiledExcalibur
{
    /// <summary>
    /// 玷污圣剑:原版断钢剑的挥剑动画,刀光与命中闪光换成血红色、范围放大到 1.45 倍
    /// 刀光命中时为玩家恢复 2 点生命(10 帧冷却),并在目标周围召出一道虚空邪教徒的黑色幻影,直线冲穿目标(60%)
    /// </summary>
    public class DefiledExcalibur : ModItem
    {
        public const int BaseDamage = 370;
        public const int HealAmount = 2;
        public const int HealCooldown = 10;
        public const float PhantomMult = 0.6f;
        private const int UseFrames = 20;
        private const float BaseKnockback = 6f;
        private const int SpriteSize = 78;
        private const int SellGold = 24;
        private const int BearingCost = 10;

        public override void SetDefaults() {
            Item.width = SpriteSize;
            Item.height = SpriteSize;
            Item.damage = BaseDamage;
            Item.DamageType = DamageClass.Melee;
            Item.useTime = UseFrames;
            Item.useAnimation = UseFrames;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = BaseKnockback;
            Item.noMelee = true;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item1;
            Item.shoot = ModContent.ProjectileType<DefiledExcaliburSlash>();
            Item.shootSpeed = 1f;
            Item.shootsEveryUse = true;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.sellPrice(gold: SellGold);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
            Projectile.NewProjectile(source, player.MountedCenter, new Vector2(player.direction, 0f), type, damage, knockback, player.whoAmI,
                player.direction * player.gravDir, player.itemAnimationMax, player.GetAdjustedItemScale(Item));
            return false;
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient(ItemID.Excalibur)
                .AddIngredient<DimBearing>(BearingCost)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }

    /// <summary>命中回血的冷却,一刀砍中一群怪也只按冷却回</summary>
    public class DefiledExcaliburPlayer : ModPlayer
    {
        private uint lastHeal;

        public void TryHeal() {
            uint now = Main.GameUpdateCount;
            if (now - lastHeal < DefiledExcalibur.HealCooldown) {
                return;
            }
            lastHeal = now;
            Player.Heal(DefiledExcalibur.HealAmount);
        }
    }

    /// <summary>血红色的断钢剑刀光:暗血阴影、猩红雾层、亮红锋刃,命中闪光同色</summary>
    public class DefiledExcaliburSlash : AftermathVanillaSlash
    {
        protected override int VanillaType => ProjectileID.Excalibur;
        protected override float SizeMult => 1.45f;
        protected override float ScaleGrowth => 0.6f;
        protected override Color BodyColor => new(70, 6, 12);
        protected override Color MistColor => new(210, 24, 36);
        protected override Color EdgeColor => new(255, 120, 110);
        protected override Color ShineColor => new(255, 214, 214, 0);
        protected override Color SparkleTint => new(255, 60, 60);
        protected override Color SparkColor => new(255, 170, 160);
        protected override int DustType => DustID.RedTorch;

        /// <summary>幻影出生在目标周围 14 到 20 格,冲穿目标后再飞这么远才散</summary>
        private const float PhantomDistMin = 14f * 16f;
        private const float PhantomDistMax = 20f * 16f;
        private const float PhantomOvershoot = 200f;

        protected override void OnSlashHit(NPC target) {
            Player owner = Main.player[Projectile.owner];
            owner.GetModPlayer<DefiledExcaliburPlayer>().TryHeal();
            Vector2 dir = Main.rand.NextVector2Unit();
            float dist = Main.rand.NextFloat(PhantomDistMin, PhantomDistMax);
            Projectile.NewProjectile(owner.GetSource_FromThis(), target.Center + dir * dist, -dir * DefiledExcaliburPhantom.Speed, ModContent.ProjectileType<DefiledExcaliburPhantom>(),
                (int)(Projectile.damage * DefiledExcalibur.PhantomMult), Projectile.knockBack * 0.4f, Projectile.owner, 0f, dist + PhantomOvershoot);
        }
    }

    /// <summary>
    /// 虚空邪教徒的黑色幻影:纯黑半透明剪影,暗紫描边与血红眼芒,身后拖黑烟;直线冲穿目标,飞满 ai[1] 的路程后化作一缕黑烟散去
    /// 无限穿透,每个敌人吃一次;localAI[0] 已飞路程
    /// </summary>
    public class DefiledExcaliburPhantom : ModProjectile
    {
        public override string Texture => "CalamityEntropy/Content/NPCs/VoidInvasion/VoidCultistAssassin";

        public const float Speed = 26f;
        private const int FadeInFrames = 6;
        private const float FadeOutDistance = 120f;
        private const float DrawScale = 0.9f;
        private const int TrailLength = 6;
        private static readonly Color Rim = new(70, 14, 60);
        private static readonly Color Eye = new(255, 40, 60);
        private static readonly Color Smoke = new(14, 8, 16);
        /// <summary>眼睛在贴图里相对中心的位置</summary>
        private static readonly Vector2 EyeOffset = new(4f, -20f);

        private float Traveled => Projectile.localAI[0];

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetDefaults() {
            Projectile.width = 50;
            Projectile.height = 50;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = 90;
        }

        public override void AI() {
            Projectile.localAI[0] += Projectile.velocity.Length();
            Projectile.localAI[1]++;
            Projectile.spriteDirection = Projectile.velocity.X >= 0f ? 1 : -1;
            float fadeIn = MathHelper.Clamp(Projectile.localAI[1] / FadeInFrames, 0f, 1f);
            float fadeOut = MathHelper.Clamp((Projectile.ai[1] - Traveled) / FadeOutDistance, 0f, 1f);
            Projectile.Opacity = fadeIn * fadeOut;
            if (Traveled >= Projectile.ai[1] && Projectile.owner == Main.myPlayer) {
                Projectile.Kill();
                return;
            }
            if (!Main.dedServ && Main.rand.NextBool(2)) {
                PRTLoader.NewParticle<PRT_HeavySmokeCal>(Projectile.Center + Main.rand.NextVector2Circular(16f, 24f), -Projectile.velocity * 0.12f, Smoke, Main.rand.NextFloat(0.5f, 0.8f))
                    .Configure(0.7f * Projectile.Opacity, Main.rand.Next(26, 40), Main.rand.NextFloat(-0.04f, 0.04f));
            }
        }

        public override void OnKill(int timeLeft) {
            if (Main.dedServ) {
                return;
            }
            for (int i = 0; i < 6; i++) {
                PRTLoader.NewParticle<PRT_HeavySmokeCal>(Projectile.Center + Main.rand.NextVector2Circular(20f, 30f), Main.rand.NextVector2Circular(1.5f, 1.5f) + Vector2.UnitY * -0.6f,
                    Smoke, Main.rand.NextFloat(0.7f, 1.1f)).Configure(0.8f, Main.rand.Next(36, 52), Main.rand.NextFloat(-0.05f, 0.05f));
            }
            for (int i = 0; i < 8; i++) {
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.Shadowflame, Main.rand.NextVector2Circular(3f, 3f), 0, default, 1.2f);
                d.noGravity = true;
            }
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Vector2 origin = tex.Size() / 2f;
            Vector2 half = Projectile.Size / 2f;
            float a = Projectile.Opacity;
            SpriteEffects fx = Projectile.spriteDirection > 0 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
            for (int i = Projectile.oldPos.Length - 1; i >= 1; i--) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    continue;
                }
                float t = 1f - i / (float)Projectile.oldPos.Length;
                Main.spriteBatch.Draw(tex, Projectile.oldPos[i] + half - Main.screenPosition, null, Color.Black * (0.3f * t * a), 0f, origin, DrawScale, fx, 0f);
            }
            Vector2 pos = Projectile.Center - Main.screenPosition;
            for (int k = 0; k < 4; k++) {
                Vector2 offset = (MathHelper.PiOver2 * k + MathHelper.PiOver4).ToRotationVector2() * 2f;
                Main.spriteBatch.Draw(tex, pos + offset, null, Rim * (0.55f * a), 0f, origin, DrawScale, fx, 0f);
            }
            Main.spriteBatch.Draw(tex, pos, null, Color.Black * (0.8f * a), 0f, origin, DrawScale, fx, 0f);
            Vector2 eye = Projectile.Center + new Vector2(EyeOffset.X * Projectile.spriteDirection, EyeOffset.Y) * DrawScale;
            GodDraw.BeginAdditive();
            GodDraw.Centered(GodDraw.Glow, eye, GodDraw.Add(Eye, 0.8f * a), 0f, 0.08f);
            GodDraw.Centered(GodDraw.ThinStar, eye, GodDraw.Add(Eye, a), 0f, 0.18f);
            GodDraw.End();
            return false;
        }
    }
}
