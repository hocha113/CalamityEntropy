using CalamityEntropy.Content.NPCs.VoidDestroyer;
using CalamityEntropy.Content.NPCs.VoidDestroyer.Core;
using CalamityEntropy.Content.Particles;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using VoidDestroyerNPC = CalamityEntropy.Content.NPCs.VoidDestroyer.VoidDestroyer;

namespace CalamityEntropy.Content.Projectiles.VoidDestroyer
{
    /// <summary>
    /// 无伤害;ai[0]:0 冲刺门寿命 ai[1],1 支援地面门;ai[2] 亮度倍率,0 当 1 倍
    /// 带深度时按 Z 投影、缩放、分层,Center 仍是平面位置
    /// </summary>
    public class VDPortal : ModProjectile, IVoidDestroyerProjectile, IVDDepthDrawable
    {
        public const int ModeDash = 0;
        public const int ModeReinforce = 1;

        public override string Texture => "CalamityEntropy/Assets/Extra/Empty";

        public int Mode => (int)Projectile.ai[0];
        public int TotalLife => (int)Math.Max(Projectile.ai[1], 20f);
        public float GlowMult => Projectile.ai[2] > 0f ? Projectile.ai[2] : 1f;
        /// <summary>门所在深度(0 平面),随生成包同步</summary>
        public float Depth;
        float IVDDepthDrawable.DepthZ => Depth;
        public Vector2 ProjectedCenter => VDDepth.Project(Projectile.Center, Depth);

        public override void SetDefaults() {
            Projectile.width = 20;
            Projectile.height = 20;
            Projectile.hostile = false;
            Projectile.friendly = false;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.penetrate = -1;
            Projectile.aiStyle = -1;
            Projectile.timeLeft = 60;
        }

        public override void OnSpawn(IEntitySource source) {
            if (source is VDDepthSource depth) {
                Depth = depth.Z;
            }
        }

        public override void SendExtraAI(BinaryWriter writer) => writer.Write(Depth);

        public override void ReceiveExtraAI(BinaryReader reader) => Depth = reader.ReadSingle();

        //velocity 仅作朝向同步,门体本身静止
        public override bool ShouldUpdatePosition() => false;

        /// <summary>开合程度:前 25% 展开,后 25% 收拢</summary>
        public float Openness() {
            float total = TotalLife;
            float age = total - Projectile.timeLeft;
            float open = MathHelper.Clamp(age / (total * 0.25f), 0f, 1f);
            float close = MathHelper.Clamp(Projectile.timeLeft / (total * 0.25f), 0f, 1f);
            return Math.Min(open, close);
        }

        public override void AI() {
            //首帧按 ai[1] 重定寿命
            if (Projectile.localAI[0] == 0f) {
                Projectile.localAI[0] = 1f;
                Projectile.timeLeft = TotalLife;
                if (!Main.dedServ) {
                    CEUtils.PlaySound("portal_emerge", (Mode == ModeDash ? 1.2f : 0.9f) * (Depth != 0f ? VDDepth.DopplerPitch(Depth) : 1f), ProjectedCenter, 4, 0.8f);
                }
            }
            if (Mode == ModeReinforce) {
                Projectile.rotation = MathHelper.PiOver2;
            }
            else if (Projectile.velocity != Vector2.Zero) {
                Projectile.rotation = Projectile.velocity.ToRotation();
            }
            float scale = VDDepth.Scale(Depth);
            if (Math.Abs(Depth) < 0.5f) {
                Lighting.AddLight(Projectile.Center, VoidDestroyerNPC.VoidPurple.ToVector3() * 0.8f * Openness());
            }
            if (!Main.dedServ && Main.rand.NextBool(2)) {
                float ang = Projectile.rotation + MathHelper.PiOver2;
                float extent = (Mode == ModeDash ? 90f : 70f) * scale;
                Vector2 pos = ProjectedCenter + ang.ToRotationVector2() * Main.rand.NextFloat(-extent, extent) * Openness();
                Vector2 v = CEUtils.randomPointInCircle(2f) * scale;
                var p = PRTLoader.NewParticle<PRT_Void>(pos, v, Color.White, Main.rand.NextFloat(0.8f, 1.3f) * Math.Max(scale, 0.4f));
                p.Opacity = 0.6f * VDDepth.Alpha(Depth);
                p.ad = 0.03f;
            }
        }

        public override bool? CanDamage() => false;

        #region 分层与绘制
        public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI) {
            VDDepthLayer layer = Depth == 0f ? VDDepthLayer.Plane : VDDepth.LayerOf(Depth);
            if (layer == VDDepthLayer.Far && VDDepth.FarLayerUsable(ProjectedCenter)) {
                Projectile.hide = true;
                VDDepthStage.RegisterFar(this);
            }
            else if (layer == VDDepthLayer.Near) {
                Projectile.hide = true;
                overPlayers.Add(index);
            }
            else {
                Projectile.hide = false;
            }
        }

        public override bool PreDraw(ref Color lightColor) {
            DrawPortal();
            return false;
        }

        void IVDDepthDrawable.DrawDepthFar(SpriteBatch spriteBatch) => DrawPortal();

        void IVDDepthDrawable.DrawDepthMarker(SpriteBatch spriteBatch) {
        }

        private void DrawPortal() {
            float size = (Mode == ModeDash ? 120f : 90f) * VDDepth.Scale(Depth);
            float glow = GlowMult * (Depth < 0f ? VDDepth.Alpha(Depth) / VDDirector.DepthNearAlphaMax : 1f);
            VoidDestroyerNPC.DrawPortalAt(ProjectedCenter, Openness(), Projectile.rotation, size, Main.screenPosition, glow);
        }
        #endregion
    }
}
