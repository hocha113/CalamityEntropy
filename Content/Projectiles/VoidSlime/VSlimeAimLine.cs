using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using VSlimeVfx = CalamityEntropy.Content.NPCs.VoidSlime.VSlimeVfx;

namespace CalamityEntropy.Content.Projectiles.VoidSlime
{
    /// <summary>
    /// 归墟第三段的紫色预警线:从漩涡指向目标玩家,一直跟着玩家转;前 30 帧亮满作预警,之后收细留着,标出连射的方向
    /// ai[0] 本体下标,ai[1] 目标玩家下标,ai[2] 存活帧数;没有判定,连射的节拍音效由它在各端放
    /// </summary>
    public class VSlimeAimLine : VSlimeBatchedProjectile
    {
        private const float Length = 2400f;
        private const float WarnHalf = 5f;
        private static readonly Color LineColor = new(190, 110, 255);

        public override string Texture => CEUtils.WhiteTexPath;

        private float Age => Projectile.localAI[0];
        private static int Warn => VSlimeDirector.SuckBarrageWarn;
        internal override float CullMargin => Length;

        public override void SetExtraDefaults() {
            Projectile.width = 16;
            Projectile.height = 16;
        }

        public override bool ShouldUpdatePosition() => false;

        public override void AI() {
            if (Projectile.localAI[1] == 0f) {
                Projectile.localAI[1] = 1f;
                Projectile.timeLeft = Math.Max(1, (int)Projectile.ai[2]);
            }
            Projectile.localAI[0]++;
            var boss = OwnerBoss(Projectile.ai[0]);
            if (boss == null) {
                Projectile.Kill();
                return;
            }
            Projectile.Center = boss.NPC.Center;
            Player target = Main.player[Math.Clamp((int)Projectile.ai[1], 0, Main.maxPlayers - 1)];
            if (target.active && !target.dead) {
                Projectile.rotation = (target.Center - Projectile.Center).ToRotation();
            }
            if (Main.dedServ) {
                return;
            }
            if (Age == 1) {
                VSlimeVfx.Cue("lasercharge", Projectile.Center, 1.2f, 0.6f, 2);
            }
            int since = (int)Age - Warn;
            if (since >= 0 && since % VSlimeDirector.SuckBarrageInterval == 0) {
                SoundEngine.PlaySound(SoundID.Item9 with { Volume = 0.35f, Pitch = 0.5f, MaxInstances = 4 }, Projectile.Center);
            }
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => false;

        public override bool? CanDamage() => false;

        internal override void DrawLight(SpriteBatch sb) {
            float k;
            float half;
            if (Age < Warn) {
                float p = Age / Warn;
                float flicker = Age > Warn - 10 ? 0.65f + 0.35f * MathF.Sin(Age * 1.8f) : 1f;
                k = GodDraw.Span(Age, 0f, 6f) * (0.6f + 0.4f * p) * flicker;
                half = WarnHalf + 3f * p;
            }
            else {
                k = 0.35f * GodDraw.Span(Projectile.timeLeft, 0f, 10f);
                half = WarnHalf * 0.6f;
            }
            Texture2D soft = GodDraw.SoftLine;
            Vector2 dir = Projectile.rotation.ToRotationVector2();
            Vector2 start = Projectile.Center + dir * (VSlimeDirector.MaelstromRadius * 0.6f) - Main.screenPosition;
            Vector2 origin = new Vector2(0f, soft.Height / 2f);
            sb.Draw(soft, start, null, GodDraw.Add(LineColor, 0.9f * k), Projectile.rotation, origin, new Vector2(Length / soft.Width, half * 2f / soft.Height), SpriteEffects.None, 0f);
            sb.Draw(soft, start, null, GodDraw.Add(Color.White, 0.6f * k), Projectile.rotation, origin, new Vector2(Length / soft.Width, half * 0.7f / soft.Height), SpriteEffects.None, 0f);
        }
    }
}
