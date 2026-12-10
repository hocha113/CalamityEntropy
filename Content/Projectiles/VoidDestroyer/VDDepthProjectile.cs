using CalamityEntropy.Content.NPCs.VoidDestroyer;
using CalamityEntropy.Content.NPCs.VoidDestroyer.Core;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.DataStructures;

namespace CalamityEntropy.Content.Projectiles.VoidDestroyer
{
    /// <summary>深度弹幕生成来源,将初始 Z/ZVel/ZAccel 传入 OnSpawn 使生成包立即带正确深度</summary>
    public sealed class VDDepthSource : IEntitySource
    {
        public string Context => "VDDepth";
        public NPC Npc;
        public float Z;
        public float ZVel;
        public float ZAccel;

        public VDDepthSource(NPC npc, float z, float zVel, float zAccel) {
            Npc = npc;
            Z = z;
            ZVel = zVel;
            ZAccel = zAccel;
        }
    }

    /// <summary>深度弹幕基类:Z 决定投影分层与判定带,随生成包同步后各端按帧积分</summary>
    public abstract class VDDepthProjectile : VDHostileProjectile, IVDDepthDrawable
    {
        public float Z;
        public float ZVel;
        public float ZAccel;

        public const int TrailLength = 8;
        protected readonly Vector2[] trailPos = new Vector2[TrailLength];
        protected readonly float[] trailZ = new float[TrailLength];
        protected int trailCount;

        private bool whooshed;
        private bool incomingCued;
        protected VDDepthLayer Layer { get; private set; }

        float IVDDepthDrawable.DepthZ => Z;

        public bool HasDepth => Z != 0f || ZVel != 0f || ZAccel != 0f;
        public bool Approaching => (Z > 0f && ZVel < 0f) || (Z < 0f && ZVel > 0f);
        public Vector2 ProjectedCenter => VDDepth.Project(Projectile.Center, Z);
        public float DrawScale => Projectile.scale * VDDepth.Scale(Z);

        public virtual float MarkerRadius => VDDirector.DepthMarkerRadius;
        public virtual Color MarkerColor => VDVfx.DepthMarker;
        public virtual bool WantsMarker => HasDepth && Approaching && !VDDepth.InHitBand(Z, ZVel);

        /// <summary>到达平面剩余帧数,不逼近返回 -1</summary>
        public float FramesToPlane() {
            if (!Approaching) {
                return -1f;
            }
            if (Math.Abs(ZAccel) < 1e-5f) {
                return Math.Abs(Z / ZVel);
            }
            //Z + ZVel t + 0.5 a t² = 0,取最小正根
            float a = 0.5f * ZAccel;
            float disc = ZVel * ZVel - 4f * a * Z;
            if (disc < 0f) {
                return Math.Abs(Z / ZVel);
            }
            float sq = MathF.Sqrt(disc);
            float t1 = (-ZVel + sq) / (2f * a);
            float t2 = (-ZVel - sq) / (2f * a);
            float best = float.MaxValue;
            if (t1 > 0f) {
                best = t1;
            }
            if (t2 > 0f && t2 < best) {
                best = t2;
            }
            return best == float.MaxValue ? Math.Abs(Z / ZVel) : best;
        }

        public virtual Vector2 PredictedLanding() {
            float frames = FramesToPlane();
            if (frames < 0f) {
                return Projectile.Center;
            }
            return Projectile.Center + Projectile.velocity * frames;
        }

        public float MarkerProgress() {
            float frames = FramesToPlane();
            if (frames < 0f) {
                return 0f;
            }
            return 1f - MathHelper.Clamp(frames / VDDirector.DepthMarkerLeadFrames, 0f, 1f);
        }

        #region 生成与同步
        public override void OnSpawn(IEntitySource source) {
            if (source is VDDepthSource depth) {
                Z = depth.Z;
                ZVel = depth.ZVel;
                ZAccel = depth.ZAccel;
            }
            for (int i = 0; i < TrailLength; i++) {
                trailPos[i] = Projectile.Center;
                trailZ[i] = Z;
            }
            OnDepthSpawn(source);
        }

        protected virtual void OnDepthSpawn(IEntitySource source) {
        }

        public override void SendExtraAI(BinaryWriter writer) {
            writer.Write(Z);
            writer.Write(ZVel);
            writer.Write(ZAccel);
            SendDepthExtraAI(writer);
        }

        public override void ReceiveExtraAI(BinaryReader reader) {
            Z = reader.ReadSingle();
            ZVel = reader.ReadSingle();
            ZAccel = reader.ReadSingle();
            ReceiveDepthExtraAI(reader);
        }

