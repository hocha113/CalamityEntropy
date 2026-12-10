using CalamityEntropy.Content.Items.Weapons.VoidDestroyer;
using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.Aftermath.PrayerlightLance
{
    public class PrayerlightLance : ModItem
    {
        public const int BaseDamage = 195;
        public const int UseTime = 16;                  //帧
        public const float Knockback = 5f;
        public const int StabHitCooldown = 8;           //本体局部无敌帧

        //光枪(75%伤,穿7次,前3次命中降激光)
        public const float SpearDamageMult = 0.75f;
        public const float SpearKnockbackMult = 0.5f;
        public const int SpearPenetrate = 8;
        public const int SpearLaserHits = 3;
        public const float SpearSpeed = 26f;            //px/帧

        public const float LaserDamageMult = 0.5f;
        public const int EnergyMax = 720;               //光之能量上限(帧,12秒)

        //圣光洗礼(3秒,每6帧锁鼠标12格内降双倍伤激光)
        public const int BaptismFrames = 180;           //帧
        public const int BaptismInterval = 6;           //帧
        public const float BaptismRadius = 12 * 16f;    //px
        public const float BaptismDamageMult = 2f;

        public const int SunlightCost = 12;
        public const int SellGold = 25;

        public override void SetDefaults() {
            Item.width = 64;
            Item.height = 64;
            Item.damage = BaseDamage;
            Item.DamageType = DamageClass.Melee;
            Item.useTime = UseTime;
            Item.useAnimation = UseTime;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.knockBack = Knockback;
            Item.UseSound = null;
            Item.autoReuse = true;
            Item.value = Item.sellPrice(gold: SellGold);
            Item.rare = ItemRarityID.Cyan;
            Item.shoot = ModContent.ProjectileType<PrayerlightLanceHeld>();
            Item.shootSpeed = 1f;
        }

        public override bool AltFunctionUse(Player player) => true;

        //刺击期间每帧充能,洗礼(altFunctionUse=2)不计
        public override void HoldItem(Player player) {
            if (player.whoAmI != Main.myPlayer || player.itemAnimation <= 0 || player.altFunctionUse == 2) {
                return;
            }
            if (player.GetModPlayer<PrayerlightLancePlayer>().Charge()) {
                Projectile.NewProjectile(player.GetSource_ItemUse(Item), player.MountedCenter, Vector2.Zero, ModContent.ProjectileType<PrayerlightLanceReady>(), 0, 0f, player.whoAmI);
            }
        }

        public override bool MeleePrefix() => true;

        public override bool CanUseItem(Player player) {
            if (player.ownedProjectileCounts[ModContent.ProjectileType<PrayerlightLanceHeld>()] > 0) {
                return false;
            }
            if (player.altFunctionUse == 2) {
                //能量仅主人端累计,远端不模拟右键
                return player.whoAmI == Main.myPlayer && player.GetModPlayer<PrayerlightLancePlayer>().Ready;
            }
            return true;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
            Vector2 dir = velocity.SafeNormalize(Vector2.UnitX * player.direction);
            PrayerlightLancePlayer energy = player.GetModPlayer<PrayerlightLancePlayer>();
            if (player.altFunctionUse == 2) {
                energy.Energy = 0;
                Projectile.NewProjectile(source, player.MountedCenter, dir, type, damage, knockback, player.whoAmI, PrayerlightLanceHeld.ModeBaptism, 1f);
                return false;
            }
            Projectile.NewProjectile(source, player.MountedCenter, dir, type, damage, knockback, player.whoAmI, PrayerlightLanceHeld.ModeStab, energy.Progress);
            return false;
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient<BlazingSunlight>(SunlightCost)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }

    /// <summary>光之能量仅主人端累计,洗礼清零,远端读ai[1]</summary>
    public class PrayerlightLancePlayer : ModPlayer
    {
        public int Energy; //帧

        public bool Ready => Energy >= PrayerlightLance.EnergyMax;

        public float Progress => MathHelper.Clamp(Energy / (float)PrayerlightLance.EnergyMax, 0f, 1f);

        /// <summary>充能1帧,积满瞬间返回true</summary>
        public bool Charge() {
            if (Ready) {
                return false;
            }
            Energy++;
            return Ready;
        }
    }

    /// <summary>贴图几何(104x104,矛尖右上,取2x2块中心)</summary>
    public static class PrayerlightLanceGeometry
    {
        public const string TexturePath = "CalamityEntropy/Content/Items/Weapons/Aftermath/PrayerlightLance/PrayerlightLance";
        public static readonly Vector2 Butt = new Vector2(5f, 99f);
        public static readonly Vector2 Tip = new Vector2(101f, 3f);
        public static readonly Vector2 Pivot = new Vector2(25f, 79f);   //缠布握点
        public static readonly Vector2 Emblem = new Vector2(69f, 35f);  //日徽中心
        public static readonly float AxisAngle = MathF.Atan2(Tip.Y - Butt.Y, Tip.X - Butt.X);
        public static readonly float TipFromPivot = Vector2.Distance(Pivot, Tip);
    }

    /// <summary>光柱与落点爆闪,Beam须在加法批次调用</summary>
    public static class PrayerlightLanceFx
    {
        private static readonly Vector2[] column = new Vector2[3];

        /// <summary>绘制三层光柱(顶端渐入)</summary>
        public static void Beam(Vector2 top, Vector2 bottom, float width, float opacity) {
            if (opacity <= 0.01f) {
                return;
            }
            column[0] = top;
            column[1] = Vector2.Lerp(top, bottom, 0.5f);
            column[2] = bottom;
            VDWeaponFx.Ribbon(column, _ => width * 2.4f, t => SunVfx.Ember * (0.35f * opacity * FadeIn(t)));
            VDWeaponFx.Ribbon(column, _ => width * 1.3f, t => SunVfx.Gold * (0.7f * opacity * FadeIn(t)));
            VDWeaponFx.Ribbon(column, _ => width * 0.45f, t => SunVfx.Core * (opacity * FadeIn(t)));
        }

        //上段25%渐入
        private static float FadeIn(float t) => MathHelper.Clamp(t * 4f, 0f, 1f);

        /// <summary>落点爆闪与溅射火花</summary>
        public static void Strike(Vector2 at, float size) {
            if (Main.dedServ) {
                return;
            }
            Holy(at, size);
            PRTLoader.NewParticle<PRT_SparkleCal>(at, Vector2.Zero, SunVfx.Core, 1.4f * size).Configure(SunVfx.Ember, 14, 0f, 2f);
            int sparks = (int)(8 * size);
            for (int i = 0; i < sparks; i++) {
                Vector2 v = new Vector2(Main.rand.NextFloat(-1f, 1f), Main.rand.NextFloat(-1f, -0.25f)).SafeNormalize(-Vector2.UnitY) * Main.rand.NextFloat(6f, 13f);
                Color c = Color.Lerp(SunVfx.Gold, SunVfx.Core, Main.rand.NextFloat());
                PRTLoader.NewParticle<PRT_GlowSparkCal>(at, v, c, Main.rand.NextFloat(0.035f, 0.055f)).Configure(false, 12, new Vector2(2.4f, 0.8f), true);
            }
        }

        /// <summary>命中圣光特效(刺击/光枪/激光共用)</summary>
        public static void Holy(Vector2 at, float size) {
            if (Main.dedServ) {
                return;
            }
            ExcaliburHitFx.Spawn(at, new Color(1f, 0.86f, 0.45f, 0.5f), new Color(255, 250, 230), DustID.GoldFlame, size);
            PRTLoader.NewParticle<PRT_PulseRing>(at, Vector2.Zero, SunVfx.Core, 0.05f).Configure(0.45f * size, 10);
            PRTLoader.NewParticle<PRT_PulseRing>(at, Vector2.Zero, SunVfx.Gold, 0.1f).Configure(0.8f * size, 18);
            int motes = (int)(6 * size);
            for (int i = 0; i < motes; i++) {
                Dust d = Dust.NewDustPerfect(at + Main.rand.NextVector2Circular(14f, 14f) * size, DustID.GoldFlame,
                    new Vector2(Main.rand.NextFloat(-1f, 1f), -Main.rand.NextFloat(1f, 3f)), 0, default, Main.rand.NextFloat(0.9f, 1.3f));
                d.noGravity = true;
            }
        }
    }
}
