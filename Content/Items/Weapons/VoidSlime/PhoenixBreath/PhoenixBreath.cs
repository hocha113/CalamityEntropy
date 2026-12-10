using CalamityEntropy.Content.Items.VoidSlime;
using CalamityEntropy.Content.Tiles;
using CalamityEntropy.Core.Cooldowns;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.PhoenixBreath
{
    /// <summary>凤凰之息,蓄力喷射热射线并在结束时散出金乌,手持致死触发凤凰涅槃</summary>
    public class PhoenixBreath : ModItem
    {
        public const int BaseDamage = 365;
        public const int UseFrames = 20;            //帧
        public const int ChargeFrames = 90;         //蓄力(帧)
        public const int BeamFrames = 300;          //射线持续(帧,5秒)
        public const int CooldownFrames = 1200;     //共享冷却(帧,20秒)
        public const float BeamDamageMult = 5f;
        public const int BeamHitCooldown = 6;       //局部无敌帧
        public const int BeamBurnFrames = 900;      //烈日灼烧(帧,15秒)
        public const int CrowCount = 8;
        public const int CrowBurnFrames = 180;      //帧(3秒)
        public const int ReviveLife = 100;
        public const int ReviveImmuneFrames = 90;   //帧
        public const int NirvanaFrames = 36000;     //涅槃冷却(帧,10分钟)
        private const int SpriteWidth = 96;         //px
        private const int SpriteHeight = 48;        //px
        private const float BaseKnockback = 2f;
        private const int SellGold = 32;
        private const int SupernovaGelCount = 8;
        private const int SunlightCount = 10;
        private const int BarHeight = 4;            //图标冷却条高(px)
        private const float ShadeAlpha = 0.55f;
        private static readonly Color BarStart = new(150, 40, 10);
        private static readonly Color BarEnd = new(255, 210, 90);

        public override void SetDefaults() {
            Item.width = SpriteWidth;
            Item.height = SpriteHeight;
            Item.damage = BaseDamage;
            Item.DamageType = DamageClass.Ranged;
            Item.knockBack = BaseKnockback;
            Item.useTime = UseFrames;
            Item.useAnimation = UseFrames;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.shoot = ModContent.ProjectileType<PhoenixBreathHeld>();
            Item.shootSpeed = 1f;
            Item.useAmmo = AmmoID.None;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.sellPrice(gold: SellGold);
        }

        public override bool CanUseItem(Player player)
            => !player.GetModPlayer<PhoenixBreathPlayer>().OnCooldown && player.ownedProjectileCounts[Item.shoot] < 1;

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
            //朋友盒不复制第二道射线
            if (player.Entropy().twinSpawnIndex != -1) {
                return false;
            }
            Projectile.NewProjectile(source, player.Center, velocity.SafeNormalize(Vector2.UnitX * player.direction), type, damage, knockback, player.whoAmI);
            return false;
        }

        /// <summary>冷却中在图标上绘暗幕与底边冷却条</summary>
        public override void PostDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale) {
            PhoenixBreathPlayer mp = Main.LocalPlayer.GetModPlayer<PhoenixBreathPlayer>();
            if (!mp.OnCooldown) {
                return;
            }
            float left = mp.Cooldown / (float)CooldownFrames;
            Texture2D px = TextureAssets.MagicPixel.Value;
            int w = (int)(frame.Width * scale);
            int h = (int)(frame.Height * scale);
            Rectangle icon = new Rectangle((int)(position.X - w / 2f), (int)(position.Y - h / 2f), w, h);
            int shade = (int)(icon.Height * left);
            spriteBatch.Draw(px, new Rectangle(icon.X, icon.Bottom - shade, icon.Width, shade), Color.Black * ShadeAlpha);
            Rectangle bar = new Rectangle(icon.X, icon.Bottom - BarHeight, icon.Width, BarHeight);
            spriteBatch.Draw(px, bar, Color.Black * 0.8f);
            spriteBatch.Draw(px, new Rectangle(bar.X, bar.Y, (int)(bar.Width * (1f - left)), bar.Height), Color.Lerp(BarStart, BarEnd, 1f - left));
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient(ItemID.Flamethrower)
                .AddIngredient<SupernovaGel>(SupernovaGelCount)
                .AddIngredient<BlazingSunlight>(SunlightCount)
                .AddTile(ModContent.TileType<GalaxySolidifierTile>())
                .Register();
        }
    }

    /// <summary>凤凰之息共享冷却与涅槃复活状态</summary>
    public class PhoenixBreathPlayer : ModPlayer
    {
        public int Cooldown;
        public bool OnCooldown => Cooldown > 0;

        /// <summary>仅主人端调用,同步挂入CECooldown冷却栏</summary>
        public void StartCooldown() {
            Cooldown = PhoenixBreath.CooldownFrames;
            Player.AddCooldown(PhoenixBreathCooldown.ID, PhoenixBreath.CooldownFrames);
        }

        public override void PostUpdate() {
            if (Cooldown > 0) {
                Cooldown--;
            }
        }

        /// <summary>手持且无涅槃减益时免死回血并触发同步特效弹幕</summary>
        public override bool PreKill(double damage, int hitDirection, bool pvp, ref bool playSound, ref bool genDust, ref PlayerDeathReason damageSource) {
            int nirvana = ModContent.BuffType<PhoenixNirvana>();
            if (Player.HeldItem.type != ModContent.ItemType<PhoenixBreath>() || Player.HasBuff(nirvana)) {
                return true;
            }
            int life = Math.Min(Player.statLifeMax2, PhoenixBreath.ReviveLife);
            Player.statLife = Math.Max(Player.statLife, life);
            Player.HealEffect(life, true);
            Player.immune = true;
            Player.immuneTime = Math.Max(Player.immuneTime, PhoenixBreath.ReviveImmuneFrames);
            Player.AddBuff(nirvana, PhoenixBreath.NirvanaFrames);
            if (Main.netMode == NetmodeID.MultiplayerClient) {
                NetMessage.SendData(MessageID.PlayerLifeMana, -1, -1, null, Player.whoAmI);
            }
            if (Player.whoAmI == Main.myPlayer) {
                Projectile.NewProjectile(Player.GetSource_Misc("PhoenixRebirth"), Player.Center, Vector2.Zero, ModContent.ProjectileType<PhoenixBreathRebirth>(), 0, 0f, Player.whoAmI);
            }
            return false;
        }
    }

    public class PhoenixBreathCooldown : CECooldownHandler
    {
        public static new string ID => "PhoenixBreathCooldown";
        public override bool ShouldDisplay => true;
        public override bool PersistsThroughDeath => true;
        public override LocalizedText DisplayName => Language.GetOrRegister("Mods.CalamityEntropy.PhoenixBreathCooldown");
        public override string Texture => "CalamityEntropy/Content/Items/Weapons/VoidSlime/PhoenixBreath/PhoenixBreathCooldown";
        public override Color OutlineColor => new(255, 190, 80);
        public override Color CooldownStartColor => new(150, 40, 10);
        public override Color CooldownEndColor => new(255, 210, 90);
        public override SoundStyle? EndSound => SoundID.MaxMana;
    }

    /// <summary>凤凰涅槃冷却减益(10分钟,死亡不清除,护士不可治)</summary>
    public class PhoenixNirvana : ModBuff
    {
        public override void SetStaticDefaults() {
            Main.debuff[Type] = true;
            Main.persistentBuff[Type] = true;
            BuffID.Sets.NurseCannotRemoveDebuff[Type] = true;
        }
    }
}
