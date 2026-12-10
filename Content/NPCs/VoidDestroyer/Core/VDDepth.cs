using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.VoidDestroyer.Core
{
    /// <summary>深度层位(远景/平面/近景)</summary>
    public enum VDDepthLayer : byte
    {
        Far,
        Plane,
        Near,
    }

    /// <summary>纵深投影换算(Z=0 为玩家平面,+Z 远离,Scale=Focal/(Focal+Z))</summary>
    public static class VDDepth
    {
        public static float Scale(float z) {
            z = Math.Max(z, VDDirector.DepthNearClamp);
            return VDDirector.DepthFocal / (VDDirector.DepthFocal + z);
        }

        public static Vector2 CameraCenter => Main.screenPosition + new Vector2(Main.screenWidth, Main.screenHeight) * 0.5f;

        /// <summary>世界坐标透视投影(返回世界坐标)</summary>
        public static Vector2 Project(Vector2 world, float z) => Project(world, z, CameraCenter);

        public static Vector2 Project(Vector2 world, float z, Vector2 camera) => camera + (world - camera) * Scale(z);

        public static Vector2 WorldOffset(Vector2 apparentOffset, float z) => apparentOffset / Scale(z);

        public static Vector2 WorldFromApparent(Vector2 proxyCamera, Vector2 apparentOffset, float z) => proxyCamera + WorldOffset(apparentOffset, z);

        public static float W(float z) => 1f / Scale(z);  //透视校正权重

        /// <summary>屏幕插值分数转世界分数</summary>
        public static float ScreenToWorldFraction(float z0, float z1, float t) {
            t = MathHelper.Clamp(t, 0f, 1f);
            float w0 = W(z0);
            float w1 = W(z1);
            float denom = (1f - t) * w1 + t * w0;
            return denom <= 0.0001f ? t : t * w0 / denom;
        }

        public static float ZAtScreenFraction(float z0, float z1, float t) => MathHelper.Lerp(z0, z1, ScreenToWorldFraction(z0, z1, t));

        public static float HitBand(float zVel) => Math.Max(VDDirector.DepthHitBandMin, VDDirector.DepthHitBandVelMult * Math.Abs(zVel));

        public static bool InHitBand(float z, float zVel = 0f) => Math.Abs(z) <= HitBand(zVel);

        public static VDDepthLayer LayerOf(float z) {
            if (z >= VDDirector.DepthFarLayerZ) {
                return VDDepthLayer.Far;
            }
            if (z <= VDDirector.DepthNearLayerZ) {
                return VDDepthLayer.Near;
            }
            return VDDepthLayer.Plane;
        }

        public static float FogAmount(float z) => MathHelper.Clamp(z / VDDirector.DepthFogFullZ, 0f, 1f);

        public static Color Fog(Color color, float z) {
            float fog = FogAmount(z);
            if (fog <= 0f) {
                return color;
            }
            return Color.Lerp(color, VDVfx.FarFog, fog * 0.75f);
        }

        public static float Alpha(float z) {
            if (z >= 0f) {
                return MathHelper.Lerp(VDDirector.DepthFarAlphaFloor, 1f, Scale(z));
            }
            if (z >= VDDirector.DepthNearLayerZ) {
                float t = z / VDDirector.DepthNearLayerZ;
                return MathHelper.Lerp(1f, VDDirector.DepthNearAlphaMax, t);
            }
            float fade = MathHelper.Clamp((z - VDDirector.DepthNearFadeZ) / (VDDirector.DepthNearLayerZ - VDDirector.DepthNearFadeZ), 0f, 1f);
            return VDDirector.DepthNearAlphaMax * fade;
        }

        public static float DopplerPitch(float z) {
            float t = 1f - MathHelper.Clamp(z / VDDirector.DepthFogFullZ, 0f, 1f);
            return MathHelper.Lerp(VDDirector.DepthDopplerLow, VDDirector.DepthDopplerHigh, t);
        }

        /// <summary>地表下或投影落在实心物块内时退回原层</summary>
        public static bool FarLayerUsable(Vector2 projectedWorld) {
            if (Main.dedServ) {
                return false;
            }
            if (CameraCenter.Y > Main.worldSurface * 16f) {
                return false;
            }
            int tx = (int)(projectedWorld.X / 16f);
            int ty = (int)(projectedWorld.Y / 16f);
            if (!WorldGen.InWorld(tx, ty, 2)) {
                return true;
            }
            Tile tile = Framing.GetTileSafely(tx, ty);
            return !(tile.HasTile && Main.tileSolid[tile.TileType] && !Main.tileSolidTop[tile.TileType]);
        }

        public static float DiveCurve(float t) {
            t = MathHelper.Clamp(t, 0f, 1f);
            return t * t * t;
        }

        public static float RetreatCurve(float t) {
            t = MathHelper.Clamp(t, 0f, 1f);
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }
    }
}