        protected virtual void SendDepthExtraAI(BinaryWriter writer) {
        }

        protected virtual void ReceiveDepthExtraAI(BinaryReader reader) {
        }
        #endregion

        #region AI
        public sealed override void AI() {
            DepthAI();
            StepDepth();
            PushTrail();
            DepthCues();
        }

        protected abstract void DepthAI();

        protected virtual void StepDepth() {
            if (!HasDepth) {
                return;
            }
            ZVel += ZAccel;
            Z += ZVel;
        }

        protected void PushTrail() {
            for (int i = TrailLength - 1; i > 0; i--) {
                trailPos[i] = trailPos[i - 1];
                trailZ[i] = trailZ[i - 1];
            }
            trailPos[0] = Projectile.Center;
            trailZ[0] = Z;
            if (trailCount < TrailLength) {
                trailCount++;
            }
        }

        private void DepthCues() {
            if (Main.dedServ || !HasDepth) {
                return;
            }
            if (!whooshed && ZVel < 0f && Z <= VDDirector.DepthWhooshZ) {
                whooshed = true;
                float strength = WhooshStrength;
                if (strength > 0f) {
                    VDVfx.PassBy(ProjectedCenter, strength);
                }
            }
            if (!incomingCued && WantsMarker && MarkerProgress() > 0f) {
                incomingCued = true;
                if (Projectile.identity % 3 == 0) {
                    CEUtils.PlaySound("vbapear", VDDepth.DopplerPitch(Z), PredictedLanding(), 3, 0.35f);
                }
            }
        }

        protected virtual float WhooshStrength => 0.35f;

        protected bool OutOfSight => Z < VDDirector.DepthNearFadeZ - 0.05f || Z > VDDirector.DepthFogFullZ + 1.5f;
        #endregion

        #region 判定
        public sealed override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            if (HasDepth && !VDDepth.InHitBand(Z, ZVel)) {
                return false;
            }
            return CollidingOnPlane(projHitbox, targetHitbox);
        }

        protected virtual bool? CollidingOnPlane(Rectangle projHitbox, Rectangle targetHitbox) => null;
        #endregion

        #region 分层与绘制
        public sealed override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI) {
            Layer = HasDepth ? VDDepth.LayerOf(Z) : VDDepthLayer.Plane;
            if (Layer == VDDepthLayer.Far && VDDepth.FarLayerUsable(ProjectedCenter)) {
                Projectile.hide = true;
                VDDepthStage.RegisterFar(this);
            }
            else if (Layer == VDDepthLayer.Near) {
                Projectile.hide = true;
                overPlayers.Add(index);
            }
            else {
                Layer = VDDepthLayer.Plane;
                Projectile.hide = false;
            }
            if (WantsMarker) {
                VDDepthStage.RegisterMarker(this);
            }
        }

        public sealed override bool PreDraw(ref Color lightColor) {
            DrawDepth(Main.spriteBatch);
            return false;
        }

        void IVDDepthDrawable.DrawDepthFar(SpriteBatch spriteBatch) => DrawDepth(spriteBatch);

        void IVDDepthDrawable.DrawDepthMarker(SpriteBatch spriteBatch) => DrawMarker(spriteBatch);

        protected abstract void DrawDepth(SpriteBatch spriteBatch);

        protected virtual void DrawMarker(SpriteBatch spriteBatch) {
            float p = MarkerProgress();
            if (p <= 0f) {
                return;
            }
            VDVfx.DrawDepthMarker(PredictedLanding(), p, MarkerRadius * Projectile.scale, MarkerColor, 0.9f);
        }

        //按各自历史 Z 投影绘制残影(需在加法批次内)
        protected void DrawDepthTrail(Texture2D tex, Vector2 origin, Color color, float baseAlpha, float scaleFalloff = 0.04f) {
            for (int i = 1; i < trailCount; i++) {
                float a = (1f - i / (float)TrailLength) * baseAlpha * VDDepth.Alpha(trailZ[i]);
                if (a <= 0.01f) {
                    continue;
                }
                Vector2 pos = VDDepth.Project(trailPos[i], trailZ[i]) - Main.screenPosition;
                float s = Projectile.scale * VDDepth.Scale(trailZ[i]) * (1f - i * scaleFalloff);
                Main.spriteBatch.Draw(tex, pos, null, VDDepth.Fog(color, trailZ[i]) * a, Projectile.rotation, origin, s, SpriteEffects.None, 0f);
            }
        }
        #endregion
    }
}
