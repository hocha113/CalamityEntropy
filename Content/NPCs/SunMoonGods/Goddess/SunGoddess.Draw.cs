using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.GameContent;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess
{
    /// <summary>绘制层序:限制圈→预告/冲击波→后金光→日轮→残影→本体→白热/手印→前金光→死亡光柱</summary>
    public partial class SunGoddess
    {
        private const string TexDir = "CalamityEntropy/Content/NPCs/SunMoonGods/Goddess/";
        private const float HaloRadius = 84f; //px,日轮基准半径
        private const int DeathRayCount = 9;
        private const int SpinCopies = 3; //蓄势环绕残影半侧数(-3..3去0)
        private const int TrailCopies = 4; //冲刺尾随残影数
        private const int ArenaSegments = 240; //限制圈分段数
        private const int ShockSegments = 96; //冲击波分段数

        private static Texture2D ArmTex => CEUtils.RequestTex(TexDir + "SunGoddessArm");
        private static Texture2D WingTex => CEUtils.RequestTex(TexDir + "SunGoddessWing");

        private static ColoredVertex[] ringBuffer = new ColoredVertex[(ArenaSegments + 1) * 2];

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
            if (NPC.IsABestiaryIconDummy || Context == null) {
                return false;
            }
            float shown = Alpha * blinkAlpha;
            float veil = Shroud * blinkAlpha;
            float time = Main.GlobalTimeWrappedHourly;
            //按时间算绘制抖动,暂停不跳
            Vector2 shake = new Vector2(MathF.Sin(time * 97f), MathF.Cos(time * 71f)) * (5f * Context.ShakeStrength);
            Vector2 center = NPC.Center + shake;
            float rot = NPC.rotation;
            float swing = (WingPose > 0f ? WingPose * 0.75f : WingPose * 0.24f) + 0.05f * MathF.Sin(wingPhase);
            int armLeft = Math.Clamp(Context.ArmLeft, 0, SunDirector.ArmFrames - 1);
            int armRight = Math.Clamp(Context.ArmRight, 0, SunDirector.ArmFrames - 1);

            if (ArenaShown > 0.01f) {
                DrawArena(time);
            }
            if (Context.JudgmentCharge > 0f) {
                DrawJudgmentTelegraph(NPC.Center, Context.JudgmentCharge, time);
            }
            if (Context.Shockwave > 0f) {
                DrawShockwave(NPC.Center, Context.Shockwave);
            }

            GodDraw.BeginAdditive();
            if (veil > 0.01f) {
                DrawShroudBack(center, veil, time);
            }
            float halo = HaloGlow * blinkAlpha;
            if (halo > 0.01f || Context.HaloPulse > 0.01f) {
                DrawHalo(center + HaloOffset.RotatedBy(rot), halo, Context.HaloPulse * blinkAlpha, time);
            }
            if (Context.DashSpin > 0.01f) {
                DrawSpinCopies(center, rot, swing, armLeft, armRight);
            }
            if (shown > 0.05f) {
                DrawAfterimages(shown, swing, armLeft, armRight);
                //翼后火光
                DrawWings(center, rot, GodDraw.Add(SunVfx.Ember, (0.2f + 0.45f * HaloGlow) * shown), swing, 1.05f);
            }
            GodDraw.End();

            float bodyAlpha = shown * (1f - 0.45f * veil);
            if (bodyAlpha > 0.01f) {
                DrawFigure(center, rot, Color.White * bodyAlpha, swing, armLeft, armRight);
            }

            bool sigils = CastLeft > 0.02f || CastRight > 0.02f;
            if (BodyGlow > 0.01f || sigils || Context.DeathRays > 0.01f || veil > 0.01f) {
                GodDraw.BeginAdditive();
                if (Context.DeathRays > 0.01f) {
                    DrawDeathRays(center, Context.DeathRays, time);
                }
                if (BodyGlow > 0.01f && shown > 0.01f) {
                    DrawFigure(center, rot, GodDraw.Add(SunVfx.Gold, BodyGlow * shown), swing, armLeft, armRight);
                    GodDraw.Centered(GodDraw.Glow, center, GodDraw.Add(SunVfx.Ember, 0.5f * BodyGlow * shown), 0f, 1.7f);
                }
                if (CastLeft > 0.02f) {
                    DrawSigil(HandWorld(center, rot, -1, armLeft), CastLeft * shown, time);
                }
                if (CastRight > 0.02f) {
                    DrawSigil(HandWorld(center, rot, 1, armRight), CastRight * shown, time + 1.7f);
                }
                if (veil > 0.01f) {
                    DrawShroudFront(center, veil, time);
                }
                GodDraw.End();
            }
            return false;
        }

        #region 本体
        /// <summary>翼根相对身体中心偏移</summary>
        private static Vector2 WingRoot(Texture2D wing) => SunDirector.WingOffset + SunDirector.WingPivot - wing.Size() / 2f;

        /// <summary>绘制双翼(swing>0收拢,<0上扬,右翼镜像)</summary>
        private void DrawWings(Vector2 center, float rot, Color color, float swing, float scale = 1f) {
            Texture2D wing = WingTex;
            Vector2 at = center - Main.screenPosition;
            Vector2 root = WingRoot(wing);
            Vector2 rootRight = new Vector2(-root.X, root.Y);
            Vector2 originRight = new Vector2(wing.Width - SunDirector.WingPivot.X, SunDirector.WingPivot.Y);
            Main.spriteBatch.Draw(wing, at + root.RotatedBy(rot), null, color, rot - swing, SunDirector.WingPivot, scale, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(wing, at + rootRight.RotatedBy(rot), null, color, rot + swing, originRight, scale, SpriteEffects.FlipHorizontally, 0f);
        }

        private void DrawFigure(Vector2 center, float rot, Color color, float swing, int armLeft, int armRight) {
            DrawWings(center, rot, color, swing);
            Texture2D body = TextureAssets.Npc[Type].Value;
            Main.spriteBatch.Draw(body, center - Main.screenPosition, null, color, rot, body.Size() / 2f, 1f, SpriteEffects.None, 0f);
            //帧5手臂横过身前,压在另一只手上
            if (armLeft == 5) {
                DrawArm(center, rot, color, armRight, true);
                DrawArm(center, rot, color, armLeft, false);
            }
            else {
                DrawArm(center, rot, color, armLeft, false);
                DrawArm(center, rot, color, armRight, true);
            }
        }

        private static void DrawArm(Vector2 center, float rot, Color color, int frame, bool right) {
            Texture2D arm = ArmTex;
            Rectangle source = arm.Frame(1, SunDirector.ArmFrames, 0, frame);
            Vector2 offset = new Vector2(right ? -SunDirector.ArmOffset.X : SunDirector.ArmOffset.X, SunDirector.ArmOffset.Y);
            Main.spriteBatch.Draw(arm, center - Main.screenPosition + offset.RotatedBy(rot), source, color, rot, source.Size() / 2f, 1f,
                right ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
        }

        /// <summary>高速残影(速度达阈值才绘,越旧越淡)</summary>
        private void DrawAfterimages(float shown, float swing, int armLeft, int armRight) {
            float speed = NPC.velocity.Length();
            float strength = GodDraw.Span(speed, 14f, 34f) * shown;
            if (strength <= 0.01f) {
                return;
            }
            for (int i = NPC.oldPos.Length - 1; i >= 1; i--) {
                if (NPC.oldPos[i] == Vector2.Zero) {
                    continue;
                }
                float fade = 1f - i / (float)NPC.oldPos.Length;
                DrawFigure(NPC.oldPos[i] + NPC.Size / 2f, NPC.oldRot[i], GodDraw.Add(SunVfx.Ember, 0.55f * fade * strength), swing, armLeft, armRight);
            }
        }

        /// <summary>冲刺蓄势三维环绕残影与冲刺尾随残影</summary>
        private void DrawSpinCopies(Vector2 center, float rot, float swing, int armLeft, int armRight) {
            float spin = Context.DashSpin;
            int clock = Context.DashSpinClock;
            float copiesAlpha = Utils.GetLerpValue(0f, 30f, clock, true) * Utils.GetLerpValue(90f, 70f, clock, true);
            float clockTurn = clock / 180f * MathHelper.TwoPi;
            float t = (float)(Main.timeForVisualEffects / 60.0);
            for (int i = -SpinCopies; i <= SpinCopies; i++) {
                if (i == 0) {
                    continue;
                }
                Matrix m = Matrix.CreateRotationX((t - 0.3f + i * 0.1f) * 0.7f * MathHelper.TwoPi)
                    * Matrix.CreateRotationY((t - 0.8f + i * 0.3f) * 0.7f * MathHelper.TwoPi)
                    * Matrix.CreateRotationZ((t + i * 0.5f) * 0.1f * MathHelper.TwoPi);
                Vector3 v = Vector3.Transform(Vector3.Forward, m);
                float radius = SunDirector.DashSpinRadius + Utils.GetLerpValue(-1f, 1f, v.Z, true) * SunDirector.DashSpinDepth;
                Vector2 offset = (new Vector2(v.X, v.Y) * radius * spin).RotatedBy(clockTurn);
                float hue = (i + SpinCopies + 1f) / (SpinCopies * 2f + 1f);
                Color c = Color.Lerp(SunVfx.Gold, SunVfx.Ember, hue);
                DrawFigure(center + offset, rot, GodDraw.Add(c, 0.75f * copiesAlpha), swing, armLeft, armRight);
                GodDraw.Centered(GodDraw.Glow, center + offset, GodDraw.Add(SunVfx.Ember, 0.25f * copiesAlpha), 0f, 0.9f);
            }
            float trail = Context.DashTrail;
            if (trail > 0.01f) {
                for (int k = 1; k <= TrailCopies; k++) {
                    Vector2 behind = center - NPC.velocity * 3f * k * trail;
                    float fade = 1f - k / (TrailCopies + 1f);
                    DrawFigure(behind, rot, GodDraw.Add(SunVfx.Gold, 0.6f * fade * copiesAlpha), swing, armLeft, armRight);
                }
            }
        }
        #endregion

        #region 发光层(调用前须在加法批次里)
        /// <summary>绘制日轮与光芒(随阶段放大增多)</summary>
        private void DrawHalo(Vector2 haloCenter, float glow, float pulse, float time) {
            int phase = Phase;
            float size = 1f + 0.12f * (phase - 1) + 0.1f * pulse;
            float radius = HaloRadius * size;

            GodDraw.Centered(GodDraw.Glow, haloCenter, GodDraw.Add(SunVfx.Ember, 0.35f * glow), 0f, 2.1f * size);
            GodDraw.Centered(GodDraw.Corona, haloCenter, GodDraw.Add(SunVfx.Ember, 0.55f * glow), time * 0.25f, 0.62f * size);
            GodDraw.Centered(GodDraw.Corona, haloCenter, GodDraw.Add(SunVfx.Gold, 0.4f * glow), -time * 0.18f, 0.5f * size);
            GodDraw.Centered(GodDraw.BloomRing, haloCenter, GodDraw.Add(SunVfx.Gold, 0.3f + 0.7f * glow), 0f, GodDraw.RingScale(radius));
            GodDraw.Centered(GodDraw.BloomRing, haloCenter, GodDraw.Add(SunVfx.Ember, 0.5f * glow), 0f, GodDraw.RingScale(radius * 1.22f));

            int spokes = 8 + 4 * (phase - 1);
            float from = radius + 8f;
            for (int i = 0; i < spokes; i++) {
                bool major = i % 2 == 0;
                Vector2 dir = (time * 0.2f + MathHelper.TwoPi * i / spokes).ToRotationVector2();
                float length = (major ? 64f : 36f) * size * (0.5f + 0.5f * glow) * (1f + 0.6f * pulse);
                GodDraw.Line(haloCenter + dir * from, haloCenter + dir * (from + length), major ? 5f : 3.5f,
                    GodDraw.Add(SunVfx.Gold, 0.25f + 0.65f * glow), 0.5f);
            }
            if (pulse > 0.01f) {
                GodDraw.Centered(GodDraw.Flash, haloCenter, GodDraw.Add(SunVfx.Core, pulse), time, (0.5f + 0.7f * pulse) * size);
            }
        }

        /// <summary>三阶段金光遮蔽后层</summary>
        private static void DrawShroudBack(Vector2 center, float veil, float time) {
            GodDraw.Centered(GodDraw.Glow, center, GodDraw.Add(SunVfx.Ember, 0.45f * veil), 0f, 4.6f);
            GodDraw.Centered(GodDraw.Glow, center, GodDraw.Add(SunVfx.Gold, 0.4f * veil), 0f, 2.8f);
            GodDraw.Centered(GodDraw.Corona, center, GodDraw.Add(SunVfx.Gold, 0.55f * veil), time * 0.12f, 1.05f);
            GodDraw.Centered(GodDraw.Corona, center, GodDraw.Add(SunVfx.Ember, 0.45f * veil), -time * 0.09f, 1.3f);
            GodDraw.Centered(GodDraw.BloomRing, center, GodDraw.Add(SunVfx.Gold, 0.5f * veil), 0f, GodDraw.RingScale(190f + 10f * MathF.Sin(time * 2f)));
            GodDraw.Centered(GodDraw.BloomRing, center, GodDraw.Add(SunVfx.Ember, 0.35f * veil), 0f, GodDraw.RingScale(270f));
            for (int i = 0; i < 12; i++) {
                float angle = time * 0.15f + MathHelper.TwoPi * i / 12f;
                float length = 260f + 70f * MathF.Sin(time * 2.3f + i * 1.7f);
                Vector2 dir = angle.ToRotationVector2();
                GodDraw.Line(center + dir * 60f, center + dir * length, i % 2 == 0 ? 9f : 6f, GodDraw.Add(SunVfx.Gold, 0.35f * veil), 0.45f);
            }
        }

        /// <summary>三阶段金光遮蔽前层</summary>
        private static void DrawShroudFront(Vector2 center, float veil, float time) {
            float breathe = 1f + 0.06f * MathF.Sin(time * 3.1f);
            GodDraw.Centered(GodDraw.Glow, center, GodDraw.Add(SunVfx.Core, 0.5f * veil), 0f, 1.25f * breathe);
            GodDraw.Centered(GodDraw.Glow, center + new Vector2(0f, -30f), GodDraw.Add(SunVfx.Gold, 0.35f * veil), 0f, 1.9f * breathe);
        }

        private static Vector2 HandWorld(Vector2 center, float rot, int side, int armFrame) {
            Vector2 offset = armFrame == 4 ? SunDirector.HandRaisedOffset : SunDirector.HandCastOffset;
            return center + new Vector2(side * offset.X, offset.Y).RotatedBy(rot);
        }

        /// <summary>掌心光印</summary>
        private static void DrawSigil(Vector2 pos, float strength, float time) {
            GodDraw.Centered(GodDraw.Glow, pos, GodDraw.Add(SunVfx.Ember, 0.6f * strength), 0f, 0.45f);
            GodDraw.Centered(GodDraw.BloomRing, pos, GodDraw.Add(SunVfx.Gold, 0.8f * strength), 0f, GodDraw.RingScale(13f + 3f * MathF.Sin(time * 6f)));
            GodDraw.Centered(GodDraw.ThinStar, pos, GodDraw.Add(SunVfx.Core, strength), time * 2f, 0.32f * strength);
            GodDraw.Centered(GodDraw.ThinStar, pos, GodDraw.Add(SunVfx.Gold, 0.8f * strength), -time * 1.3f + 0.6f, 0.22f * strength);
        }

        /// <summary>死亡过场放射光柱</summary>
        private void DrawDeathRays(Vector2 center, float strength, float time) {
            for (int i = 0; i < DeathRayCount; i++) {
                float open = GodDraw.Span(strength, i / (float)DeathRayCount, i / (float)DeathRayCount + 0.25f);
                if (open <= 0f) {
                    continue;
                }
                //黄金角分布光柱方位
                float angle = NPC.whoAmI + i * 2.39996f + time * (i % 2 == 0 ? 0.25f : -0.2f);
                Vector2 dir = angle.ToRotationVector2();
                float length = (520f + 60f * (i % 4)) * open;
                float half = (10f + 3f * (i % 3)) * open;
                GodDraw.Line(center, center + dir * length, half * 2.2f, GodDraw.Add(SunVfx.Ember, 0.45f * open), 0.3f);
                GodDraw.Line(center, center + dir * length, half, GodDraw.Add(SunVfx.Gold, 0.9f * open), 0.3f);
                GodDraw.Line(center, center + dir * length, half * 0.35f, GodDraw.Add(SunVfx.Core, open), 0.3f);
            }
        }
        #endregion

        #region 招式预告与冲击波
        /// <summary>烈日裁决判定区两侧预告边线</summary>
        private static void DrawJudgmentTelegraph(Vector2 center, float p, float time) {
            float top = Main.screenPosition.Y - 100f;
            float bottom = Main.screenPosition.Y + Main.screenHeight + 100f;
            float half = SunDirector.JudgmentHitWidth * 0.5f;
            float flicker = 0.85f + 0.15f * MathF.Sin(time * 20f);
            GodDraw.BeginStraightAlpha();
            for (int side = -1; side <= 1; side += 2) {
                float x = center.X + side * half;
                GodDraw.Line(new Vector2(x, top), new Vector2(x, bottom), 5f + 3f * p, GodDraw.Straight(SunVfx.Dark, 0.4f), 0.02f, GodDraw.SoftLineAlpha);
            }
            GodDraw.BeginAdditive();
            for (int side = -1; side <= 1; side += 2) {
                float x = center.X + side * half;
                GodDraw.Line(new Vector2(x, top), new Vector2(x, bottom), 1.5f + 2.5f * p, GodDraw.Add(SunVfx.Gold, (0.35f + 0.65f * p) * flicker), 0.02f);
            }
            GodDraw.Line(new Vector2(center.X, top), new Vector2(center.X, bottom), 1f + 1.5f * p, GodDraw.Add(SunVfx.Core, 0.25f * p), 0.02f);
            GodDraw.End();
        }

        /// <summary>太阳舞收尾金色冲击波</summary>
        private static void DrawShockwave(Vector2 center, float p) {
            float radius = SunDirector.DanceShockRadius * GodDraw.EaseOut(p);
            float fade = 1f - p;
            float half = MathHelper.Lerp(34f, 8f, p);
            GodDraw.BeginStraightAlpha();
            GodDraw.RingStrip(GodDraw.SoftLineAlpha, center, radius, half * 1.6f, GodDraw.Straight(SunVfx.Dark, 0.35f * fade), 0f, MathHelper.TwoPi, ShockSegments);
            GodDraw.BeginAdditive();
            GodDraw.RingStrip(GodDraw.SoftLine, center, radius, half, GodDraw.Add(SunVfx.Gold, 1.1f * fade), 0f, MathHelper.TwoPi, ShockSegments);
            GodDraw.RingStrip(GodDraw.SoftLine, center, radius, half * 0.3f, GodDraw.Add(SunVfx.Core, fade), 0f, MathHelper.TwoPi, ShockSegments);
            GodDraw.End();
        }
        #endregion

        #region 三阶段限制圈
        /// <summary>三阶段金焰限制圈(外圈暗带+双层反向滚动火焰+内白金边)</summary>
        private void DrawArena(float time) {
            Vector2 c = Context.ArenaActive ? Context.ArenaCenter : NPC.Center;
            float radius = MathHelper.Lerp(160f, SunDirector.ArenaRadius, ArenaShown);
            float shown = ArenaShown;
            float near = 0.45f;
            if (!Main.dedServ && Main.LocalPlayer.active) {
                float toEdge = Math.Abs(SunDirector.ArenaRadius - Main.LocalPlayer.Distance(c));
                near = MathHelper.Lerp(1f, 0.45f, GodDraw.Span(toEdge, 0f, SunDirector.ArenaRevealDistance));
            }

            Main.spriteBatch.UseBlendState(BlendState.AlphaBlend, SamplerState.LinearWrap);
            FlameRing(CEUtils.getExtraTex("WhiteFade"), c, radius + 70f, 70f, new Color(78, 26, 8) * (0.55f * shown), 1f, 0f, 0f, time, 0f);

            Main.spriteBatch.UseAdditive();
            Texture2D fire = CEUtils.getExtraTex("StreakFire");
            Color ember = GodDraw.Add(SunVfx.Ember, 0.55f * near * shown);
            Color gold = GodDraw.Add(SunVfx.Gold, 0.45f * near * shown);
            FlameRing(fire, c, radius, 64f, ember, 36f, time * 0.35f, 16f, time, 0f);
            FlameRing(fire, c, radius + 8f, 44f, gold, 52f, -time * 0.5f, 10f, time, 1.7f);
            FlameRing(GodDraw.SoftLine, c, radius, 5f, GodDraw.Add(SunVfx.Core, 0.7f * near * shown), 1f, 0f, 0f, time, 0f);
            GodDraw.End();
        }

        /// <summary>整圈波动三角条(需 Immediate 批次)</summary>
        private static void FlameRing(Texture2D tex, Vector2 center, float radius, float halfWidth, Color color, float uRepeat, float uOffset,
            float wobble, float time, float phase) {
            Vector2 c = center - Main.screenPosition;
            for (int i = 0; i <= ArenaSegments; i++) {
                float t = i / (float)ArenaSegments;
                float angle = MathHelper.TwoPi * t;
                float r = radius + wobble * (MathF.Sin(angle * 40f + time * 4f + phase) * 0.6f + MathF.Sin(angle * 91f - time * 7f + phase) * 0.4f);
                Vector2 dir = angle.ToRotationVector2();
                float u = t * uRepeat + uOffset;
                ringBuffer[i * 2] = new ColoredVertex(c + dir * (r + halfWidth), color, new Vector3(u, 0f, 1f));
                ringBuffer[i * 2 + 1] = new ColoredVertex(c + dir * (r - halfWidth), color, new Vector3(u, 1f, 1f));
            }
            GraphicsDevice gd = Main.graphics.GraphicsDevice;
            gd.Textures[0] = tex;
            gd.DrawUserPrimitives(PrimitiveType.TriangleStrip, ringBuffer, 0, ArenaSegments * 2);
        }
        #endregion
    }
}
