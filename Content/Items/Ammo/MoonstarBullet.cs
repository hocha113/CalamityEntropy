using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Ammo
{
    public class MoonstarBullet : ModItem
    {
        public override void SetStaticDefaults() {
            Item.ResearchUnlockCount = 99;
        }

        public override void SetDefaults() {
            Item.damage = 30;
            Item.DamageType = DamageClass.Ranged;
            Item.width = 10;
            Item.height = 28;
            Item.maxStack = Item.CommonMaxStack;
            Item.consumable = true;
            Item.knockBack = 3f;
            Item.value = Item.sellPrice(silver: 1);
            Item.rare = ItemRarityID.Cyan;
            Item.shoot = ModContent.ProjectileType<MoonstarBulletProj>();
            Item.shootSpeed = 2f;
            Item.ammo = AmmoID.Bullet;
        }

        public override void AddRecipes() {
            CreateRecipe(200)
                .AddIngredient(ItemID.EmptyBullet, 200)
                .AddIngredient<WraithSoulEssence>()
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }

    /// <summary>
    /// 穿墙并无视60点防御力
    /// </summary>
    public class MoonstarBulletProj : TracerAmmoProj
    {
        #region 调参旋钮
        public const int ArmorPen = 60;
        public const int TracerPoints = 8;
        public const float TracerWidth = 8f;
        public const float HeadLength = 18f;
        public const float HeadWidth = 6f;
        public const int GlitterInterval = 3; //按更新计
        public static readonly Color Body = new(110, 222, 240);
        public static readonly Color Core = new(230, 252, 255);
        public static readonly Color Head = new(150, 235, 255);
        private static readonly SoundStyle HitSound = new SoundStyle("CalamityEntropy/Assets/Sounds/crystalsound", 1, 3) with { Volume = 0.22f, Pitch = 0.55f, PitchVariance = 0.3f, MaxInstances = 2, SoundLimitBehavior = SoundLimitBehavior.IgnoreNew };
        #endregion

        private int glitterTick;

        protected override int Updates => 6;

        protected override void SetAmmoDefaults() {
            Projectile.tileCollide = false;
            Projectile.ArmorPenetration = ArmorPen;
        }

        protected override AmmoTracer CreateTracer() => new(TracerPoints, TracerWidth, Body) { CoreColor = Core };

        protected override void FlightAI() {
            Projectile.rotation = Projectile.velocity.ToRotation();
            Lighting.AddLight(Projectile.Center, Body.ToVector3() * 0.4f);
            if (!Main.dedServ && ++glitterTick % GlitterInterval == 0) {
                Vector2 vel = -Forward * 0.3f + Main.rand.NextVector2Circular(0.4f, 0.4f);
                PRTLoader.NewParticle<PRT_SparkleCal>(Projectile.Center + Main.rand.NextVector2Circular(3f, 3f), vel, Color.White, Main.rand.NextFloat(0.18f, 0.26f))
                    .Configure(Body, Main.rand.Next(14, 19), 0.05f, 1.6f);
            }
        }

        protected override void ImpactFX(Vector2 at, Vector2 forward, bool onTile) {
            SoundEngine.PlaySound(HitSound, at);
            PRTLoader.NewParticle<PRT_SparkleCal>(at, Vector2.Zero, Color.White, 0.6f).Configure(Body, 10, 0f, 2f);
            for (int i = 0; i < 5; i++) {
                Vector2 dir = (-forward).RotatedBy(Main.rand.NextFloat(-1.3f, 1.3f));
                PRTLoader.NewParticle<PRT_GlowSparkCal>(at, dir * Main.rand.NextFloat(3f, 7f), i % 2 == 0 ? Color.White : Body, Main.rand.NextFloat(0.010f, 0.015f))
                    .Configure(false, Main.rand.Next(8, 12), new Vector2(0.3f, 1.4f));
            }
        }

        protected override void DrawBody(Color lightColor, float opacity) {
            AmmoTracer.DrawHead(Projectile.Center, Projectile.rotation, Head, HeadLength, HeadWidth, opacity);
        }
    }
}
