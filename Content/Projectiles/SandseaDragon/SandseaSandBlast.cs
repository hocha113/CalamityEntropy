using CalamityEntropy.Content.NPCs.SandseaDragon;
using CalamityEntropy.Content.NPCs.SandseaDragon.Core;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;

namespace CalamityEntropy.Content.Projectiles.SandseaDragon
{
    /// <summary>
    /// 禁戒旋风相撞时放出的沙弹:和玩家差不多大的沙团,匀速直飞并自转,出生 6 帧后碰到物块消散
    /// 圆形判定;初速只在生成包里同步一次,之后的轨迹各端自算
    /// </summary>
    public class SandseaSandBlast : SandseaHostileProjectile
    {
        public override int DefaultTimeLeft => SandseaDirector.SandBlastLife;

        /// <summary>出生后这么多帧内不认物块,合拢点常在坡上</summary>
        private const int TileGrace = 6;
        private const float SpinRate = 0.12f;

        private ref float Age => ref Projectile.localAI[0];

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = 6;
            ProjectileID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetExtraDefaults() {
            int size = (int)(SandseaDirector.SandBlastRadius * 2f);
            Projectile.width = size;
            Projectile.height = size;
        }

        public override void AI() {
            Age++;
            Projectile.rotation += SpinRate * (Projectile.velocity.X >= 0f ? 1f : -1f);
            if (!Main.dedServ && Main.rand.NextBool(3)) {
                Dust d = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(14f, 14f), DustID.Sand, -Projectile.velocity * 0.2f, 0, default, Main.rand.NextFloat(0.9f, 1.4f));
                d.noGravity = true;
            }
            //与原版的物块碰撞一样各端自己判,物块数据各端一致
            if (Age > TileGrace && Collision.SolidCollision(Projectile.position, Projectile.width, Projectile.height)) {
                Projectile.Kill();
            }
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => CircleHits(Projectile.Center, SandseaDirector.SandBlastRadius, targetHitbox);

        public override void OnKill(int timeLeft) {
            if (Main.dedServ) {
                return;
            }
            for (int i = 0; i < 10; i++) {
                Dust d = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(12f, 12f), DustID.Sand, Main.rand.NextVector2Circular(3f, 3f), 0, default, Main.rand.NextFloat(1f, 1.6f));
                d.noGravity = false;
            }
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Vector2 origin = tex.Size() / 2f;
            float scale = SandseaDirector.SandBlastScale;
            //出生淡入,寿命将尽淡出;弹体不吃环境光,暗处也要看得清
            float fade = MathHelper.Clamp(Age / 6f, 0f, 1f) * MathHelper.Clamp(Projectile.timeLeft / 20f, 0f, 1f);
            Color body = Color.Lerp(lightColor, Color.White, 0.7f) * fade;

            for (int i = Projectile.oldPos.Length - 1; i >= 1; i--) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    continue;
                }
                float k = 1f - i / (float)Projectile.oldPos.Length;
                Vector2 pos = Projectile.oldPos[i] + Projectile.Size / 2f - Main.screenPosition;
                Main.EntitySpriteDraw(tex, pos, null, body * (0.35f * k), Projectile.rotation - i * SpinRate, origin, scale * (0.55f + 0.45f * k), SpriteEffects.None, 0);
            }

            Texture2D glow = CEUtils.getExtraTex("Glow");
            Color halo = SandseaVfx.Sand * (0.3f * fade);
            halo.A = 0;
            Main.EntitySpriteDraw(glow, Projectile.Center - Main.screenPosition, null, halo, 0f, glow.Size() / 2f, 0.2f * scale, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, null, body, Projectile.rotation, origin, scale, SpriteEffects.None, 0);
            return false;
        }
    }
}
