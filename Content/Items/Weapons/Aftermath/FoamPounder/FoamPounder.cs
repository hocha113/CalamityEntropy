using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.Aftermath.FoamPounder
{
    /// <summary>热射线重机枪(类名沿用泡沫重机枪):按住朝光标连射细锐的橙色热射线,每 10 帧耗 9 点魔力</summary>
    public class FoamPounder : ModItem
    {
        public const int BaseDamage = 200;
        /// <summary>每 5 帧一发,两发收一次 9 点魔力</summary>
        public const int UseFrames = 5;
        public const int ManaCost = 9;
        public const float ShootSpeed = 14f;
        public const float Knockback = 1.5f;
        /// <summary>0 到 1° 的随机散布</summary>
        public const float SpreadDegrees = 1f;
        public const float MuzzleLength = 48f;
        public static readonly Vector2 Holdout = new(-26f, -2f);
        public const int LunarBarCost = 5;
        public const int SunlightCost = 10;
        public const int BearingCost = 8;
        public const int SellGold = 25;

        /// <summary>这一发不收魔力;每件物品自己记,两发轮换</summary>
        private bool freeShot;

        public override void SetDefaults() {
            Item.width = 70;
            Item.height = 38;
            Item.damage = BaseDamage;
            Item.DamageType = DamageClass.Magic;
            Item.mana = ManaCost;
            Item.useTime = UseFrames;
            Item.useAnimation = UseFrames;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.noMelee = true;
            Item.autoReuse = true;
            Item.knockBack = Knockback;
            Item.UseSound = SoundID.Item12 with { Volume = 0.45f, PitchVariance = 0.15f, MaxInstances = 4 };
            Item.shoot = ModContent.ProjectileType<FoamPounderRay>();
            Item.shootSpeed = ShootSpeed;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.sellPrice(gold: SellGold);
        }

        public override Vector2? HoldoutOffset() => Holdout;

        public override void ModifyManaCost(Player player, ref float reduce, ref float mult) {
            if (freeShot) {
                mult = 0f;
            }
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
            freeShot = !freeShot;
            Vector2 muzzle = position + velocity.SafeNormalize(Vector2.UnitX) * MuzzleLength;
            if (!Collision.CanHit(position, 0, 0, muzzle, 0, 0)) {
                muzzle = position;
            }
            Vector2 v = velocity.RotatedBy(MathHelper.ToRadians(Main.rand.NextFloat(-SpreadDegrees, SpreadDegrees)));
            Projectile.NewProjectile(source, muzzle, v, type, damage, knockback, player.whoAmI);
            return false;
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient(ItemID.LunarBar, LunarBarCost)
                .AddIngredient<BlazingSunlight>(SunlightCost)
                .AddIngredient<DimBearing>(BearingCost)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }

    /// <summary>
    /// 热射线:每帧走 8 步、一步 14 像素的细锐光束,物块上最多反弹 2 次,最多穿透 2 个敌人,每个敌人 10 帧局部无敌
    /// 每次命中与最后消失都炸一团紧凑的橙金火花;拖尾记最近 48 步的位置,反弹时折成折线
    /// </summary>
    public class FoamPounderRay : ModProjectile
    {
        public override string Texture => "CalamityEntropy/Assets/Extra/Glow";

        public const int Updates = 8;
        public const int Bounces = 2;
        public const int Pierce = 2;
        public const int HitCooldown = 10;
        public const int LifeFrames = 45;
        private const int TrailPoints = 48;
        private static readonly Color Orange = new(255, 120, 30);
        private static readonly Color Gold = new(255, 210, 110);
        private static readonly Color Core = new(255, 250, 235);

        private readonly Vector2[] trail = new Vector2[TrailPoints];
        private int trailCount;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = TrailPoints * 16;
        }

        public override void SetDefaults() {
            Projectile.width = 6;
            Projectile.height = 6;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = Pierce;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = HitCooldown * Updates;
            Projectile.extraUpdates = Updates - 1;
            Projectile.timeLeft = LifeFrames * Updates;
            Projectile.ignoreWater = true;
        }

        public override void AI() {
            if (Projectile.localAI[0] == 0f) {
                Projectile.localAI[0] = 1f;
                Projectile.ai[0] = Bounces;
            }
            Projectile.rotation = Projectile.velocity.ToRotation();
            Push(Projectile.Center);
            Lighting.AddLight(Projectile.Center, 0.6f, 0.3f, 0.08f);
        }

        private void Push(Vector2 point) {
            if (trailCount < TrailPoints) {
                trail[trailCount++] = point;
                return;
            }
            Array.Copy(trail, 1, trail, 0, TrailPoints - 1);
            trail[TrailPoints - 1] = point;
        }

        public override bool OnTileCollide(Vector2 oldVelocity) {
            if (Projectile.ai[0] <= 0f) {
                return true;
            }
            Projectile.ai[0]--;
            if (Projectile.velocity.X != oldVelocity.X) {
                Projectile.velocity.X = -oldVelocity.X;
            }
            if (Projectile.velocity.Y != oldVelocity.Y) {
                Projectile.velocity.Y = -oldVelocity.Y;
            }
            Sparks(Projectile.Center, 0.6f);
            return false;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            Sparks(Projectile.Center, 1f);
        }

        public override void OnKill(int timeLeft) {
            Sparks(Projectile.Center, 0.8f);
        }

        /// <summary>紧凑的橙金火花小爆炸,纯本地</summary>
        private static void Sparks(Vector2 pos, float size) {
            if (Main.dedServ) {
                return;
            }
            SoundEngine.PlaySound(SoundID.Item10 with { Volume = 0.3f * size, Pitch = 0.4f, MaxInstances = 6 }, pos);
            PRTLoader.NewParticle<PRT_SparkleCal>(pos, Vector2.Zero, Core, 0.9f * size).Configure(Orange, 10, 0f, 1.6f);
            int count = (int)(9 * size);
            for (int i = 0; i < count; i++) {
                Vector2 v = Main.rand.NextVector2Circular(6f, 6f) * size;
                PRTLoader.NewParticle<PRT_SparkCal>(pos, v, Color.Lerp(Orange, Gold, Main.rand.NextFloat()), Main.rand.NextFloat(0.5f, 0.9f)).Configure(true, 18);
            }
        }

        /// <summary>折线光束:加法橙色宽晕、金色中带、白热细芯,同一个弹幕只切一次批次</summary>
        public override bool PreDraw(ref Color lightColor) {
            if (trailCount < 2) {
                return false;
            }
            ArraySegment<Vector2> points = new(trail, 0, trailCount);
            GodDraw.BeginAdditive();
            GodDraw.Strip(GodDraw.SoftLine, points, t => 5f, t => GodDraw.Add(Orange, 0.55f * t));
            GodDraw.Strip(GodDraw.SoftLine, points, t => 2.4f, t => GodDraw.Add(Gold, 0.8f * t));
            GodDraw.Strip(GodDraw.SoftLine, points, t => 1f, t => GodDraw.Add(Core, t));
            GodDraw.Centered(GodDraw.Glow, Projectile.Center, GodDraw.Add(Gold, 0.6f), 0f, 0.12f);
            GodDraw.End();
            return false;
        }
    }
}
