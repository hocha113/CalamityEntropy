using CalamityEntropy.Content.NPCs.SunMoonGods.Sage;
using CalamityEntropy.Content.Particles;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.BossLoot.StarryNight
{
    /// <summary>暗夜繁星,每次从头顶水平线斜落4颗彗星(2大2小),见<see cref="StarryNightComet"/></summary>
    public class StarryNight : ModItem
    {
        #region 调参旋钮
        public const int BaseDamage = 185;
        public const int UseTime = 20;                      //帧
        public const int ManaCost = 16;
        public const float Knockback = 3f;
        public const int SellGold = 30;
        public const int SpriteSize = 32;                   //px
        public const int CometCount = 4;
        public const int LargeCount = 2;
        public const float SpawnHeight = 640f;              //头顶高度(px,40格)
        public const float SpawnHalfWidth = 560f;           //生成线半宽(px,35格)
        public const float TiltAngle = MathHelper.Pi / 12f; //半屏倾角(rad)
        public const float AngleJitter = MathHelper.Pi / 60f; //随机偏角(rad)
        //施法音效与粒子
        public const float CastPitch = 1.15f;
        public const float CastPitchVariance = 0.3f;
        public const float CastVolume = 0.55f;
        public const int CastMaxInstances = 3;
        public const float CastSparkReach = 18f;            //px
        public const float CastSparkScale = 0.5f;
        public const int CastSparkLife = 14;                //帧
        public const float CastSparkSpin = 0.1f;            //rad/帧
        public const float CastSparkBloom = 1.4f;
        public const int CastMoteCount = 3;
        public const float CastMoteRadius = 6f;             //px
        public const float CastMoteMinRise = 0.6f;          //px/帧
        public const float CastMoteMaxRise = 1.6f;          //px/帧
        public const float CastMoteJitter = 0.5f;           //px/帧
        public const float CastMoteMinScale = 0.18f;
        public const float CastMoteMaxScale = 0.3f;
        public const int CastMoteLife = 18;                 //帧
        #endregion

        public override void SetDefaults() {
            Item.width = Item.height = SpriteSize;
            Item.damage = BaseDamage;
            Item.DamageType = DamageClass.Magic;
            Item.mana = ManaCost;
            Item.useTime = Item.useAnimation = UseTime;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.noMelee = true;
            Item.autoReuse = true;
            Item.knockBack = Knockback;
            Item.UseSound = CEUtils.GetSound("LunarStar", CastPitch, CastMaxInstances, CastVolume) with { PitchVariance = CastPitchVariance };
            Item.rare = ItemRarityID.Red;
            Item.value = Item.sellPrice(gold: SellGold);
            Item.shoot = ModContent.ProjectileType<StarryNightCometSmall>();
            Item.shootSpeed = StarryNightCometSmall.FlightSpeed;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
            //仅主人端执行,落点与初始目标随生成包同步
            float fall = MathHelper.PiOver2 + (Main.MouseScreen.X < Main.screenWidth / 2f ? TiltAngle : -TiltAngle);
            //等分生成线,随机分配大小彗星
            bool[] large = new bool[CometCount];
            for (int i = 0; i < LargeCount; i++) {
                large[i] = true;
            }
            for (int i = CometCount - 1; i > 0; i--) {
                int j = Main.rand.Next(i + 1);
                (large[i], large[j]) = (large[j], large[i]);
            }
            float segment = SpawnHalfWidth * 2f / CometCount;
            float top = player.Top.Y - SpawnHeight;
            for (int i = 0; i < CometCount; i++) {
                Vector2 spawn = new(player.Center.X - SpawnHalfWidth + segment * (i + Main.rand.NextFloat()), top);
                int kind = large[i] ? ModContent.ProjectileType<StarryNightCometLarge>() : ModContent.ProjectileType<StarryNightCometSmall>();
                float speed = large[i] ? StarryNightCometLarge.FlightSpeed : StarryNightCometSmall.FlightSpeed;
                int dmg = large[i] ? (int)(damage * StarryNightCometLarge.DamageMult) : damage;
                Vector2 vel = (fall + Main.rand.NextFloat(-AngleJitter, AngleJitter)).ToRotationVector2() * speed;
                NPC target = CEUtils.FindTarget_HomingProj(player, spawn, StarryNightComet.HomingRange);
                Projectile.NewProjectile(source, spawn, vel, kind, dmg, knockback, player.whoAmI, target?.whoAmI ?? -1, player.Center.Y);
            }
            return false;
        }

        public override void UseStyle(Player player, Rectangle heldItemFrame) {
            //首帧itemRotation未指向鼠标,第2帧放星芒(全端可见)
            if (Main.dedServ || player.itemAnimation != player.itemAnimationMax - 1) {
                return;
            }
            Vector2 tip = player.RotatedRelativePoint(player.MountedCenter) + player.itemRotation.ToRotationVector2() * player.direction * CastSparkReach;
            PRTLoader.NewParticle<PRT_SparkleCal>(tip, Vector2.Zero, SageVfx.StarWhite, CastSparkScale).Configure(SageVfx.StarBlue, CastSparkLife, CastSparkSpin, CastSparkBloom);
            for (int i = 0; i < CastMoteCount; i++) {
                Vector2 vel = new Vector2(0f, -Main.rand.NextFloat(CastMoteMinRise, CastMoteMaxRise)) + CEUtils.randomPointInCircle(CastMoteJitter);
                Color tint = i % 2 == 0 ? StarryNightCometLarge.GlowColor : StarryNightCometSmall.GlowColor;
                PRTLoader.NewParticle<PRT_Light>(tip + CEUtils.randomPointInCircle(CastMoteRadius), vel, tint,
                    Main.rand.NextFloat(CastMoteMinScale, CastMoteMaxScale)).Configure(1f, lifetime: CastMoteLife);
            }
        }
    }
}
