using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.Projectiles.VoidSlime
{
    /// <summary>
    /// 金色暗离子球:金环裹着暗芯,外面一圈转动的日珥,模样取自沙海征服者的禁戒能量球;出手后微微加速
    /// 原属三体运动,现由末日恐惧从屏幕顶端之外洒落;伤害 132 / 264 / 396,由 VSlimeRenderer 合批画
    /// </summary>
    public class VSlimeIonOrb : VSlimeBatchedProjectile
    {
        private const int TrailLength = 20; //加长金色拖尾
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
            Lighting.AddLight(Projectile.Center, 1.05f, 0.78f, 0.25f);
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => CircleHits(Projectile.Center, HitRadius, targetHitbox);

        private float Appear => GodDraw.Span(Projectile.localAI[0], 0f, 6f) * GodDraw.Span(Projectile.timeLeft, 0f, 12f);

        internal override void AddTrail() {
            if (VSlimeTrail.Gather(Projectile, TrailLength + 1) < 2) {
                return;
            }
            //双层金光拖尾:宽幅金晕包裹 + 亮金白芯
            VSlimeTrail.AddLerp(18f, new Color(255, 220, 100), new Color(210, 115, 20), 0.9f * Appear);
            VSlimeTrail.AddLerp(7.5f, new Color(255, 252, 210), new Color(255, 190, 65), 0.95f * Appear);
        }

        internal override void DrawLight(SpriteBatch sb) {
            flare ??= Terraria.ModLoader.ModContent.Request<Texture2D>("CalamityEntropy/Content/Projectiles/VoidSlime/VSlimeIonOrb_Flare", ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
            float a = Appear;
            Vector2 pos = Projectile.Center - Main.screenPosition;
            Texture2D glow = GodDraw.Glow;
            Texture2D ring = GodDraw.BloomRing;
            //多层金光包裹暗芯黑洞星
            sb.Draw(glow, pos, null, GodDraw.Add(new Color(255, 195, 70), 0.7f * a), 0f, glow.Size() / 2f, 0.46f, SpriteEffects.None, 0f);
            sb.Draw(ring, pos, null, GodDraw.Add(new Color(255, 232, 130), 0.85f * a), Projectile.rotation * 0.4f, ring.Size() / 2f, GodDraw.RingScale(21f), SpriteEffects.None, 0f);
            sb.Draw(flare, pos, null, GodDraw.Add(new Color(255, 240, 170), 0.98f * a), -Projectile.rotation, flare.Size() / 2f, 1.38f, SpriteEffects.None, 0f);
            sb.Draw(glow, pos, null, GodDraw.Add(new Color(255, 250, 215), 0.5f * a), 0f, glow.Size() / 2f, 0.22f, SpriteEffects.None, 0f);
        }

        /// <summary>金环暗芯的本体,真 alpha 贴图,夜空和白雾上都托得出轮廓</summary>
        internal override void DrawSolid(SpriteBatch sb) {
            Texture2D tex = Terraria.GameContent.TextureAssets.Projectile[Type].Value;
            sb.Draw(tex, Projectile.Center - Main.screenPosition, null, Color.White * Appear, Projectile.rotation * 0.5f, tex.Size() / 2f, 1.32f, SpriteEffects.None, 0f);
        }
    }
}
