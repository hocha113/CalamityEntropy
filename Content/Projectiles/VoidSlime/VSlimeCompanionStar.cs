using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ID;
using VoidSlimeNPC = CalamityEntropy.Content.NPCs.VoidSlime.VoidSlime;

namespace CalamityEntropy.Content.Projectiles.VoidSlime
{
    /// <summary>
    /// 三体运动的伴星:ai[0] 星号(1 或 2),ai[1] 本体下标,ai[2] 轨迹种子
    /// 位置 = 本体位置 - 本体在表里的偏移 + 自己在表里的偏移,表按本体状态的 Timer 查,各端一致;本体离开三体运动就收回消失
    /// 本体走 VDPlasmaOrb 画,自己也一样;身后一条金色光带由 VSlimeRenderer 合批;伤害 200 / 400 / 600
    /// </summary>
    public class VSlimeCompanionStar : VSlimeBatchedProjectile
    {
        private const int TrailLength = 14;
        private const int FadeOut = 12;

        public override string Texture => CEUtils.WhiteTexPath;
        public override int DefaultTimeLeft => VSlimeThreeBody.Frames + FadeOut;

        private int Body => Math.Clamp((int)Projectile.ai[0], 1, 2);
        private float Heat => Body == 1 ? 0.35f : 0.8f;
        private float fade = 1f;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 0;
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1200;
        }

        public override void SetExtraDefaults() {
            Projectile.width = 80;
            Projectile.height = 80;
        }

        public override bool ShouldUpdatePosition() => false;

        public override void AI() {
            var boss = OwnerBoss(Projectile.ai[1]);
            if (boss == null || boss.CurrentStateIndex != VSlimeStateIndex.ThreeBody) {
                fade -= 1f / FadeOut;
                if (fade <= 0f) {
                    Projectile.Kill();
                }
                return;
            }
            int seed = (int)Projectile.ai[2];
            int t = boss.StateTimer;
            Vector2 com = boss.NPC.Center - VSlimeThreeBody.Offset(seed, t, 0);
            Vector2 pos = com + VSlimeThreeBody.Offset(seed, t, Body);
            Projectile.velocity = pos - Projectile.Center;
            Projectile.Center = pos;
            Lighting.AddLight(Projectile.Center, 0.9f, 0.75f, 0.4f);
        }

        /// <summary>分出来的前 TriMorph 帧还在本体里,没有判定</summary>
        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            var boss = OwnerBoss(Projectile.ai[1]);
            if (boss == null || boss.StateTimer < VSlimeDirector.TriMorph || fade < 0.9f) {
                return false;
            }
            return CircleHits(Projectile.Center, VSlimeDirector.TriStarHitRadius, targetHitbox);
        }

        internal override void AddTrail() {
            if (VSlimeTrail.Gather(Projectile, TrailLength + 1) < 2) {
                return;
            }
            VSlimeTrail.AddLerp(VSlimeDirector.TriStarRadius * 0.55f, new Color(255, 236, 170), new Color(200, 90, 20), 0.75f * fade);
        }

        /// <summary>等离子球着色器每颗要单独设参数,不进合批,在弹幕自己的批次里画</summary>
        public override bool PreDraw(ref Color lightColor) {
            var boss = OwnerBoss(Projectile.ai[1]);
            float grow = boss == null ? 1f : VSlimeDirector.EaseOut(VSlimeDirector.Progress(boss.StateTimer, 0, VSlimeDirector.TriMorph));
            float radius = VSlimeDirector.TriStarRadius * Math.Max(0.15f, grow);
            VoidSlimeNPC.DrawStarBody(Projectile.Center, radius, Heat, fade, (int)Main.GameUpdateCount + Body * 97);
            return false;
        }
    }

    /// <summary>
    /// 金色暗离子球:金环裹着暗芯,外面一圈转动的日珥,模样取自沙海征服者的禁戒能量球;出手后微微加速
    /// 伤害 132 / 264 / 396,由 VSlimeRenderer 合批画
    /// </summary>
    public class VSlimeIonOrb : VSlimeBatchedProjectile
    {
        private const int TrailLength = 8;
        private const float HitRadius = 12f;
        private const float MaxSpeed = 12f;

        public override string Texture => "CalamityEntropy/Content/Projectiles/VoidSlime/VSlimeIonOrb";
        public override int DefaultTimeLeft => 240;

        private static Texture2D flare;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetExtraDefaults() {
            Projectile.width = 24;
            Projectile.height = 24;
        }

        public override void AI() {
            if (Projectile.velocity.LengthSquared() < MaxSpeed * MaxSpeed) {
                Projectile.velocity *= 1.012f;
            }
            Projectile.rotation += 0.12f;
            Projectile.localAI[0]++;
            Lighting.AddLight(Projectile.Center, 0.8f, 0.5f, 0.15f);
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => CircleHits(Projectile.Center, HitRadius, targetHitbox);

        private float Appear => GodDraw.Span(Projectile.localAI[0], 0f, 6f) * GodDraw.Span(Projectile.timeLeft, 0f, 12f);

        internal override void AddTrail() {
            if (VSlimeTrail.Gather(Projectile, TrailLength + 1) < 2) {
                return;
            }
            VSlimeTrail.AddLerp(10f, new Color(255, 170, 70), new Color(150, 60, 10), 0.8f * Appear);
        }

        internal override void DrawLight(SpriteBatch sb) {
            flare ??= Terraria.ModLoader.ModContent.Request<Texture2D>("CalamityEntropy/Content/Projectiles/VoidSlime/VSlimeIonOrb_Flare", ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
            float a = Appear;
            Vector2 pos = Projectile.Center - Main.screenPosition;
            Texture2D glow = GodDraw.Glow;
            sb.Draw(glow, pos, null, GodDraw.Add(new Color(255, 150, 60), 0.45f * a), 0f, glow.Size() / 2f, 0.3f, SpriteEffects.None, 0f);
            sb.Draw(flare, pos, null, GodDraw.Add(Color.White, 0.9f * a), -Projectile.rotation, flare.Size() / 2f, 1.25f, SpriteEffects.None, 0f);
        }

        /// <summary>金环暗芯的本体,真 alpha 贴图,夜空和白雾上都托得出轮廓</summary>
        internal override void DrawSolid(SpriteBatch sb) {
            Texture2D tex = Terraria.GameContent.TextureAssets.Projectile[Type].Value;
            sb.Draw(tex, Projectile.Center - Main.screenPosition, null, Color.White * Appear, Projectile.rotation * 0.5f, tex.Size() / 2f, 1.25f, SpriteEffects.None, 0f);
        }
    }
}
