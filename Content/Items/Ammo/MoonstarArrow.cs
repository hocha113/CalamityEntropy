using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Ammo
{
    public class MoonstarArrow : ModItem
    {
        public override void SetStaticDefaults() {
            Item.ResearchUnlockCount = 99;
        }

        public override void SetDefaults() {
            Item.damage = 15;
            Item.DamageType = DamageClass.Ranged;
            Item.width = 18;
            Item.height = 46;
            Item.maxStack = Item.CommonMaxStack;
            Item.consumable = true;
            Item.knockBack = 3.5f;
            Item.value = Item.sellPrice(silver: 1);
            Item.rare = ItemRarityID.Cyan;
            Item.shoot = ModContent.ProjectileType<MoonstarArrowProj>();
            Item.shootSpeed = 3f;
            Item.ammo = AmmoID.Arrow;
        }

        public override void AddRecipes() {
            CreateRecipe(200)
                .AddIngredient(ItemID.WoodenArrow, 200)
                .AddIngredient<WraithSoulEssence>()
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }

    /// <summary>
    /// 飞出一段后由拥有者在原地分出一支复制体(75%伤害、0.85倍速,随生成包同步),本体与复制体都弱追踪
    /// ai[0]复制体,ai[2]收束;localAI[0]飞行更新计数,只在拥有者端用
    /// </summary>
    public class MoonstarArrowProj : TracerAmmoProj
    {
        #region 调参旋钮
        public const int SplitUpdate = 10;              //按更新计,约 5 帧
        public const float CloneDamage = 0.75f;
        public const float CloneSpeed = 0.85f;
        public const float HomingRange = 520f;          //像素
        public const float HomingTurn = 0.018f;         //弧度每更新
        public const int RetargetInterval = 6;          //按更新计
        public const int TracerPoints = 6;
        public const float TracerWidth = 6f;            //像素,复制体用 2/3
        public const int GhostImages = 4;
        public static readonly Color Body = new(146, 172, 232);
        public static readonly Color Core = new(236, 240, 255);
        public static readonly Color CloneBody = new(112, 228, 228);
        public static readonly Color CloneTint = new(150, 220, 255);
        private static readonly SoundStyle HitSound = new SoundStyle("CalamityEntropy/Assets/Sounds/crystalsound", 1, 3) with { Volume = 0.3f, Pitch = 0.45f, PitchVariance = 0.3f, MaxInstances = 3, SoundLimitBehavior = SoundLimitBehavior.IgnoreNew };
        #endregion

        public override string Texture => "CalamityEntropy/Content/Items/Ammo/MoonstarArrow";

        private bool IsClone => Projectile.ai[0] != 0f;
        private bool splitShown;
        private int target = -1;
        private int retargetTick;

        protected override int Updates => 2;
        protected override int Lifetime => 180;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = 6;
            ProjectileID.Sets.TrailingMode[Type] = 2;
        }

        protected override void SetAmmoDefaults() {
            Projectile.width = Projectile.height = 10;
            Projectile.arrow = true;
        }

        protected override AmmoTracer CreateTracer() => IsClone
            ? new AmmoTracer(TracerPoints, TracerWidth * 2f / 3f, CloneBody) { CoreColor = Core, Opacity = 0.6f }
            : new AmmoTracer(TracerPoints, TracerWidth, Body) { CoreColor = Core };

        protected override void FlightAI() {
            if (IsClone && !splitShown) {
                splitShown = true;
                if (!Main.dedServ) {
                    SplitFX();
                }
            }
            if (!IsClone && Projectile.owner == Main.myPlayer && ++Projectile.localAI[0] == SplitUpdate) {
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Projectile.velocity * CloneSpeed, Type,
                    (int)(Projectile.damage * CloneDamage), Projectile.knockBack * CloneDamage, Projectile.owner, 1f);
            }
            Home();
            //箭矢贴图朝下,减半圆周让箭头始终朝向速度方向
            Projectile.rotation = Projectile.velocity.ToRotation() - MathHelper.PiOver2;
            Lighting.AddLight(Projectile.Center, (IsClone ? CloneBody : Body).ToVector3() * 0.35f);
        }

        private void Home() {
            if (--retargetTick <= 0) {
                retargetTick = RetargetInterval;
                target = FindTarget();
            }
            if (target < 0) {
                return;
            }
            NPC npc = Main.npc[target];
            if (!npc.active || !npc.CanBeChasedBy(Projectile)) {
                target = -1;
                return;
            }
            float speed = Projectile.velocity.Length();
            float angle = Projectile.velocity.ToRotation().AngleTowards((npc.Center - Projectile.Center).ToRotation(), HomingTurn);
            Projectile.velocity = angle.ToRotationVector2() * speed;
        }

        private int FindTarget() {
            int best = -1;
            float bestDist = HomingRange;
            foreach (NPC npc in Main.ActiveNPCs) {
                if (!npc.CanBeChasedBy(Projectile)) {
                    continue;
                }
                float d = Vector2.Distance(Projectile.Center, npc.Center);
                if (d < bestDist && Collision.CanHit(Projectile.Center, 1, 1, npc.position, npc.width, npc.height)) {
                    bestDist = d;
                    best = npc.whoAmI;
                }
            }
            return best;
        }

        //复制体出现:沿飞行方向两侧各迸一道细光
        private void SplitFX() {
            Vector2 side = Forward.RotatedBy(MathHelper.PiOver2);
            PRTLoader.NewParticle<PRT_SparkleCal>(Projectile.Center, Vector2.Zero, Color.White, 0.5f).Configure(CloneBody, 12, 0f, 1.8f);
            for (int s = -1; s <= 1; s += 2) {
                PRTLoader.NewParticle<PRT_GlowSparkCal>(Projectile.Center, (side * s + Forward * 0.4f) * 2.5f, CloneBody, 0.012f)
                    .Configure(false, 10, new Vector2(0.3f, 1.3f));
            }
        }

        protected override void ImpactFX(Vector2 at, Vector2 forward, bool onTile) {
            Color body = IsClone ? CloneBody : Body;
            SoundEngine.PlaySound(onTile || IsClone ? HitSound with { Volume = 0.2f } : HitSound, at);
            PRTLoader.NewParticle<PRT_SparkleCal>(at, Vector2.Zero, Color.White, IsClone ? 0.45f : 0.6f).Configure(body, 10, 0f, 2f);
            for (int i = 0; i < 5; i++) {
                Vector2 dir = (-forward).RotatedBy(Main.rand.NextFloat(-1.3f, 1.3f));
                PRTLoader.NewParticle<PRT_GlowSparkCal>(at, dir * Main.rand.NextFloat(3f, 7f), i % 2 == 0 ? Color.White : body, Main.rand.NextFloat(0.011f, 0.016f))
                    .Configure(false, Main.rand.Next(8, 12), new Vector2(0.3f, 1.4f));
            }
        }

        protected override void DrawBody(Color lightColor, float opacity) {
            if (opacity <= 0f) {
                return;
            }
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Vector2 origin = tex.Size() / 2f;
            Vector2 pos = Projectile.Center - Main.screenPosition;
            if (!IsClone) {
                Main.spriteBatch.Draw(tex, pos, null, Color.Lerp(lightColor, Color.White, 0.8f) * opacity, Projectile.rotation, origin, 1f, SpriteEffects.None, 0f);
                return;
            }
            //复制体:半透明残影加一层加亮
            Vector2 half = Projectile.Size / 2f;
            for (int i = GhostImages - 1; i >= 1; i--) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    continue;
                }
                float k = 1f - i / (float)GhostImages;
                Main.spriteBatch.Draw(tex, Projectile.oldPos[i] + half - Main.screenPosition, null, CloneTint * (0.35f * k * opacity), Projectile.oldRot[i], origin, 1f, SpriteEffects.None, 0f);
            }
            Main.spriteBatch.Draw(tex, pos, null, CloneTint * (0.6f * opacity), Projectile.rotation, origin, 1f, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(tex, pos, null, (CloneBody with { A = 0 }) * (0.35f * opacity), Projectile.rotation, origin, 1f, SpriteEffects.None, 0f);
        }
    }
}
