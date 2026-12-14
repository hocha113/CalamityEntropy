using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.Requiem
{
    /// <summary>
    /// 龙息附魔子弹:炽焰弹头拖一条橙红火舌,弹头上一枚旋转的十字星火,沿途掉火星;命中造成面板伤害,再由使用者那端引发 200% 的龙息爆炸
    /// 撞墙也炸,只放画面不判伤
    /// </summary>
    public class RequiemDragonRound : ModProjectile
    {
        public const int HitboxSize = 10;
        public const int ExtraUpdates = 2;
        public const int LifeUpdates = 180;
        public const int TrailLength = 14;
        public const float BlastMult = 1f; //龙息爆炸倍率减半与龙息弹一致
        private static readonly Color Flame = new(255, 120, 30);
        private static readonly Color FlameDeep = new(200, 40, 20);
        private static readonly Color Hot = new(255, 230, 160);

        public override string Texture => CEUtils.WhiteTexPath;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetDefaults() {
            Projectile.width = HitboxSize;
            Projectile.height = HitboxSize;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.penetrate = 1;
            Projectile.extraUpdates = ExtraUpdates;
            Projectile.timeLeft = LifeUpdates;
        }

        public override void AI() {
            Projectile.rotation = Projectile.velocity.ToRotation();
            Projectile.localAI[0]++;
            Lighting.AddLight(Projectile.Center, Flame.ToVector3() * 0.7f);
            if (!Main.dedServ && Main.rand.NextBool(4)) {
                Dust d = Dust.NewDustPerfect(Projectile.Center, Main.rand.NextBool(3) ? DustID.SolarFlare : DustID.Torch, -Projectile.velocity * 0.15f + Main.rand.NextVector2Circular(1f, 1f), 0, default, 1.2f);
                d.noGravity = true;
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            Blast(true);
        }

        public override bool OnTileCollide(Vector2 oldVelocity) {
            Collision.HitTiles(Projectile.position, oldVelocity, Projectile.width, Projectile.height);
            Blast(false);
            return true;
        }

        /// <summary>只在使用者那端生成爆炸;撞墙的爆炸伤害为 0,只播画面</summary>
        private void Blast(bool damaging) {
            if (Projectile.owner != Main.myPlayer) {
                return;
            }
            int damage = damaging ? (int)(Projectile.damage * BlastMult) : 0;
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero, ModContent.ProjectileType<RequiemDragonBlast>(), damage, Projectile.knockBack, Projectile.owner, damaging ? 1f : 0f);
        }

        public override bool PreDraw(ref Color lightColor) {
            int n = 0;
            Vector2[] pts = points;
            pts[n++] = Projectile.Center;
            for (int i = 0; i < Projectile.oldPos.Length && n < pts.Length; i++) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    break;
                }
                pts[n++] = Projectile.oldPos[i] + Projectile.Size / 2f;
            }
            GodDraw.BeginAdditive();
            if (n >= 3) {
                ArraySegment<Vector2> seg = new ArraySegment<Vector2>(pts, 0, n);
                GodDraw.Strip(GodDraw.FireStreak, seg, t => 9f * (1f - t * 0.8f), t => GodDraw.Add(Color.Lerp(Flame, FlameDeep, t), 0.9f * (1f - t)));
                GodDraw.Strip(GodDraw.SoftLine, seg, t => 3f * (1f - t), t => GodDraw.Add(Hot, 0.9f * (1f - t)));
            }
            float spin = Projectile.localAI[0] * 0.15f;
            GodDraw.Centered(GodDraw.Glow, Projectile.Center, GodDraw.Add(Flame, 0.7f), 0f, 0.22f);
            GodDraw.Centered(GodDraw.ThinStar, Projectile.Center, GodDraw.Add(Hot, 1f), spin, new Vector2(0.18f, 0.3f));
            GodDraw.Centered(GodDraw.ThinStar, Projectile.Center, GodDraw.Add(Flame, 0.8f), spin + MathHelper.PiOver2, new Vector2(0.14f, 0.22f));
            GodDraw.End();
            return false;
        }

        private static readonly Vector2[] points = new Vector2[TrailLength + 1];
    }
}
