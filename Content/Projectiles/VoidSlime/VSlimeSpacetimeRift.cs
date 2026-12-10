using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using VSlimeVfx = CalamityEntropy.Content.NPCs.VoidSlime.VSlimeVfx;

namespace CalamityEntropy.Content.Projectiles.VoidSlime
{
    /// <summary>
    /// 时空裂隙(150/300/450,VSlimeRenderer合批):淡紫预警后裂开贯屏黑芯切口(开度过半判定)
    /// ai[0]朝向,ai[1]预警帧,ai[2]裂开帧(全参随生成同步)
    /// </summary>
    public class VSlimeSpacetimeRift : VSlimeBatchedProjectile
    {
        private const int OpenFrames = 6;
        private const int CloseFrames = 8;
        private const float CoreHalf = 9f; //黑芯半宽(px)
        private const float EdgeHalf = 2.5f; //亮边半宽(px)
        private const float GlowHalf = 46f; //辉光半宽(px)
        private const float HazeHalf = 120f; //外雾半宽(px)
        private const float WarnHalf = 3f;
        private static readonly Color Magenta = new(255, 70, 210);
        private static readonly Color Violet = new(160, 60, 255);
        private static readonly Color WarnColor = new(205, 170, 255);

        public override string Texture => CEUtils.WhiteTexPath;

        private float Angle => Projectile.ai[0];
        private int Warn => Math.Max(1, (int)Projectile.ai[1]);
        private int Open => Math.Max(OpenFrames + CloseFrames, (int)Projectile.ai[2]);
        private float Age => Projectile.localAI[0];
        private Vector2 Dir => Angle.ToRotationVector2();
        internal override float CullMargin => VSlimeDirector.RiftHalfLength;

        /// <summary>开度0..1</summary>
        private float Gape => Age < Warn ? 0f
            : GodDraw.EaseOut(GodDraw.Span(Age, Warn, Warn + OpenFrames)) * GodDraw.Span(Warn + Open - Age, 0f, CloseFrames);

        public override void SetExtraDefaults() {
            Projectile.width = 16;
            Projectile.height = 16;
        }

        public override bool ShouldUpdatePosition() => false;

        public override void AI() {
            if (Projectile.localAI[1] == 0f) {
                Projectile.localAI[1] = 1f;
                Projectile.timeLeft = Warn + Open + 1;
                Projectile.rotation = Angle;
            }
            Projectile.localAI[0]++;
            if (Main.dedServ) {
                return;
            }
            if (Age == Warn) {
                Vector2 near = NearestToLocal();
                SoundEngine.PlaySound(SoundID.Item60 with { Volume = 0.7f, Pitch = -0.3f, MaxInstances = 6 }, near);
                VSlimeVfx.Cue("void_laser", near, 0.7f, 0.5f, 4);
                VSlimeVfx.Shake(near, 4f);
            }
            float g = Gape;
            if (g > 0.2f) {
                Vector2 a = Projectile.Center - Dir * VSlimeDirector.RiftHalfLength;
                Vector2 b = Projectile.Center + Dir * VSlimeDirector.RiftHalfLength;
                DelegateMethods.v3_1 = new Vector3(0.8f, 0.3f, 0.9f) * g;
                Utils.PlotTileLine(a, b, 40f, DelegateMethods.CastLightOpen);
                EmitSparks(g);
            }
        }

        /// <summary>切口上距本地玩家最近点</summary>
        private Vector2 NearestToLocal() {
            float along = MathHelper.Clamp(Vector2.Dot(Main.LocalPlayer.Center - Projectile.Center, Dir), -VSlimeDirector.RiftHalfLength, VSlimeDirector.RiftHalfLength);
            return Projectile.Center + Dir * along;
        }

        /// <summary>在本地玩家附近沿切口撒品紫火星</summary>
        private void EmitSparks(float g) {
            Vector2 near = NearestToLocal();
            Vector2 normal = Dir.RotatedBy(MathHelper.PiOver2);
            for (int i = 0; i < 2; i++) {
                Vector2 pos = near + Dir * Main.rand.NextFloat(-900f, 900f);
                float side = Main.rand.NextBool() ? 1f : -1f;
                Dust d = Dust.NewDustPerfect(pos + normal * side * CoreHalf, DustID.RainbowMk2, normal * side * Main.rand.NextFloat(1f, 4f) * g, 0,
                    Main.rand.NextBool(3) ? Color.White : Magenta, Main.rand.NextFloat(0.8f, 1.3f));
                d.noGravity = true;
            }
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            if (Gape < 0.5f) {
                return false;
            }
            Vector2 a = Projectile.Center - Dir * VSlimeDirector.RiftHalfLength;
            Vector2 b = Projectile.Center + Dir * VSlimeDirector.RiftHalfLength;
            float point = 0f;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), a, b, VSlimeDirector.RiftHitHalfWidth * 2f, ref point);
        }

        /// <summary>预警细线(末12帧闪烁)或裂开外雾辉光与白亮边</summary>
        internal override void DrawLight(SpriteBatch sb) {
            Texture2D soft = GodDraw.SoftLine;
            if (Age < Warn) {
                float p = Age / Warn;
                float flicker = Age > Warn - 12 ? 0.6f + 0.4f * MathF.Sin(Age * 1.8f) : 1f;
                float k = GodDraw.Span(Age, 0f, 6f) * (0.55f + 0.45f * p) * flicker;
                Band(sb, soft, 0f, WarnHalf + 3f * p, GodDraw.Add(WarnColor, 0.9f * k));
                Band(sb, soft, 0f, WarnHalf * 4f, GodDraw.Add(Violet, 0.18f * k));
                return;
            }
            float g = Gape;
            if (g <= 0.01f) {
                return;
            }
            float pulse = 0.9f + 0.1f * MathF.Sin(Age * 0.5f);
            Band(sb, soft, 0f, HazeHalf * (0.6f + 0.4f * g), GodDraw.Add(Violet, 0.32f * g * pulse));
            Band(sb, soft, 0f, GlowHalf * g, GodDraw.Add(Magenta, 0.85f * g));
            float edge = CoreHalf * g + EdgeHalf;
            Band(sb, soft, edge, EdgeHalf * 1.6f, GodDraw.Add(Color.White, g));
            Band(sb, soft, -edge, EdgeHalf * 1.6f, GodDraw.Add(Color.White, g));
        }

        /// <summary>纯黑裂心(AlphaBlend真遮挡)</summary>
        internal override void DrawSolid(SpriteBatch sb) {
            float g = Gape;
            if (g <= 0.01f) {
                return;
            }
            Band(sb, CEUtils.pixelTex, 0f, CoreHalf * g, Color.Black * Math.Min(1f, g * 1.5f));
        }

        /// <summary>沿切口全长绘制偏移条带(offset为法向平移px)</summary>
        private void Band(SpriteBatch sb, Texture2D tex, float offset, float halfWidth, Color color) {
            Vector2 center = Projectile.Center + Dir.RotatedBy(MathHelper.PiOver2) * offset - Main.screenPosition;
            Vector2 scale = new Vector2(VSlimeDirector.RiftHalfLength * 2f / tex.Width, halfWidth * 2f / tex.Height);
            sb.Draw(tex, center, null, color, Angle, tex.Size() / 2f, scale, SpriteEffects.None, 0f);
        }
    }
}
