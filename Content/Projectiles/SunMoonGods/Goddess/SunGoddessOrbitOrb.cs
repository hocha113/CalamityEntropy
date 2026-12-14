using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess;
using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Projectiles.SunMoonGods.Goddess
{
    /// <summary>
    /// 烈日裁决的公转火球:从光束里涌出,绕光束做三维椭圆公转,X = 光束 X + R·cos θ,纵深 Z = sin θ,屏幕 Y 再随 Z 略微起伏
    /// Z ≤ 0 在背面:缩小压暗,画在物块与 NPC 后面,不判定;Z > 0 转到镜头这一侧:放大高亮,拖金芒,画在玩家前面,判定
    /// ai[0] 初始相位,ai[1] 公转半径,ai[2] 存活帧数;出生点就是公转圆心所在的高度,出生那帧记下
    /// </summary>
    public class SunGoddessOrbitOrb : GodHostileProjectile
    {
        public override string Texture => "CalamityEntropy/Assets/Extra/Glow";
        public override GodKind Kind => GodKind.Sun;
        public override int DefaultTimeLeft => SunDirector.JudgmentBeamFrames + SunDirector.JudgmentEndFrames;

        private const int FadeFrames = 15;
        private const int TrailLength = 10;

        private Vector2 orbitCenter;
        private bool initialized;

        private float Age => Projectile.localAI[0];
        private float Depth => MathF.Sin(Projectile.ai[0] + SunDirector.JudgmentOrbOmega * Age);

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 0;
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = 400;
        }

        public override void SetExtraDefaults() {
            Projectile.width = 36;
            Projectile.height = 36;
            Projectile.hide = true;
        }

        public override bool ShouldUpdatePosition() => false;

        public override void AI() {
            if (!initialized) {
                initialized = true;
                orbitCenter = Projectile.Center;
            }
            int boss = NPC.FindFirstNPC(ModContent.NPCType<SunGoddess>());
            if (boss < 0 || Age >= Projectile.ai[2]) {
                Projectile.Kill();
                return;
            }
            Projectile.localAI[0]++;
            orbitCenter.X = Main.npc[boss].Center.X;
            float theta = Projectile.ai[0] + SunDirector.JudgmentOrbOmega * Age;
            float radius = Projectile.ai[1] * GodEase(Age / SunDirector.JudgmentOrbEmerge);
            float z = MathF.Sin(theta);
            Vector2 pos = orbitCenter + new Vector2(radius * MathF.Cos(theta), radius * SunDirector.JudgmentOrbTilt * z);
            Projectile.velocity = pos - Projectile.Center;
            Projectile.Center = pos;
            Projectile.rotation += 0.12f;
            float near = (z + 1f) * 0.5f;
            Lighting.AddLight(pos, 0.9f * near, 0.65f * near, 0.25f * near);
        }

        public override bool? CanDamage() => Depth > 0f && Age >= SunDirector.JudgmentOrbEmerge * 0.5f ? null : false;

        public override bool CanHitPlayer(Player target) => base.CanHitPlayer(target) && Depth > 0f;

        public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI) {
            if (Depth > 0f) {
                overPlayers.Add(index);
            }
            else {
                behindNPCsAndTiles.Add(index);
            }
        }

        public override bool PreDraw(ref Color lightColor) {
            float life = Projectile.ai[2];
            float fade = MathHelper.Clamp(Age / FadeFrames, 0f, 1f) * MathHelper.Clamp((life - Age) / FadeFrames, 0f, 1f);
            if (fade <= 0.01f) {
                return false;
            }
            float z = Depth;
            float near = (z + 1f) * 0.5f;
            float scale = MathHelper.Lerp(0.68f, 1.75f, near);
            float bright = MathHelper.Lerp(0.3f, 1f, near) * fade;
            if (z > 0f) {
                //转到正面才拖金芒
                Vector2 half = Projectile.Size / 2f;
                Vector2 prev = Projectile.Center;
                for (int i = 1; i < Projectile.oldPos.Length; i++) {
                    Vector2 old = Projectile.oldPos[i];
                    if (old == Vector2.Zero) {
                        break;
                    }
                    Vector2 point = old + half;
                    float t = i / (float)Projectile.oldPos.Length;
                    SunGoddessFx.Segment(SunGoddessFx.Streak, prev, point, 9f * scale * (1f - t), SunGoddessFx.Glow(SunGoddessFx.Gold, 0.7f * bright * (1f - t)));
                    prev = point;
                }
            }
            SunGoddessSolarOrb.DrawBody(Projectile.Center, scale, bright, Projectile.rotation, Projectile.whoAmI);
            return false;
        }

        private static float GodEase(float t) {
            t = MathHelper.Clamp(t, 0f, 1f);
            return 1f - (1f - t) * (1f - t);
        }
    }
}
