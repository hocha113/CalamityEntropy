using CalamityEntropy.Content.Buffs;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Ammo
{
    public class SunflareBullet : ModItem
    {
        public override void SetStaticDefaults() {
            Item.ResearchUnlockCount = 99;
        }

        public override void SetDefaults() {
            Item.damage = 18;
            Item.DamageType = DamageClass.Ranged;
            Item.width = 10;
            Item.height = 30;
            Item.maxStack = Item.CommonMaxStack;
            Item.consumable = true;
            Item.knockBack = 3f;
            Item.value = Item.sellPrice(silver: 1);
            Item.rare = ItemRarityID.Cyan;
            Item.shoot = ModContent.ProjectileType<SunflareBulletProj>();
            Item.shootSpeed = 2f;
            Item.ammo = AmmoID.Bullet;
        }

        public override void AddRecipes() {
            CreateRecipe(200)
                .AddIngredient(ItemID.EmptyBullet, 200)
                .AddIngredient<BlazingSunlight>()
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }

    public class SunflareBulletProj : TracerAmmoProj
    {
        #region 调参旋钮
        public const int FlareBurnTime = 480;           //帧
        public const int TracerPoints = 7;
        public const float TracerWidth = 9f;            //像素
        public const float HeadLength = 20f;
        public const float HeadWidth = 6f;
        public const int EmberInterval = 3;             //按更新计
        public const int SparkCount = 7;
        public const float SparkSpread = 1.3f;          //弧度,以来向为中心
        public static readonly Color Outer = new(255, 128, 34);
        public static readonly Color Hot = new(255, 236, 170);
        public static readonly Color HeadColor = new(255, 196, 90);
        private static readonly SoundStyle HitSound = SoundID.Item74 with { Volume = 0.22f, Pitch = 0.45f, PitchVariance = 0.2f, MaxInstances = 2, SoundLimitBehavior = SoundLimitBehavior.IgnoreNew };
        private static readonly SoundStyle TileSound = SoundID.Item10 with { Volume = 0.7f, PitchVariance = 0.15f, MaxInstances = 2 };
        #endregion

        private int emberTick;

        protected override int Updates => 4;

        protected override AmmoTracer CreateTracer() => new(TracerPoints, TracerWidth, Outer) { CoreColor = Hot };

        protected override void FlightAI() {
            Projectile.rotation = Projectile.velocity.ToRotation();
            Lighting.AddLight(Projectile.Center, Outer.ToVector3() * 0.45f);
            if (Main.dedServ || ++emberTick % EmberInterval != 0) {
                return;
            }
            Vector2 vel = -Forward * Main.rand.NextFloat(0.4f, 1.2f) + Main.rand.NextVector2Circular(0.6f, 0.6f) - Vector2.UnitY * 0.3f;
            PRTLoader.NewParticle<PRT_PointCal>(Projectile.Center + Main.rand.NextVector2Circular(2f, 2f), vel, Main.rand.NextBool(3) ? Hot : Outer, Main.rand.NextFloat(0.22f, 0.34f))
                .Configure(false, Main.rand.Next(12, 20));
        }

        protected override void OnHitTarget(NPC target, NPC.HitInfo hit) {
            target.AddBuff(ModContent.BuffType<FlareBurn>(), FlareBurnTime);
        }

        protected override void ImpactFX(Vector2 at, Vector2 forward, bool onTile) {
            SoundEngine.PlaySound(onTile ? TileSound : HitSound, at);
            PRTLoader.NewParticle<PRT_SparkleCal>(at, Vector2.Zero, Color.White, 0.7f).Configure(Outer, 10, 0f, 2f);
            PRTLoader.NewParticle<PRT_DirectionalPulseRing>(at, Vector2.Zero, Outer, 0.05f).Configure(new Vector2(0.45f, 1f), forward.ToRotation(), 0.32f, 10);
            for (int i = 0; i < SparkCount; i++) {
                Vector2 dir = (-forward).RotatedBy(Main.rand.NextFloat(-SparkSpread, SparkSpread));
                Color c = i % 3 == 0 ? Color.White : Color.Lerp(Outer, Hot, Main.rand.NextFloat());
                PRTLoader.NewParticle<PRT_GlowSparkCal>(at, dir * Main.rand.NextFloat(3f, 8f), c, Main.rand.NextFloat(0.012f, 0.018f))
                    .Configure(false, Main.rand.Next(8, 13), new Vector2(0.35f, 1.4f));
            }
        }

        protected override void DrawBody(Color lightColor, float opacity) {
            AmmoTracer.DrawHead(Projectile.Center, Projectile.rotation, HeadColor, HeadLength, HeadWidth, opacity);
        }
    }
}
