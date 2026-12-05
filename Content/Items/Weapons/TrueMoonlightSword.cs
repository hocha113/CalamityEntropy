using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.Particles;
using CalamityEntropy.Content.Particles.CalamityPorts;
using CalamityEntropy.Core.Graphics;
using InnoVault;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons
{
    public class TrueMoonlightSword : ModItem
    {
        public override void SetDefaults() {
            Item.damage = 100;
            Item.DamageType = ModContent.GetInstance<MeleeDamageClass>();
            Item.width = 48;
            Item.height = 60;
            Item.useTime = 37;
            Item.useAnimation = 37;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.knockBack = 6;
            Item.value = Item.buyPrice(gold: 20);
            Item.rare = ItemRarityID.Pink;
            Item.UseSound = null;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.autoReuse = true;
            Item.shoot = ModContent.ProjectileType<TrueMoonlightSwordHeld>();
            Item.shootSpeed = 12f;
            Item.scale *= 0.5f;
        }
        public int atkType = 1;
        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
            Projectile.NewProjectile(source, position, velocity, type, damage, knockback, player.whoAmI, atkType == 0 ? -1 : atkType);
            atkType *= -1;
            return false;
        }

        public override bool MeleePrefix() {
            return true;
        }
        public override void AddRecipes() {
            CreateRecipe().AddIngredient<MoonlightSword>()
                .AddIngredient(ItemID.ChlorophyteBar, 20)
                .AddIngredient(ItemID.SoulofMight, 10)
                .AddTile(TileID.MythrilAnvil)
                .Register();
        }
    }
    public class TrueMoonlightSwordHeld : ModProjectile
    {
        public override string Texture => "CalamityEntropy/Content/Items/Weapons/TrueMoonlightSword";
        //拖尾贴图,加载期由 VaultLoaden 赋值;拖尾着色器读共享基座 CEEffectAssets
        [VaultLoaden("CalamityEntropy/Assets/MotionTrail2")]
        internal static Asset<Texture2D> AssetsMotionTrail2Tex;
        List<float> odr = new List<float>();
        public override void SetStaticDefaults() {
            Main.projFrames[Projectile.type] = 1;
            ProjectileID.Sets.TrailingMode[Type] = 2;
            ProjectileID.Sets.TrailCacheLength[Type] = 12;

        }
        public override void SetDefaults() {
            Projectile.DamageType = DamageClass.Melee;
            Projectile.width = 1;
            Projectile.height = 1;
            Projectile.friendly = true;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.timeLeft = 100000;
            Projectile.MaxUpdates = 16;
            Projectile.light = 1;
        }
        public float counter = 0;
        public float scale = 1;
        public float alpha = 0;
        public bool init = true;
        public bool shoot = true;
        public int stopTime = -1;
        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            if (stopTime < 0) {
                stopTime = 6 * Projectile.MaxUpdates;
                ScreenShaker.AddShake(new ScreenShaker.NoDirQuickShake(8));
            }
            for (int i = 0; i < 16; i++) {
                //带Cal后缀是CalamityPorts,Configure签名对齐Calamity原构造不是统一五参
                PRTLoader.NewParticle<PRT_GlowSparkCal>(target.Center, Projectile.velocity.normalize().RotatedByRandom(0.46f) * Main.rand.NextFloat(16, 30), Color.LightSeaGreen * 1.6f, Projectile.scale * 0.06f).Configure(false, 14, new Vector2(0.3f, 1), false, false);
            }
            for (int i = 0; i < 24; i++)
                PRTLoader.NewParticle<PRT_GlowSparkCal>(target.Center, CEUtils.randomRot().ToRotationVector2() * Main.rand.NextFloat(0.6f, 1) * 14, Main.rand.NextBool() ? Color.BlueViolet : Color.LightGreen, 0.06f * Main.rand.NextFloat(0.65f, 1f)).Configure(false, 11, new Vector2(3f, 0.4f), true);

            CEUtils.PlaySound("truemoonlighthit", Main.rand.NextFloat(1.3f, 1.5f), target.Center, 4, 0.6f * CEUtils.WeapSound);
        }
        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers) {
            modifiers.FinalDamage *= Main.rand.NextFloat(1, 1.25f);
        }
        public override void AI() {
            Player owner = Projectile.GetOwner();
            float MaxUpdateTimes = owner.itemTimeMax * Projectile.MaxUpdates;
            float progress = (counter / MaxUpdateTimes);
            if (stopTime <= 0) {
                counter++;
            }
            if (init) {
                CEUtils.PlaySound("moonlightswordattack" + Main.rand.Next(2), 1.2f + Projectile.ai[0] * 0.08f, Projectile.Center);
                float scale_ = owner.HeldItem.scale;
                owner.ApplyMeleeScale(ref scale_);
                Projectile.scale *= scale_;
                init = false;
                if (Main.myPlayer == Projectile.owner) {
                    Projectile.NewProjectile(Projectile.GetSource_FromAI(), Projectile.Center, Projectile.velocity * 2, ModContent.ProjectileType<TrueMoonlightShoot>(), Projectile.damage, Projectile.knockBack / 2, Projectile.owner);
                }
            }
            odr.Add(Projectile.rotation);
            Projectile.timeLeft = 3;
            float RotF = 3.8f;
            alpha = 1;
            scale = 1f;
            float cr = MathHelper.ToRadians(60);
            if (progress <= 0.5f) {
                Projectile.rotation = Projectile.velocity.ToRotation() + (RotF * -0.5f + CEUtils.Parabola(progress, RotF + cr)) * Projectile.ai[0];
            }
            else {
                Projectile.rotation = Projectile.velocity.ToRotation() + (RotF * 0.5f + cr - CEUtils.GetRepeatedCosFromZeroToOne(2 * (progress - 0.5f), 1) * cr) * Projectile.ai[0];
            }
            Projectile.Center = Projectile.GetOwner().MountedCenter;


            if (odr.Count > 2600) {
                odr.RemoveAt(0);
            }
            if (Projectile.velocity.X > 0) {
                owner.direction = 1;
                owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, Projectile.rotation - (float)(Math.PI * 0.5f));
            }
            else {
                owner.direction = -1;
                owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, Projectile.rotation - (float)(Math.PI * 0.5f));
            }
            owner.heldProj = Projectile.whoAmI;
            owner.itemTime = 2;
            owner.itemAnimation = 2;
            if (counter > MaxUpdateTimes) {
                owner.itemTime = 1;
                owner.itemAnimation = 1;
                Projectile.Kill();
            }
            if (stopTime > 0) {
                stopTime--;
            }
            else {
                odr.Add(Projectile.rotation);
                if (odr.Count > 16) {
                    odr.RemoveAt(0);
                }
            }
        }
        public override bool ShouldUpdatePosition() {
            return false;
        }

        public override bool PreDraw(ref Color lightColor) {
            {
                Texture2D tex = Projectile.GetTexture();
                Texture2D trail = CEExtraAssets.MotionTrail2;
                List<ColoredVertex> ve = new List<ColoredVertex>();
                float MaxUpdateTimes = Projectile.GetOwner().itemTimeMax * Projectile.MaxUpdates;
                float progress = (counter / MaxUpdateTimes);

                for (int i = 0; i < odr.Count; i++) {
                    Color b = new Color(220, 200, 255);
                    ve.Add(new ColoredVertex(Projectile.Center - Main.screenPosition + (new Vector2(202 * Projectile.scale, 0).RotatedBy(odr[i])),
                          new Vector3((i) / ((float)odr.Count - 1), 1, 1),
                          b));
                    ve.Add(new ColoredVertex(Projectile.Center - Main.screenPosition,
                          new Vector3((i) / ((float)odr.Count - 1), 0, 1),
                          b));
                }
                if (ve.Count >= 3) {
                    var gd = Main.graphics.GraphicsDevice;
                    SpriteBatch sb = Main.spriteBatch;
                    Effect shader = CEEffectAssets.SwordTrail2;
                    sb.End();
                    sb.Begin(SpriteSortMode.Immediate, BlendState.Additive, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
                    shader.Parameters["color2"].SetValue((new Color(200, 255, 200)).ToVector4());
                    shader.Parameters["color1"].SetValue((new Color(100, 160, 100)).ToVector4());
                    shader.Parameters["alpha"].SetValue(float.Max(0, (0.5f - progress) / 0.5f));
                    shader.CurrentTechnique.Passes["EffectPass"].Apply();
                    shader.Parameters["uTime"].SetValue(Main.GlobalTimeWrappedHourly * 16 * Projectile.ai[0]);
                    gd.Textures[1] = CEExtraAssets.B1;
                    gd.Textures[0] = trail;
                    gd.DrawUserPrimitives(PrimitiveType.TriangleStrip, ve.ToArray(), 0, ve.Count - 2);

                    sb.End();
                    sb.Begin(SpriteSortMode.Immediate, BlendState.Additive, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
                    shader.Parameters["color2"].SetValue((new Color(100, 155, 255)).ToVector4());
                    shader.Parameters["color1"].SetValue((new Color(100, 220, 255)).ToVector4());
                    shader.Parameters["alpha"].SetValue(float.Max(0, (0.5f - progress) / 0.5f));
                    shader.CurrentTechnique.Passes["EffectPass"].Apply();
                    gd.Textures[0] = AssetsMotionTrail2Tex.Value;
                    shader.Parameters["uTime"].SetValue(Main.GlobalTimeWrappedHourly * 16 * Projectile.ai[0]);
                    gd.Textures[1] = CEExtraAssets.B1;
                    gd.DrawUserPrimitives(PrimitiveType.TriangleStrip, ve.ToArray(), 0, ve.Count - 2);
                    Main.spriteBatch.ExitShaderRegion();
                }


                int dir = (int)(Projectile.ai[0]);
                Vector2 origin = dir > 0 ? new Vector2(0, tex.Height) : new Vector2(tex.Width, tex.Height);
                SpriteEffects effect = dir > 0 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
                float rot = dir > 0 ? Projectile.rotation + MathHelper.PiOver4 : Projectile.rotation + MathHelper.Pi * 0.75f;

                float MaxUpdateTime = Projectile.GetOwner().itemTimeMax * Projectile.MaxUpdates;

                Main.EntitySpriteDraw(tex, Projectile.Center + Projectile.GetOwner().gfxOffY * Vector2.UnitY - Main.screenPosition, null, lightColor * alpha, rot, origin, Projectile.scale * scale, effect);
            }
            {
                Texture2D trail = CEExtraAssets.MotionTrail5;
                List<ColoredVertex> ve = new List<ColoredVertex>();
                List<Vector2> p1 = new List<Vector2>();
                List<Vector2> p2 = new List<Vector2>();

                float MaxUpdateTimes = Projectile.GetOwner().itemTimeMax * Projectile.MaxUpdates;
                float progress = (counter / MaxUpdateTimes);
                float rot = Projectile.rotation - Projectile.ai[0] * (0.8f - progress * 1.6f);

                for (float i = -1; i <= 1; i += 0.01f) {
                    p2.Add(((i * 1f).ToRotationVector2() * new Vector2(1.2f, 1)).RotatedBy(rot) * 10);
                    p1.Add(((i * 1.4f).ToRotationVector2() * new Vector2(1.2f, 1)).RotatedBy(rot) * 240);
                }
                float a = 1f;

                if (progress > 0.4f)
                    a = 1 - (progress - 0.4f) / 0.2f;
                if (a < 0)
                    a = 0;
                a *= 0.32f;
                for (int i = 0; i < p1.Count; i++) {
                    Color b = new Color(230, 220, 255) * a;
                    ve.Add(new ColoredVertex(Projectile.Center + rot.ToRotationVector2() * -10 * Projectile.scale - Main.screenPosition + p1[i] * Projectile.scale,
                          new Vector3((i) / ((float)p1.Count - 1), 1, 1),
                          b));
                    ve.Add(new ColoredVertex(Projectile.Center + rot.ToRotationVector2() * -10 * Projectile.scale - Main.screenPosition + p2[i] * Projectile.scale,
                          new Vector3((i) / ((float)p1.Count - 1), 0, 1),
                          b));
                }
                if (ve.Count >= 3) {
                    var gd = Main.graphics.GraphicsDevice;
                    SpriteBatch sb = Main.spriteBatch;
                    Effect shader = CEEffectAssets.SwordTrail2;
                    sb.End();
                    sb.Begin(SpriteSortMode.Immediate, BlendState.Additive, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
                    shader.Parameters["color2"].SetValue((new Color(60, 155, 255)).ToVector4());
                    shader.Parameters["color1"].SetValue((new Color(40, 220, 255)).ToVector4());
                    shader.Parameters["alpha"].SetValue(a);
                    shader.Parameters["uTime"].SetValue(Main.GlobalTimeWrappedHourly * 16 * Projectile.ai[0]);
                    gd.Textures[1] = CEExtraAssets.B1;
                    shader.CurrentTechnique.Passes["EffectPass"].Apply();

                    gd.Textures[0] = trail;

                    gd.DrawUserPrimitives(PrimitiveType.TriangleStrip, ve.ToArray(), 0, ve.Count - 2);
                    //不还原的话后面画的弹幕全被这层着色器染蓝、乘透明度
                    gd.Textures[1] = null;
                    Main.spriteBatch.ExitShaderRegion();
                }
            }
            return false;
        }
        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            return CEUtils.LineThroughRect(Projectile.Center, Projectile.Center + Projectile.rotation.ToRotationVector2() * (252 * (Projectile.ai[0] == 2 ? 1.24f : 1)) * Projectile.scale * scale, targetHitbox, 64);
        }
        public override void CutTiles() {
            Utils.PlotTileLine(Projectile.Center, Projectile.Center + Projectile.rotation.ToRotationVector2() * (252 * (Projectile.ai[0] == 2 ? 1.24f : 1)) * Projectile.scale * scale, 54, DelegateMethods.CutTiles);
        }
    }
    public class TrueMoonlightShoot : ModProjectile
    {
        public override string Texture => CEUtils.WhiteTexPath;
        public override void SetDefaults() {
            Projectile.DamageType = DamageClass.Melee;
            Projectile.width = 360;
            Projectile.height = 360;
            Projectile.MaxUpdates = 4;
            Projectile.friendly = true;
            Projectile.penetrate = 5;
            //360 的判定盒不能直接撞墙,改由 AI 测剑气前沿
            Projectile.tileCollide = false;
            Projectile.light = 1f;
            Projectile.timeLeft = 120;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
        }
        /// <summary>剑气弧顶在中心前方的距离,像素</summary>
        public const float FrontOffset = 120f;
        public override bool? CanHitNPC(NPC target) {
            if (Projectile.timeLeft < 16)
                return false;
            return base.CanHitNPC(target);
        }
        public override void AI() {
            Projectile.rotation = Projectile.velocity.ToRotation();
            Projectile.Opacity = Projectile.timeLeft / 30f;

            Projectile.velocity *= 0.96f;
            if (MoonlightSwordShared.HitsWall(Projectile, FrontOffset)) {
                MoonlightSwordShared.WallBurst(Projectile, FrontOffset, new Color(120, 230, 255), new Color(140, 150, 255));
                Projectile.Kill();
            }
        }
        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers) {

        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D trail = CEExtraAssets.MotionTrail5;
            List<ColoredVertex> ve = new List<ColoredVertex>();
            List<Vector2> p1 = new List<Vector2>();
            List<Vector2> p2 = new List<Vector2>();
            for (float i = -1; i <= 1; i += 0.01f) {
                p2.Add(((i * 1f).ToRotationVector2() * new Vector2(1.2f, 0.7f * Projectile.Opacity)).RotatedBy(Projectile.rotation) * 10);
                p1.Add(((i * 1.6f).ToRotationVector2() * new Vector2(1.2f, 0.7f * Projectile.Opacity)).RotatedBy(Projectile.rotation) * 256);
            }
            for (int i = 0; i < p1.Count; i++) {
                Color b = new Color(230, 220, 255);
                ve.Add(new ColoredVertex(Projectile.Center + Projectile.rotation.ToRotationVector2() * -180 - Main.screenPosition + p1[i],
                      new Vector3((i) / ((float)p1.Count - 1), 1, 1),
                      b));
                ve.Add(new ColoredVertex(Projectile.Center + Projectile.rotation.ToRotationVector2() * -180 - Main.screenPosition + p2[i],
                      new Vector3((i) / ((float)p1.Count - 1), 0, 1),
                      b));
            }
            if (ve.Count >= 3) {
                var gd = Main.graphics.GraphicsDevice;
                SpriteBatch sb = Main.spriteBatch;
                Effect shader = CEEffectAssets.SwordTrail2;
                sb.End();
                sb.Begin(SpriteSortMode.Immediate, BlendState.Additive, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
                shader.Parameters["color2"].SetValue((new Color(60, 155, 255)).ToVector4());
                shader.Parameters["color1"].SetValue((new Color(40, 220, 255)).ToVector4());
                shader.Parameters["alpha"].SetValue(Projectile.Opacity);
                shader.Parameters["uTime"].SetValue(Main.GlobalTimeWrappedHourly * 16);
                gd.Textures[1] = CEExtraAssets.B1;
                shader.CurrentTechnique.Passes["EffectPass"].Apply();
                gd.Textures[0] = trail;
                gd.DrawUserPrimitives(PrimitiveType.TriangleStrip, ve.ToArray(), 0, ve.Count - 2);
                gd.DrawUserPrimitives(PrimitiveType.TriangleStrip, ve.ToArray(), 0, ve.Count - 2);
                Main.spriteBatch.ExitShaderRegion();
            }
            return false;
        }
        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            //AbyssalLine/Abyssal有的走CEAbyssScreen RT合成,Configure只管常规参数
            var line1 = PRTLoader.NewParticle<PRT_AbyssalLine>(target.Center, Vector2.Zero, new Color(220, 220, 255), 1f);
            line1.xadd = 0.8f;
            line1.lx = 1.4f;
            line1.spawnColor = new Color(212, 255, 212);
            line1.endColor = Color.DarkSeaGreen;
            line1.Configure(1, true, PRTDrawModeEnum.AdditiveBlend, CEUtils.randomRot());
            var line2 = PRTLoader.NewParticle<PRT_AbyssalLine>(target.Center, Vector2.Zero, new Color(220, 255, 255), 1f);
            line2.xadd = 0.8f;
            line2.lx = 1.4f;
            line2.spawnColor = new Color(212, 255, 212);
            line2.endColor = Color.DarkBlue;
            line2.Configure(1, true, PRTDrawModeEnum.AdditiveBlend, CEUtils.randomRot());
            //光效走AdditiveBlend,Configure尾参lifetime对齐旧timeLeft
            var line3 = PRTLoader.NewParticle<PRT_AbyssalLine>(target.Center, Vector2.Zero, new Color(220, 255, 220), 1f);
            line3.xadd = 0.8f;
            line3.lx = 1.4f;
            line3.spawnColor = new Color(212, 255, 212);
            line3.endColor = Color.DarkBlue;
            line3.Configure(1, true, PRTDrawModeEnum.AdditiveBlend, CEUtils.randomRot());
            for (int i = 0; i < 26; i++) {
                PRTLoader.NewParticle<PRT_HeavySmokeCal>(target.Center, Projectile.velocity * 0.7f + CEUtils.randomVec(12), new Color(140, 150, 255), 0.8f).Configure(1, 40, 0.04f, true, 0, true);
            }
            CEUtils.PlaySound("HammerShoot" + Main.rand.Next(1, 4), Main.rand.NextFloat(1f, 1.4f), Projectile.Center);
        }
    }

}
