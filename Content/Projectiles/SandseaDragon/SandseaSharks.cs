using CalamityEntropy.Content.NPCs.SandseaDragon;
using CalamityEntropy.Content.NPCs.SandseaDragon.Core;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;

namespace CalamityEntropy.Content.Projectiles.SandseaDragon
{
    /// <summary>
    /// 沙鲨射弹的共用部分:弹体直接画原版四种沙鲨的贴图,种类 0 沙鲨 1 噬骨 2 戮血 3 水晶,后三种命中各带一种减益
    /// 原版沙鲨贴图头朝左,rotation 存的是朝向角,朝右时水平翻转,背鳍始终朝上
    /// 能穿墙;localAI[0] 存活帧,localAI[1] 首帧标记
    /// </summary>
    public abstract class SandseaSharkBase : SandseaHostileProjectile
    {
        public override string Texture => "Terraria/Images/NPC_" + NPCID.SandShark;

        /// <summary>空中的鲨鱼在任何光照下都要看得清,环境光只取一半</summary>
        private const float LightKeep = 0.5f;
        /// <summary>游动时身体左右摆的幅度与角速度,直线飞行也不是一张平移的贴图</summary>
        public const float SwayAngle = 0.08f;
        public const float SwayRate = 0.32f;

        protected virtual int VariantIndex => (int)Projectile.ai[0] & 3;

        protected float Age => Projectile.localAI[0];

        public static int NpcTypeOf(int variant) => variant switch {
            1 => NPCID.SandsharkCorrupt,
            2 => NPCID.SandsharkCrimson,
            3 => NPCID.SandsharkHallow,
            _ => NPCID.SandShark,
        };

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = 6;
            ProjectileID.Sets.TrailingMode[Type] = 2;
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = 600;
        }

        public override void SetExtraDefaults() {
            Projectile.width = 28;
            Projectile.height = 28;
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo info) => ApplyVariantDebuff(target, VariantIndex);

        /// <summary>环境变体的命中减益,时长不随难度变</summary>
        public static void ApplyVariantDebuff(Player target, int variant) {
            switch (variant) {
                case 1:
                    target.AddDebuffFixed(BuffID.CursedInferno, SandseaDirector.SharkCursedFrames);
                    break;
                case 2:
                    target.AddDebuffFixed(BuffID.Ichor, SandseaDirector.SharkIchorFrames);
                    break;
                case 3:
                    target.AddDebuffFixed(BuffID.Slow, SandseaDirector.SharkSlowFrames);
                    break;
            }
        }

