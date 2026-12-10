using CalamityEntropy.Content.NPCs.SandseaDragon;
using CalamityEntropy.Content.NPCs.SandseaDragon.Core;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.Projectiles.SandseaDragon
{
    /// <summary>
    /// 沙鲨墙的一排:一个弹幕承载整排 20 只沙鲨,沿 velocity 匀速直飞,排的方向与飞行方向垂直,排中按 ai[0] 留一个缺口
    /// 一排一个弹幕:生成只发一个包,判定与绘制都在一处集中做,几十只鲨鱼不各自切批次
    /// ai[0] 缺口中心在排轴上的偏移(像素,正向为飞行方向左转 90 度),ai[1] 种类随机种子;localAI[0] 存活帧
    /// 每只的种类由种子和序号散列得出,各端一致;命中带上撞到的那只的减益
    /// </summary>
    public class SandseaSharkWall : SandseaHostileProjectile
    {
        public override string Texture => "Terraria/Images/NPC_" + NPCID.SandShark;

        private const int FadeIn = 20;
        private const int FadeOut = 24;
        /// <summary>每只身后 4 道残影,间距约 1.5 帧的行程,越远越淡越小;排是匀速直飞,沿飞行方向回推即是旧位置</summary>
        private const int AfterimageCount = 4;
        private const float AfterimageGap = 12f;
        private const float AfterimageAlpha = 0.42f;
        private const float AfterimageShrink = 0.05f;
        /// <summary>绘制时各只沿飞行方向的错落与摆动,判定不随它动</summary>
        private const float StaggerDepth = 10f;
        private const float WobbleDepth = 4f;
        /// <summary>沿途每隔这么多帧,随机几只甩出沙尘</summary>
        private const int DustInterval = 8;
        private const int DustPerBurst = 3;
        private const float LightKeep = 0.55f;

        /// <summary>本端上一次撞到玩家的那只的种类,OnHitPlayer 与 Colliding 在同一端同一帧</summary>
        private int lastHitVariant;

        private float Age => Projectile.localAI[0];
        private float Gap => Projectile.ai[0];
        private int Seed => (int)Projectile.ai[1];
        private static int Count => SandseaDirector.WallCount;
        private Vector2 Dir => Projectile.velocity.SafeNormalize(Vector2.UnitY);
        private Vector2 Across {
            get {
                Vector2 d = Dir;
                return new Vector2(-d.Y, d.X);
            }
        }

        public override void SetStaticDefaults() {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = (int)(SandseaDirector.WallLength / 2f) + 400;
        }

        public override void SetExtraDefaults() {
            Projectile.width = 40;
            Projectile.height = 40;
        }

        private static float Offset(int i) => -SandseaDirector.WallLength / 2f + i * SandseaDirector.WallSpacing;

        private bool InGap(int i) => Math.Abs(Offset(i) - Gap) < SandseaDirector.WallGapHalf;

        /// <summary>种子与序号的整数散列,取低两位当种类</summary>
        private int Variant(int i) {
            uint h = (uint)Seed * 2654435761u + (uint)i * 40503u;
            h ^= h >> 13;
            h *= 0x5bd1e995u;
            h ^= h >> 15;
            return (int)(h & 3u);
        }

        /// <summary>每只沿飞行方向的固定错落,一排看起来是鱼群而不是尺子</summary>
        private float Stagger(int i) {
            uint h = (uint)Seed * 97u + (uint)i * 2246822519u;
            h ^= h >> 16;
            return ((h & 255u) / 255f - 0.5f) * 2f * StaggerDepth;
        }

        public override void AI() {
            if (Projectile.localAI[1] == 0f) {
                Projectile.localAI[1] = 1f;
                Projectile.timeLeft = (int)(SandseaDirector.WallTravel / SandseaDirector.WallSpeed);
            }
            Projectile.localAI[0]++;
            Projectile.rotation = Projectile.velocity.ToRotation();
            Projectile.Opacity = MathHelper.Clamp(Age / FadeIn, 0f, 1f) * MathHelper.Clamp(Projectile.timeLeft / (float)FadeOut, 0f, 1f);

            if (Main.dedServ || Projectile.Opacity < 0.3f || (int)Age % DustInterval != 0) {
                return;
            }
            Vector2 dir = Dir;
            Vector2 across = Across;
            for (int k = 0; k < DustPerBurst; k++) {
                int i = Main.rand.Next(Count);
                if (InGap(i)) {
                    continue;
                }
                Vector2 pos = Projectile.Center + across * Offset(i) - dir * 30f;
                if (!InView(pos)) {
                    continue;
                }
                Dust d = Dust.NewDustPerfect(pos + Main.rand.NextVector2Circular(12f, 12f), DustID.Sand, -dir * Main.rand.NextFloat(1f, 3f), 0, default, Main.rand.NextFloat(0.9f, 1.3f));
                d.noGravity = true;
            }
        }

        private static bool InView(Vector2 world) {
            Vector2 s = world - Main.screenPosition;
            return s.X > -200f && s.X < Main.screenWidth + 200f && s.Y > -200f && s.Y < Main.screenHeight + 200f;
        }

        public override bool? CanDamage() => Projectile.Opacity > 0.7f ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            Vector2 dir = Dir;
            Vector2 across = Across;
            float bandLength = SandseaDirector.SharkBandHalfLength;
            float bandWidth = SandseaDirector.SharkBandHalfWidth * 2f;
            for (int i = 0; i < Count; i++) {
                if (InGap(i)) {
                    continue;
                }
                Vector2 c = Projectile.Center + across * Offset(i);
                float point = 0f;
                if (Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), c - dir * bandLength, c + dir * bandLength, bandWidth, ref point)) {
                    lastHitVariant = Variant(i);
                    return true;
                }
            }
            return false;
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo info) => SandseaSharkBase.ApplyVariantDebuff(target, lastHitVariant);

        public override bool PreDraw(ref Color lightColor) {
            float opacity = Projectile.Opacity;
            if (opacity <= 0.01f) {
                return false;
            }
            Vector2 dir = Dir;
            Vector2 across = Across;
            float facing = Projectile.rotation;
            float scale = SandseaDirector.WallSharkScale;
            for (int i = 0; i < Count; i++) {
                if (InGap(i)) {
                    continue;
                }
                float wobble = MathF.Sin(Age * 0.12f + i * 0.7f) * WobbleDepth;
                Vector2 pos = Projectile.Center + across * Offset(i) + dir * (Stagger(i) + wobble);
                if (!InView(pos)) {
                    continue;
                }
                Point tile = pos.ToTileCoordinates();
                Color light = Color.Lerp(Lighting.GetColor(tile.X, tile.Y), Color.White, LightKeep) * opacity;
                float sway = MathF.Sin(Age * SandseaSharkBase.SwayRate + i * 1.3f) * SandseaSharkBase.SwayAngle;
                int variant = Variant(i);
                for (int k = AfterimageCount; k >= 1; k--) {
                    float fade = 1f - (k - 1f) / AfterimageCount;
                    SandseaSharkBase.DrawSharkSprite(variant, pos - dir * (AfterimageGap * k), facing, scale * (1f - AfterimageShrink * k), light * (AfterimageAlpha * fade * fade), i);
                }
                SandseaSharkBase.DrawSharkSprite(variant, pos, facing + sway, scale, light, i);
            }
            return false;
        }
    }
}
