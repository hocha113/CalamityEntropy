using CalamityEntropy.Content.Items.Armor.Sunblaze;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Projectiles.VoidSlime
{
    /// <summary>
    /// 彗星史莱姆的白色圣剑:借原版裂天剑弹幕的贴图(14 把剑横排,每格 38x38,剑尖朝右上),原版是青色加色,这里画成白色实体加一层淡蓝残影
    /// 匀速直线飞,碰到物块碎开;剑型按 identity 取,各端一致;命中给 3 秒烈阳灼烧,不随难度变;伤害 130 / 260 / 390
    /// </summary>
    public class CometSlimeSword : ModProjectile
    {
        private const int Frames = 14;
        private const int FrameSize = 38;
        private const int TrailLength = 5;
        private const int BurnFrames = 180;

        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.SkyFracture;

        private float Age => Projectile.localAI[0];

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 2;
        }

        public override void SetDefaults() {
            Projectile.width = 14;
            Projectile.height = 14;
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.penetrate = -1;
            Projectile.tileCollide = true;
            Projectile.ignoreWater = true;
            Projectile.aiStyle = -1;
            Projectile.timeLeft = 300;
        }

        public override void AI() {
            if (Projectile.localAI[0] == 0f) {
                SoundEngine.PlaySound(SoundID.Item9 with { Volume = 0.55f, Pitch = 0.2f, MaxInstances = 3 }, Projectile.Center);
                for (int i = 0; i < 6; i++) {
                    Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.GemDiamond, Main.rand.NextVector2Circular(2f, 2f), 0, default, 1.1f);
                    d.noGravity = true;
                }
            }
            Projectile.localAI[0]++;
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver4;
            Lighting.AddLight(Projectile.Center, 0.45f, 0.55f, 0.75f);
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo info) {
            target.AddDebuffFixed(ModContent.BuffType<SunblazeBurn>(), BurnFrames);
        }

        public override void OnKill(int timeLeft) {
            SoundEngine.PlaySound(SoundID.Item10 with { Volume = 0.5f, MaxInstances = 3 }, Projectile.Center);
            for (int i = 0; i < 8; i++) {
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.GemDiamond, Main.rand.NextVector2Circular(3f, 3f) - Projectile.velocity * 0.2f, 0, default, 1.3f);
                d.noGravity = true;
            }
        }

        /// <summary>淡蓝加色残影与柔光垫底,白色实体在最上面,亮背景上靠剑身自带的深色描边站得住</summary>
        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Rectangle frame = new Rectangle(FrameSize * (Projectile.identity % Frames), 0, FrameSize, FrameSize);
            Vector2 origin = frame.Size() / 2f;
            float appear = GodDraw.Span(Age, 0f, 5f);
            GodDraw.BeginAdditive();
            for (int i = Projectile.oldPos.Length - 1; i > 0; i--) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    continue;
                }
                float t = 1f - i / (float)Projectile.oldPos.Length;
                Main.spriteBatch.Draw(tex, Projectile.oldPos[i] + Projectile.Size / 2f - Main.screenPosition, frame, GodDraw.Add(new Color(150, 200, 255), 0.5f * t * appear),
                    Projectile.oldRot[i], origin, Projectile.scale * (0.8f + 0.2f * t), SpriteEffects.None, 0f);
            }
            GodDraw.Centered(GodDraw.Glow, Projectile.Center, GodDraw.Add(new Color(170, 210, 255), 0.45f * appear), 0f, 0.22f);
            GodDraw.End();
            Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, frame, Color.White * appear, Projectile.rotation, origin, Projectile.scale * 1.1f, SpriteEffects.None, 0);
            return false;
        }
    }
}