        /// <summary>判定是沿朝向的一条带,比贴图窄一圈</summary>
        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            Vector2 dir = Projectile.rotation.ToRotationVector2();
            float point = 0f;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center - dir * SandseaDirector.SharkBandHalfLength,
                Projectile.Center + dir * SandseaDirector.SharkBandHalfLength, SandseaDirector.SharkBandHalfWidth * 2f, ref point);
        }

        public override void OnKill(int timeLeft) {
            if (Main.dedServ || Projectile.Opacity < 0.3f) {
                return;
            }
            for (int i = 0; i < 8; i++) {
                Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(30f, 10f), DustID.Sand, Main.rand.NextVector2Circular(3f, 3f), 0, default, 1.2f);
            }
        }

        /// <summary>残影与弹体同一张图</summary>
        protected void DrawShark(Color lightColor, bool trail) {
            float opacity = Projectile.Opacity;
            if (opacity <= 0.01f) {
                return;
            }
            Color color = Color.Lerp(lightColor, Color.White, LightKeep) * opacity;
            float sway = MathF.Sin(Age * SwayRate + Projectile.whoAmI) * SwayAngle;
            if (trail) {
                for (int i = Projectile.oldPos.Length - 1; i > 0; i--) {
                    if (Projectile.oldPos[i] == Vector2.Zero) {
                        continue;
                    }
                    float t = 1f - i / (float)Projectile.oldPos.Length;
                    DrawSharkSprite(VariantIndex, Projectile.oldPos[i] + Projectile.Size / 2f, Projectile.oldRot[i], Projectile.scale * (0.8f + 0.2f * t), color * (0.35f * t), Projectile.whoAmI);
                }
            }
            DrawSharkSprite(VariantIndex, Projectile.Center, Projectile.rotation + sway, Projectile.scale, color, Projectile.whoAmI);
        }

        /// <summary>按朝向角画一只沙鲨,朝右时翻转,背鳍始终朝上;frameSeed 错开各只的游动帧</summary>
        public static void DrawSharkSprite(int variant, Vector2 worldPos, float facing, float scale, Color color, int frameSeed) {
            int npcType = NpcTypeOf(variant);
            Main.instance.LoadNPC(npcType);
            Texture2D tex = TextureAssets.Npc[npcType].Value;
            int frames = Math.Max(1, Main.npcFrameCount[npcType]);
            int frameHeight = tex.Height / frames;
            int frame = (int)((Main.GameUpdateCount / 6 + (uint)frameSeed) % (uint)frames);
            Rectangle source = new Rectangle(0, frame * frameHeight, tex.Width, frameHeight);
            bool right = MathF.Cos(facing) > 0f;
            SpriteEffects effects = right ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            float rotation = right ? facing : facing + MathHelper.Pi;
            Main.EntitySpriteDraw(tex, worldPos - Main.screenPosition, source, color, rotation, source.Size() / 2f, scale, effects, 0);
        }
    }

    /// <summary>
    /// 二阶段末冲的随行沙鲨:锁向拍起贴在本体上下的队形位上,与本体排成 > 形一同冲刺,本体收速后沿原航向自己飞出场外
    /// ai[0] 种类,ai[1] 本体下标,ai[2] 带符号的队形位;贴位期间位置由各端按本体的声明重算,不过线
    /// 本体起冲之前没有判定
    /// </summary>
    public class SandseaEscortShark : SandseaSharkBase
    {
        /// <summary>客户端的本体计时可能落后一两帧,出生后的前 12 帧不认松开</summary>
        private const int HoldGrace = 12;
        /// <summary>本体速度超过它就算在冲刺</summary>
        private const float DashingSpeed = 12f;

        /// <summary>已经松开队形位,各端自己判定</summary>
        private bool released;
        private bool dashing;

        public override bool ShouldUpdatePosition() => released;

        public override bool? CanDamage() => (released || dashing) && Projectile.Opacity > 0.7f ? null : false;

        public override void AI() {
            if (Projectile.localAI[1] == 0f) {
                Projectile.localAI[1] = 1f;
                Projectile.timeLeft = SandseaDirector.DashWindup + SandseaDirector.DashFly + SandseaDirector.EscortExitFrames + 30;
            }
            Projectile.localAI[0]++;
            SandseaDragonHead head = OwnerHead(Projectile.ai[1]);
            float fade = MathHelper.Clamp(Projectile.timeLeft / 20f, 0f, 1f);

            if (!released && head != null && (head.Context.EscortHold || Age < HoldGrace)) {
                Vector2 dir = head.Context.LockedAngle.ToRotationVector2();
                int slot = (int)Projectile.ai[2];
                int rank = Math.Abs(slot);
                Vector2 offset = -dir * (rank * SandseaDirector.EscortSpacingBack) + new Vector2(0f, Math.Sign(slot) * rank * SandseaDirector.EscortSpacingY);
                Projectile.Center = head.NPC.Center + offset;
                Projectile.velocity = Vector2.Zero;
                Projectile.rotation = dir.ToRotation();
                Projectile.Opacity = MathHelper.Clamp(Age / 12f, 0f, 1f) * fade;
                dashing = head.NPC.velocity.Length() > DashingSpeed;
                return;
            }

            if (!released) {
                released = true;
                dashing = false;
                Projectile.velocity = Projectile.rotation.ToRotationVector2() * SandseaDirector.DashSpeed;
                Projectile.timeLeft = Math.Min(Projectile.timeLeft, SandseaDirector.EscortExitFrames);
            }
            Projectile.Opacity = MathHelper.Clamp(Projectile.Opacity + 0.1f, 0f, fade);
        }

        public override bool PreDraw(ref Color lightColor) {
            DrawShark(lightColor, released || dashing);
            return false;
        }
    }

    /// <summary>三阶段龙卷风喷出的沙鲨:出生即锁向,匀速直飞不追踪,身体左右摆动;ai[0] 种类</summary>
    public class SandseaTornadoShark : SandseaSharkBase
    {
        private const int FadeIn = 12;
        private const int FadeOut = 20;

        public override int DefaultTimeLeft => SandseaDirector.TornadoSharkLife;

        public override bool? CanDamage() => Projectile.Opacity > 0.7f ? null : false;

        public override void AI() {
            if (Projectile.localAI[1] == 0f) {
                Projectile.localAI[1] = 1f;
                Projectile.timeLeft = SandseaDirector.TornadoSharkLife;
            }
            Projectile.localAI[0]++;
            Projectile.rotation = Projectile.velocity.ToRotation();
            Projectile.Opacity = MathHelper.Clamp(Age / FadeIn, 0f, 1f) * MathHelper.Clamp(Projectile.timeLeft / (float)FadeOut, 0f, 1f);
            if (!Main.dedServ && Main.rand.NextBool(4)) {
                Dust d = Dust.NewDustPerfect(Projectile.Center - Projectile.velocity * 2f + Main.rand.NextVector2Circular(14f, 14f), DustID.Sand,
                    -Projectile.velocity * 0.15f, 0, default, Main.rand.NextFloat(0.8f, 1.2f));
                d.noGravity = true;
            }
        }

        public override bool PreDraw(ref Color lightColor) {
            DrawShark(lightColor, true);
            return false;
        }
    }
}
