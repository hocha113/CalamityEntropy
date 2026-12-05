using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Armor.Interstellar
{
    /// <summary>射手套的宇宙猎手:远程暴击伤害,加成在 <see cref="InterstellarArmorPlayer"/> 的 ModifyHit 里</summary>
    public class CosmicHunter : ModBuff
    {
        public override void SetStaticDefaults() {
            Main.buffNoSave[Type] = true;
        }

        public override void Update(Player player, ref int buffIndex) {
            player.GetModPlayer<InterstellarArmorPlayer>().CosmicHunter = true;
        }
    }

    /// <summary>
    /// 一团星云的样子:两层反向慢转的烟雾贴图(真透明,A 大于 0,压得住亮背景)加一点内光与零星星点
    /// 前 <see cref="InterstellarArmorPlayer.CloudArmDelay"/> 帧淡入,和能被接触的时刻对齐
    /// </summary>
    public class PRT_InterstellarNebula : BasePRT
    {
        [VaultLoaden("CalamityEntropy/Assets/Extra/Smoke")]
        private static Asset<Texture2D> smokeTex;
        [VaultLoaden("CalamityEntropy/Assets/Extra/Glow")]
        private static Asset<Texture2D> glowTex;

        #region 调参旋钮
        public const float SmokeVisible = 0.8f;         //Smoke 贴图实心部分占宽度的比例
        public const float GlowVisible = 0.44f;
        public const int FadeOutFrames = 40;
        public const float Drag = 0.94f;
        public const int SparkleChance = 22;            //每帧 1/N 冒一颗星点
        public static readonly Color Deep = new(84, 34, 168);
        public static readonly Color Rose = new(204, 86, 236);
        public static readonly Color Inner = new(226, 176, 255);
        #endregion

        private float radius;
        private float spinA;
        private float spinB;
        private float rotB;

        public override string Texture => CEUtils.WhiteTexPath;

        public static void Spawn(Vector2 position, Vector2 velocity, int lifetime, float radius) {
            var p = PRTLoader.NewParticle<PRT_InterstellarNebula>(position, velocity, Color.White, 1f);
            p.Lifetime = lifetime;
            p.radius = radius;
            p.Rotation = Main.rand.NextFloat(MathHelper.TwoPi);
            p.rotB = Main.rand.NextFloat(MathHelper.TwoPi);
            p.spinA = Main.rand.NextFloat(0.006f, 0.012f) * (Main.rand.NextBool() ? 1f : -1f);
            p.spinB = -p.spinA * 1.6f;
        }

        public override void SetProperty() {
            ShouldKillWhenOffScreen = false;
            if (Lifetime <= 0) {
                Lifetime = InterstellarArmorPlayer.CloudLife;
            }
        }

        private float Alpha {
            get {
                float fadeIn = Math.Clamp(Time / (float)InterstellarArmorPlayer.CloudArmDelay, 0f, 1f);
                float fadeOut = Math.Clamp((Lifetime - Time) / (float)FadeOutFrames, 0f, 1f);
                return fadeIn * fadeOut;
            }
        }

        public override void AI() {
            Velocity *= Drag;
            Rotation += spinA;
            rotB += spinB;
            if (Main.rand.NextBool(SparkleChance) && Alpha > 0.5f) {
                Vector2 at = Position + Main.rand.NextVector2Circular(radius * 0.7f, radius * 0.7f);
                PRTLoader.NewParticle<PRT_SparkleCal>(at, Vector2.Zero, Color.White, Main.rand.NextFloat(0.14f, 0.24f))
                    .Configure(Rose, Main.rand.Next(16, 26), 0.03f, 1.4f);
            }
        }

        public override bool PreDraw(SpriteBatch spriteBatch) {
            Texture2D smoke = smokeTex?.Value;
            Texture2D glow = glowTex?.Value;
            float a = Alpha;
            if (smoke == null || glow == null || a <= 0f) {
                return false;
            }
            Vector2 pos = Position - Main.screenPosition;
            Vector2 so = smoke.Size() / 2f;
            float s = radius * 2f / (smoke.Width * SmokeVisible);
            //外层深紫压暗,内层玫紫,都是真透明叠色;最后一层内光以 A = 0 叠加
            spriteBatch.Draw(smoke, pos, null, Deep * (0.62f * a), Rotation, so, s * 1.15f, SpriteEffects.None, 0f);
            spriteBatch.Draw(smoke, pos, null, Rose * (0.42f * a), rotB, so, s * 0.82f, SpriteEffects.None, 0f);
            float g = radius * 1.1f / (glow.Width * GlowVisible);
            spriteBatch.Draw(glow, pos, null, (Inner with { A = 0 }) * (0.32f * a), 0f, glow.Size() / 2f, g, SpriteEffects.None, 0f);
            return false;
        }
    }
}
