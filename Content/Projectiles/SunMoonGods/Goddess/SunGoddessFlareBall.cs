using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess;
using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;

namespace CalamityEntropy.Content.Projectiles.SunMoonGods.Goddess
{
    /// <summary>
    /// 耀斑火球:复刻原版日耀柱喷射的耀斑火球(NPCID.SolarGoop)观感与火焰尾迹,做成不可被玩家击破的敌对弹幕
    /// 继承 GodHostileProjectile 自动享 0.4s 生成宽限与 1.5s 烈阳灼烧;localAI[0] 存活帧
    /// </summary>
    public class SunGoddessFlareBall : GodHostileProjectile
    {
        public override string Texture => "Terraria/Images/NPC_" + NPCID.SolarGoop;
        public override GodKind Kind => GodKind.Sun;
        public override int DefaultTimeLeft => SunDirector.FlareLife;

        private const int FadeInFrames = 6;
        private const int TrailLength = 20;

        private float Age => Projectile.localAI[0];

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 2;
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = 600;
        }

        public override void SetExtraDefaults() {
            Projectile.width = 26;
            Projectile.height = 26;
        }

        public override void AI() {
            Projectile.localAI[0]++;
            Projectile.velocity.Y = Math.Min(Projectile.velocity.Y + SunDirector.FlareGravity, SunDirector.FlareMaxFall);
            Projectile.rotation = Projectile.velocity.ToRotation() - MathHelper.PiOver2;
            Lighting.AddLight(Projectile.Center, 1.15f, 0.65f, 0.25f);

            if (Main.dedServ) {
                return;
            }
            //首帧爆喷一簇日耀烈焰粒子(对齐原版NPC_519)
            if (Age == 1f) {
                for (int i = 0; i < 13; i++) {
                    int idx = Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, DustID.Torch,
                        Projectile.velocity.X * 0.5f, Projectile.velocity.Y * 0.5f, 90, default, 2.5f);
                    Dust d = Main.dust[idx];
                    d.noGravity = true;
                    d.fadeIn = 1f;
                    d.velocity *= 4f;
                    d.noLight = true;
                }
            }
            //飞行途中的炽烈火屑尾迹(对齐原版NPC_519)
            for (int i = 0; i < 3; i++) {
                if (Main.rand.Next(3) < 2) {
                    int idx = Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, DustID.Torch,
                        Projectile.velocity.X * 0.5f, Projectile.velocity.Y * 0.5f, 90, default, 2.5f);
                    Dust d = Main.dust[idx];
                    d.noGravity = true;
                    d.velocity *= 0.2f;
                    d.fadeIn = 1f;
                    if (Main.rand.NextBool(6)) {
                        d.velocity *= 30f;
                        d.noGravity = false;
                        d.noLight = true;
                    }
                    else {
                        d.velocity = Projectile.DirectionFrom(d.position) * d.velocity.Length();
                    }
                }
            }
        }

        public override bool? CanDamage() => Age >= FadeInFrames ? null : false;

        public override void OnKill(int timeLeft) {
            if (Main.dedServ) {
                return;
            }
            //消散时沿残影轨迹炸开日耀火星(对齐原版NPC_519 HitEffect)
            for (int i = 0; i < Projectile.oldPos.Length; i += 3) {
                Vector2 pos = Projectile.oldPos[i] == Vector2.Zero ? Projectile.position : Projectile.oldPos[i];
                for (int k = 0; k < 5; k++) {
                    int dustType = Utils.SelectRandom(Main.rand, DustID.Torch, DustID.IchorTorch, DustID.OrangeTorch);
                    int idx = Dust.NewDust(pos, Projectile.width, Projectile.height, dustType, 0f, -2.5f, 200);
                    Dust d = Main.dust[idx];
                    d.velocity *= 2.4f;
                    d.scale += Main.rand.NextFloat();
                }
            }
        }

        public override bool PreDraw(ref Color lightColor) {
            float fade = MathHelper.Clamp(Age / FadeInFrames, 0f, 1f) * MathHelper.Clamp(Projectile.timeLeft / 12f, 0f, 1f);
            if (fade <= 0.01f) {
                return false;
            }
            Main.instance.LoadNPC(NPCID.SolarGoop);
            Texture2D tex = TextureAssets.Npc[NPCID.SolarGoop].Value;
            Vector2 origin = tex.Size() / 2f;
            Vector2 halfSize = Projectile.Size / 2f;
            Vector2 drawPos = Projectile.Center - Main.screenPosition;
            Color bodyColor = Color.Lerp(lightColor, Color.White, 0.4f) * fade;

            Main.spriteBatch.Draw(tex, drawPos, null, bodyColor, Projectile.rotation, origin, Projectile.scale, SpriteEffects.None, 0f);

            int len = Projectile.oldPos.Length;
            float decay = 1f / len * 0.7f;
            for (int i = len - 1; i >= 0; i--) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    continue;
                }
                float progress = (len - i) / (float)len;
                Color trailColor = Color.Pink * (1f - decay * i) * fade;
                trailColor.A = (byte)(trailColor.A * (1f - progress));
                Vector2 pos = Projectile.oldPos[i] + halfSize - Main.screenPosition;
                float scale = Projectile.scale * MathHelper.Lerp(0.3f, 1.1f, progress);
                Main.spriteBatch.Draw(tex, pos, null, trailColor, Projectile.oldRot[i], origin, scale, SpriteEffects.None, 0f);
            }
            return false;
        }
    }
}
