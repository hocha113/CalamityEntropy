using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using InnoVault.Rigs2D.Runtime;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage
{
    /// <summary>
    /// 绘制:三阶段限制圈与射线预警 → 月轮 → 残影 → 骨架本体 → 星辉叠层 → 嘴前星印 → 死亡星芒
    /// 本体是骨架件,走默认批次;残影和星辉用透明度为 0 的染色在默认批次里叠加,骨架渲染器画完带状件会把批次还原成 AlphaBlend
    /// </summary>
    public partial class StarmoonSage
    {
        private const float CrestRadius = 150f;
        private const int CrestSegments = 48;
        private const int GhostLifeTicks = 14;
        /// <summary>限制圈一圈的分段数,半径 560 时每段约 37 像素</summary>
        private const int OrbitSegments = 96;

        private static BlendState pureAdditive;
        private static readonly Vector2[] crestPoints = new Vector2[CrestSegments + 1];

        /// <summary>带状件的加法态:源色不乘 alpha,配透明度为 0 的染色</summary>
        private static BlendState PureAdditive => pureAdditive ??= new BlendState {
            ColorSourceBlend = Blend.One,
            ColorDestinationBlend = Blend.One,
            AlphaSourceBlend = Blend.One,
            AlphaDestinationBlend = Blend.One,
        };

        /// <summary>AlphaBlend 批次里的叠加染色:RGB 按强度缩,A 置 0</summary>
        private static Color Overlay(Color color, float intensity) {
            intensity = MathHelper.Clamp(intensity, 0f, 1f);
            return new Color((int)(color.R * intensity), (int)(color.G * intensity), (int)(color.B * intensity), 0);
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
            if (NPC.IsABestiaryIconDummy || Context == null) {
                return false;
            }
            if (Context.OrbitRing > 0.01f) {
                DrawOrbitRing(Context.OrbitCenter, Context.OrbitRing, Main.GlobalTimeWrappedHourly);
            }
            if (Context.RayWarn > 0.01f) {
                DrawRayWarning(NPC.Center + Context.LockedAngle.ToRotationVector2() * SageDirector.MuzzleDistance, Context.LockedAngle, Context.RayWarn);
            }
            float shown = Alpha;
            if (shown <= 0.01f) {
                return false;
            }
            float time = Main.GlobalTimeWrappedHourly;
            //抖动只是绘制偏移,用时间算而不掷骰,暂停时画面不跳
            Vector2 shake = new Vector2(MathF.Sin(time * 97f), MathF.Cos(time * 71f)) * (5f * Context.ShakeStrength);
            Vector2 center = NPC.Center + shake;
            Vector2 facing = NPC.rotation.ToRotationVector2();

            float crest = CrestGlow * shown;
            if (crest > 0.01f || Context.CrestPulse > 0.01f) {
                GodDraw.BeginAdditive();
                DrawCrest(center, crest, Context.CrestPulse * shown, time);
                GodDraw.End();
            }

            if (RigReady) {
                Rig2DDrawContext world = Rig2DDrawContext.World();
                world.ViewOffset -= shake;
                DrawGhosts(spriteBatch, world, shown);
                Rig2DRenderer.DrawAll(spriteBatch, rig, world.Flat(Color.White, shown));
                if (BodyGlow > 0.01f) {
                    Rig2DRenderer.DrawAll(spriteBatch, rig, world.Flat(Overlay(SageVfx.StarBlue, BodyGlow * shown)).WithRibbonBlend(PureAdditive));
                }
            }

            bool sigil = CastGlow > 0.02f;
            bool stars = Context.DeathStars > 0.01f;
            bool ring = RigReady && ringBone >= 0 && crest > 0.01f;
            if (sigil || stars || ring) {
                GodDraw.BeginAdditive();
                if (ring) {
                    GodDraw.Centered(GodDraw.Glow, rig.Bones[ringBone].Pos + shake, GodDraw.Add(SageVfx.StarBlue, 0.45f * crest), 0f, 0.9f);
                }
                if (sigil) {
                    DrawSigil(center + facing * SageDirector.MuzzleDistance, CastGlow * shown, time);
                }
                if (stars) {
                    DrawDeathStars(center, Context.DeathStars, time);
                }
                GodDraw.End();
            }
            return false;
        }

        /// <summary>冲刺残影:拿姿态快照重画整副骨架,越旧越淡</summary>
        private void DrawGhosts(SpriteBatch spriteBatch, Rig2DDrawContext world, float shown) {
            for (int age = poseTrail.Slots - 1; age >= 0; age--) {
                Rig2DPoseTrail.Snapshot snapshot = poseTrail.Get(age);
                if (snapshot == null || snapshot.Extra.Length == 0) {
                    continue;
                }
                float fade = 1f - (ghostClock - snapshot.Extra[0]) / GhostLifeTicks;
                if (fade <= 0.02f) {
                    continue;
                }
                Rig2DDrawContext ghost = world.Flat(Overlay(SageVfx.StarBlue, 0.55f * fade * shown)).WithRibbonBlend(PureAdditive);
                Rig2DRenderer.DrawAll(spriteBatch, rig, snapshot.Bones, in ghost);
            }
        }

        #region 三阶段预告
        /// <summary>尖刺回旋的限制圈:直通道深蓝宽带垫底,加法星蓝圈与银白细边,一圈慢转的星点</summary>
        private static void DrawOrbitRing(Vector2 center, float shown, float time) {
            float radius = SageDirector.OrbitRadius;
            GodDraw.BeginStraightAlpha();
            GodDraw.RingStrip(GodDraw.SoftLineAlpha, center, radius, 26f, GodDraw.Straight(SageVfx.Rim, 0.35f * shown), 0f, MathHelper.TwoPi, OrbitSegments);
            GodDraw.BeginAdditive();
            GodDraw.RingStrip(GodDraw.SoftLine, center, radius, 14f, GodDraw.Add(SageVfx.StarBlue, 0.4f * shown), 0f, MathHelper.TwoPi, OrbitSegments);
            GodDraw.RingStrip(GodDraw.SoftLine, center, radius, 2.5f, GodDraw.Add(SageVfx.MoonSilver, 0.7f * shown), 0f, MathHelper.TwoPi, OrbitSegments);
            const int Marks = 12;
            for (int i = 0; i < Marks; i++) {
                Vector2 at = center + (time * 0.3f + MathHelper.TwoPi * i / Marks).ToRotationVector2() * radius;
                GodDraw.Centered(GodDraw.ThinStar, at, GodDraw.Add(SageVfx.StarWhite, 0.6f * shown), time + i, 0.16f);
            }
            GodDraw.End();
        }

        /// <summary>超级灵魂射线的水平预警:暗底中线与两条判定边线,随蓄力变亮变粗</summary>
        private static void DrawRayWarning(Vector2 from, float angle, float p) {
            Vector2 dir = angle.ToRotationVector2();
            Vector2 normal = dir.RotatedBy(MathHelper.PiOver2) * (SageDirector.RayHitWidth * 0.5f);
            Vector2 to = from + dir * SageDirector.RayLength;
            float flicker = p > 0.75f ? 0.7f + 0.3f * MathF.Sin(Main.GlobalTimeWrappedHourly * 40f) : 1f;
            GodDraw.BeginStraightAlpha();
            GodDraw.Line(from, to, 6f + 4f * p, GodDraw.Straight(SageVfx.Rim, 0.5f), 0.02f, GodDraw.SoftLineAlpha);
            GodDraw.BeginAdditive();
            GodDraw.Line(from, to, 1.5f + 2.5f * p, GodDraw.Add(SageVfx.RuneLight, (0.4f + 0.6f * p) * flicker), 0.02f);
            GodDraw.Line(from + normal, to + normal, 1f + p, GodDraw.Add(SageVfx.StarBlue, 0.5f * p * flicker), 0.02f);
            GodDraw.Line(from - normal, to - normal, 1f + p, GodDraw.Add(SageVfx.StarBlue, 0.5f * p * flicker), 0.02f);
            GodDraw.End();
        }
        #endregion

        #region 发光层(调用前须在加法批次里)
        /// <summary>月轮:开口朝前的一弯光弧,两端收尖成月牙;二阶段合成整环</summary>
        private void DrawCrest(Vector2 center, float glow, float pulse, float time) {
            int phase = Phase;
            float arc = SageDirector.CrestArc(phase);
            bool full = arc >= MathHelper.TwoPi - 0.01f;
            float radius = CrestRadius * (1f + 0.12f * (phase - 1) + 0.08f * pulse);
            float start = NPC.rotation + MathHelper.Pi - arc * 0.5f;
            for (int i = 0; i <= CrestSegments; i++) {
                crestPoints[i] = center + (start + arc * i / CrestSegments).ToRotationVector2() * radius;
            }
            //月牙两端收到 0,满月是等宽整环
            float Taper(float t) => full ? 1f : MathF.Sin(t * MathHelper.Pi);
            GodDraw.Strip(GodDraw.SoftLine, crestPoints, t => 30f * Taper(t) + 1f, t => GodDraw.Add(SageVfx.StarBlue, 0.4f * glow));
            GodDraw.Strip(GodDraw.SoftLine, crestPoints, t => 11f * Taper(t) + 0.5f, t => GodDraw.Add(SageVfx.MoonSilver, 0.35f + 0.65f * glow));
            GodDraw.Centered(GodDraw.Glow, center, GodDraw.Add(SageVfx.StarBlue, 0.3f * glow), 0f, 2.6f);

            if (!full) {
                //月牙尖上各一颗星
                float twinkle = 0.7f + 0.3f * MathF.Sin(time * 5f);
                GodDraw.Centered(GodDraw.ThinStar, crestPoints[0], GodDraw.Add(SageVfx.StarWhite, glow * twinkle), time, 0.34f);
                GodDraw.Centered(GodDraw.ThinStar, crestPoints[CrestSegments], GodDraw.Add(SageVfx.StarWhite, glow * twinkle), -time, 0.34f);
            }
            if (pulse > 0.01f) {
                GodDraw.Centered(GodDraw.Flash, center, GodDraw.Add(SageVfx.StarWhite, pulse), time, 0.6f + 0.8f * pulse);
                GodDraw.Centered(GodDraw.Star, center, GodDraw.Add(SageVfx.StarBlue, pulse), 0f, 0.5f + 0.9f * pulse);
            }
        }

        /// <summary>嘴前的星印</summary>
        private static void DrawSigil(Vector2 pos, float strength, float time) {
            GodDraw.Centered(GodDraw.Glow, pos, GodDraw.Add(SageVfx.StarBlue, 0.6f * strength), 0f, 0.6f);
            GodDraw.Centered(GodDraw.BloomRing, pos, GodDraw.Add(SageVfx.MoonSilver, 0.8f * strength), 0f, GodDraw.RingScale(18f + 4f * MathF.Sin(time * 6f)));
            GodDraw.Centered(GodDraw.ThinStar, pos, GodDraw.Add(SageVfx.StarWhite, strength), time * 2f, 0.4f * strength);
            GodDraw.Centered(GodDraw.ThinStar, pos, GodDraw.Add(SageVfx.StarViolet, 0.8f * strength), -time * 1.3f + 0.6f, 0.28f * strength);
        }

        /// <summary>死亡演出:体内逐颗点亮的星,以及一枚随强度越拉越长的十字星芒</summary>
        private void DrawDeathStars(Vector2 center, float strength, float time) {
            const int Stars = 9;
            for (int i = 0; i < Stars; i++) {
                float open = GodDraw.Span(strength, i / (float)Stars, i / (float)Stars + 0.25f);
                if (open <= 0f) {
                    continue;
                }
                //黄金角步进铺开,位置按下标固定
                Vector2 pos = center + (NPC.whoAmI + i * 2.39996f).ToRotationVector2() * (24f + 13f * i);
                GodDraw.Centered(GodDraw.Star, pos, GodDraw.Add(i % 2 == 0 ? SageVfx.StarWhite : SageVfx.StarBlue, open), time * (i % 2 == 0 ? 0.6f : -0.5f), 0.22f + 0.3f * open);
            }
            float length = 260f + 1000f * strength;
            float half = 5f + 15f * strength;
            for (int k = 0; k < 4; k++) {
                Vector2 dir = (MathHelper.PiOver2 * k).ToRotationVector2();
                GodDraw.Line(center, center + dir * length, half * 2.2f, GodDraw.Add(SageVfx.StarViolet, 0.4f * strength), 0.3f);
                GodDraw.Line(center, center + dir * length, half, GodDraw.Add(SageVfx.StarBlue, 0.9f * strength), 0.3f);
                GodDraw.Line(center, center + dir * length, half * 0.35f, GodDraw.Add(SageVfx.StarWhite, strength), 0.3f);
            }
        }
        #endregion
    }
}
