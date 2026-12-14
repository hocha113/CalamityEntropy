using CalamityEntropy.Assets.Register;
using CalamityEntropy.Common;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.Skies;
using CalamityEntropy.Core.Graphics;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.VoidSlime
{
    /// <summary>
    /// 分层绘制:限制圈弧/残影/形态本体/挂件
    /// 果冻形变走各端同算弹簧(状态目标+阶段冲量+本地受击冲量)
    /// </summary>
    public partial class VoidSlime
    {
        private const string SingularityTexturePath = "CalamityEntropy/Content/NPCs/VoidSlime/VoidSlime_Singularity";
        private const string PaleTexturePath = "CalamityEntropy/Content/NPCs/VoidSlime/VoidSlime_Pale";
        private const string CometTexturePath = "CalamityEntropy/Content/NPCs/VoidSlime/CometSlime";
        private const float HoleCoreFraction = 0.5f; //视界占着色器方块半边比例
        private const float ShapeBlendStep = 0.1f;

        private const int DeathStarPad = 8; //源矩形外扩(px,外圈光最远取6px)
        private const float DeathStarBaseGlow = 0.35f; //常驻白光(BodyGlow叠其上)
        private static readonly Vector4 DeathStarLook = new Vector4(2f, 12f, 6f, 0.25f); //内轮廓px/星网列/外光px/虹彩圈每秒

        private static Asset<Texture2D> singularityTexture;
        private static Asset<Texture2D> paleTexture;
        private static Asset<Texture2D> cometTexture;
        private static Asset<Effect> deathStarEffect;
        private static Asset<Texture2D> deathStarNoise;

        private static Effect DeathStarFx => Main.dedServ ? null
            : (deathStarEffect ??= ModContent.Request<Effect>("CalamityEntropy/Assets/Effects/VSlimeDeathStar", AssetRequestMode.ImmediateLoad)).Value;
        private static Texture2D DeathStarNoise
            => (deathStarNoise ??= ModContent.Request<Texture2D>("CalamityEntropy/Content/NPCs/SunMoonGods/Sage/Fx/SageFogNoise", AssetRequestMode.ImmediateLoad)).Value;

        #region 本地视觉字段
        public float Alpha = 1f;
        private float blinkAlpha = 1f; //传送透明度(乘于Alpha)
        private float wSlime = 1f;
        private float wPortal;
        private float wVortex;
        private float wMiniHole;
        private float wMeteor;
        private float wHole;
        private float spring; //弹簧形变与速度
        private float springVel;
        private float visSwell;
        private float visRim;
        private float visGlow;
        private float visHalo;
        private float visPortal;
        private float visRadius;
        private float visOutline;
        private float visTrail;
        private int drawClock;
        private int hitSquashCooldown; //受击压扁冷却(帧)
        private int hitBurstTimer; //同波多段合算窗(帧)
        private int hitAccumDecay; //零星低伤记忆(帧)
        private int hitDamageAccum;
        private bool hitHadCrit;
        #endregion

        private const float OutlineInner = 3f; //描边内圈实色(px)
        private const float OutlineOuter = 7f; //描边外圈加法辉光(px)
        private const int OutlineTaps = 8;

        private static Texture2D SingularityTex => (singularityTexture ??= ModContent.Request<Texture2D>(SingularityTexturePath, AssetRequestMode.ImmediateLoad)).Value;
        private static Texture2D PaleTex => (paleTexture ??= ModContent.Request<Texture2D>(PaleTexturePath, AssetRequestMode.ImmediateLoad)).Value;
        internal static Texture2D CometTex => (cometTexture ??= ModContent.Request<Texture2D>(CometTexturePath, AssetRequestMode.ImmediateLoad)).Value;

        /// <summary>施加弹簧冲量(正压扁负拉长,各端同帧一致)</summary>
        public void KickSpring(float impulse) {
            springVel += impulse;
        }

        /// <summary>记录本地受击(受冷却/形态/姿态门控,短窗合算多段防高频抖动)</summary>
        private void RecordHitSquash(NPC.HitInfo hit) {
            if (Main.dedServ || hit.Damage <= 0 || NPC.life <= 0) {
                return;
            }
            if (hitSquashCooldown > 0 || !CanHitSquash(Context)) {
                return;
            }
            hitDamageAccum = Math.Min(hitDamageAccum + hit.Damage, VSlimeDirector.HitSquashFullDamage * 2);
            hitAccumDecay = VSlimeDirector.HitSquashAccumMemory;
            if (hit.Crit) {
                hitHadCrit = true;
            }
            if (hitBurstTimer <= 0 && (hitDamageAccum >= VSlimeDirector.HitSquashMinDamage || hitHadCrit)) {
                hitBurstTimer = VSlimeDirector.HitSquashBurstFrames;
            }
        }

        private bool CanHitSquash(VSlimeStateContext c) {
            if (c == null || c.Invulnerable || c.Dying || c.SuppressHitSquash) {
                return false;
            }
            if (c.Shape != VSlimeShape.Slime || wSlime < 0.95f) {
                return false;
            }
            if (c.BlinkTimer > 0 || Alpha * blinkAlpha < 0.85f) {
                return false;
            }
            if (c.TrailBoost > 0.1f || c.BodyGlow > 0.45f || c.DamageReduction > VSlimeDirector.DamageReduction + 0.01f) {
                return false;
            }
            return MathF.Abs(c.Squash) <= 0.22f;
        }

        private bool IsSpringCalm(VSlimeStateContext c)
            => MathF.Abs(spring - c.Squash) <= 0.16f && MathF.Abs(springVel) <= 0.1f;

        private void ClearHitSquashBuffer() {
            hitBurstTimer = 0;
            hitAccumDecay = 0;
            hitDamageAccum = 0;
            hitHadCrit = false;
        }

        private void StepHitSquash(VSlimeStateContext c) {
            if (hitSquashCooldown > 0) {
                hitSquashCooldown--;
            }
            if (!CanHitSquash(c)) {
                ClearHitSquashBuffer();
                return;
            }
            if (hitAccumDecay > 0) {
                hitAccumDecay--;
                if (hitAccumDecay == 0 && hitBurstTimer <= 0) {
                    hitDamageAccum = 0;
                    hitHadCrit = false;
                }
            }
            if (hitBurstTimer <= 0) {
                return;
            }
            hitBurstTimer--;
            if (hitBurstTimer > 0) {
                return;
            }
            //技能弹簧未回稳时跳过,不叠加也不耗冷却
            if (!IsSpringCalm(c)) {
                ClearHitSquashBuffer();
                return;
            }
            float t = MathHelper.Clamp(
                (hitDamageAccum - VSlimeDirector.HitSquashMinDamage) / (float)Math.Max(1, VSlimeDirector.HitSquashFullDamage - VSlimeDirector.HitSquashMinDamage),
                0f, 1f);
            float impulse = MathHelper.Lerp(VSlimeDirector.HitSquashMinImpulse, VSlimeDirector.HitSquashMaxImpulse, MathF.Sqrt(t));
            if (hitHadCrit) {
                impulse += VSlimeDirector.HitSquashCritBonus;
            }
            if (Phase >= VSlimeForm.DeathStar) {
                impulse *= VSlimeDirector.HitSquashDeathStarScale;
            }
            float speedScale = MathHelper.Lerp(1f, 0.55f, MathHelper.Clamp((NPC.velocity.Length() - 6f) / 18f, 0f, 1f));
            impulse = Math.Min(impulse * speedScale, VSlimeDirector.HitSquashMaxImpulse + VSlimeDirector.HitSquashCritBonus);

            springVel = MathHelper.Clamp(springVel + impulse, impulse * 0.85f, impulse + 0.03f);
            hitSquashCooldown = VSlimeDirector.HitSquashCooldown;
            ClearHitSquashBuffer();
        }

        private void UpdateVisualState() {
            VSlimeStateContext c = Context;
            Alpha = float.IsNaN(c.AlphaDeclared) ? MathHelper.Lerp(Alpha, 1f, 0.2f) : c.AlphaDeclared;
            if (!Main.dedServ) {
                StepHitSquash(c);
            }
            //各端同算弹簧
            springVel += (c.Squash - spring) * VSlimeDirector.SpringStiffness;
            springVel *= 1f - VSlimeDirector.SpringDamping;
            spring = MathHelper.Clamp(spring + springVel, -0.6f, 0.7f);
            if (Main.dedServ) {
                return;
            }
            drawClock++;
            Blend(ref wSlime, c.Shape == VSlimeShape.Slime);
            Blend(ref wPortal, c.Shape == VSlimeShape.Portal);
            Blend(ref wVortex, c.Shape == VSlimeShape.Vortex);
            Blend(ref wMiniHole, c.Shape == VSlimeShape.MiniHole);
            Blend(ref wMeteor, c.Shape == VSlimeShape.Meteor);
            Blend(ref wHole, c.Shape == VSlimeShape.Hole);
            visSwell = MathHelper.Lerp(visSwell, c.Swell, 0.3f);
            visRim = MathHelper.Lerp(visRim, c.RimGlow, 0.2f);
            visGlow = MathHelper.Lerp(visGlow, c.BodyGlow, 0.25f);
            visHalo = MathHelper.Lerp(visHalo, c.Halo, 0.08f);
            visPortal = MathHelper.Lerp(visPortal, c.PortalOpen, 0.2f);
            visOutline = MathHelper.Lerp(visOutline, c.Outline, 0.25f);
            visTrail = MathHelper.Lerp(visTrail, c.TrailBoost, 0.3f);
            if (c.FormRadius > 0f) {
                visRadius = c.FormRadius;
            }

            Music = musicSlot;
            if (c.SkyIntensity > 0f) {
                VSlimeSkyDrive.Report(c.SkyIntensity, c.SkyDarkness, NPC.Center);
            }
            //开场镜头仅接管落点附近玩家
            if (c.CameraWeight > 0f && Main.LocalPlayer.active && Main.LocalPlayer.Distance(c.LockedPoint) < VSlimeDirector.MaxFindDistance) {
                EModPlayer cam = Main.LocalPlayer.Entropy();
                cam.screenPos = c.CameraFocus;
                cam.screenShift = Math.Max(cam.screenShift, c.CameraWeight);
            }
            Vector3 light = Phase >= VSlimeForm.DeathStar ? new Vector3(1.1f, 1.1f, 1.2f) : new Vector3(0.6f, 0.34f, 0.92f);
            Lighting.AddLight(NPC.Center, light * (Alpha * blinkAlpha));
        }

        private static void Blend(ref float weight, bool on) {
            weight = MathHelper.Clamp(weight + (on ? ShapeBlendStep : -ShapeBlendStep), 0f, 1f);
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
            if (NPC.IsABestiaryIconDummy || Context == null) {
                return true;
            }
            VSlimeStateContext c = Context;
            if (c.Blackout > 0.01f) {
                DrawBlackout(c.Blackout);
            }
            DrawArenaReveal(c);
            if (c.CircleStrength > 0.01f) {
                DrawMaelstromCircle(c);
            }
            //放射白光在本体隐去后仍绘制
            if (c.RayBurst > 0.01f) {
                DrawFinaleCore(c, NPC.Center);
            }
            float alpha = Alpha * blinkAlpha;
            //传送期间本体透明时仍画星门
            float portalAlpha = Math.Max(alpha, c.BlinkTimer > 0 ? 1f - blinkAlpha : 0f);
            Vector2 shake = new Vector2(MathF.Sin(drawClock * 1.7f), MathF.Cos(drawClock * 2.3f)) * (5f * c.ShakeStrength);
            Vector2 center = NPC.Center + shake;
            if (c.BlinkTimer > 0) {
                DrawPortal(center, 0.55f + 0.45f * (1f - blinkAlpha), portalAlpha);
            }
            if (alpha <= 0.01f) {
                return false;
            }
            if (wSlime > 0.3f) {
                DrawAfterimages(wSlime * alpha);
            }
            if (wMeteor > 0.01f) {
                DrawMeteor(center, wMeteor * alpha);
            }
            if (wVortex > 0.01f) {
                DrawVortex(center, visRadius, wVortex * alpha);
            }
            if (wHole > 0.01f) {
                DrawUltimateHole(center, visRadius, wHole * alpha);
            }
            if (wMiniHole > 0.01f) {
                DrawHole(center, visRadius, 0f, wMiniHole * alpha);
            }
            if (wPortal > 0.01f) {
                DrawPortal(center, visPortal, wPortal * alpha);
            }
            if (wSlime > 0.01f) {
                if (Phase >= VSlimeForm.DeathStar) {
                    DrawDeathStar(spriteBatch, center, drawColor, wSlime * alpha);
                }
                else {
                    DrawJelly(spriteBatch, center, drawColor, wSlime * alpha);
                }
            }
            DrawAttachments(c, center, alpha);
            return false;
        }

        #region 果冻本体
        /// <summary>虚空/奇点果冻本体(按弹簧形变,底边着地,奇点带白光)</summary>
        private void DrawJelly(SpriteBatch sb, Vector2 center, Color light, float opacity) {
            //归墟收尾切奇点贴图
            bool singularity = Phase >= VSlimeForm.Singularity || (Phase == VSlimeForm.Maelstrom && Context.Combo > 0);
            Texture2D tex = singularity ? SingularityTex : TextureAssets.Npc[Type].Value;
            float size = VSlimeDirector.BodyDrawScale * SizeScale * (1f + visSwell);
            Vector2 scale = new Vector2(1f + spring * 0.55f, 1f - spring) * size;
            Vector2 origin = new Vector2(tex.Width / 2f, tex.Height);
            Vector2 foot = new Vector2(center.X, NPC.Bottom.Y + 2f);
            Vector2 mid = foot - new Vector2(0f, tex.Height * scale.Y * 0.5f);
            Vector2 extent = new Vector2(tex.Width * scale.X, tex.Height * scale.Y);
            Texture2D glow = GodDraw.Glow;

            float aura = Math.Max(visRim, singularity ? 0.35f + 0.4f * visHalo : 0.15f);
            GodDraw.BeginAdditive();
            GodDraw.Centered(glow, mid, GodDraw.Add(singularity ? VSlimeVfx.Lavender : VSlimeVfx.VoidBright, 0.55f * aura * opacity), 0f, extent * 1.9f / glow.Size());
            if (visHalo > 0.01f) {
                GodDraw.Centered(glow, mid, GodDraw.Add(Color.White, 0.35f * visHalo * opacity), 0f, extent * 2.4f / glow.Size());
            }
            GodDraw.End();
            DrawOutline(tex, foot, origin, scale, opacity);

            Color body = Color.Lerp(light, Color.White, 0.65f);
            sb.Draw(tex, foot - Main.screenPosition, null, body * opacity, 0f, origin, scale, SpriteEffects.None, 0f);

            if (visGlow > 0.01f) {
                GodDraw.BeginAdditive();
                Color hot = GodDraw.Add(Color.White, visGlow * opacity);
                sb.Draw(tex, foot - Main.screenPosition, null, hot, 0f, origin, scale, SpriteEffects.None, 0f);
                GodDraw.Centered(glow, mid, GodDraw.Add(VSlimeVfx.Lavender, 0.8f * visGlow * opacity), 0f, extent * 1.5f / glow.Size());
                GodDraw.End();
            }
        }

        /// <summary>死兆星躯体(VSlimeDeathStar着色器+前后半三层星环)</summary>
        private void DrawDeathStar(SpriteBatch sb, Vector2 center, Color light, float opacity) {
            Texture2D tex = PaleTex;
            float size = VSlimeDirector.DeathStarDrawScale * SizeScale * (1f + visSwell);
            Vector2 scale = new Vector2(1f + spring * 0.4f, 1f - spring * 0.7f) * size;
            Texture2D glow = GodDraw.Glow;
            float time = drawClock / 60f;

            DrawRainbowWake(opacity, time);
            DrawRings(center, opacity, false, time);
            GodDraw.BeginAdditive();
            GodDraw.Centered(glow, center, GodDraw.Add(Color.White, (0.55f + 0.15f * MathF.Sin(time * 3f)) * opacity), 0f, tex.Width * size * 3.4f / glow.Width);
            GodDraw.End();
            DrawOutline(tex, center, tex.Size() / 2f, scale, opacity);
            Effect fx = DeathStarFx;
            if (fx != null) {
                GraphicsDevice gd = Main.instance.GraphicsDevice;
                sb.EnterShaderRegion(BlendState.AlphaBlend, fx);
                gd.Textures[1] = DeathStarNoise;
                gd.SamplerStates[1] = SamplerState.LinearWrap;
                fx.Parameters["uBody"]?.SetValue(new Vector4(time, MathHelper.Clamp(DeathStarBaseGlow + visGlow, 0f, 1f), 1f / tex.Width, 1f / tex.Height));
                fx.Parameters["uLook"]?.SetValue(DeathStarLook);
                fx.CurrentTechnique.Passes[0].Apply();
                Rectangle src = new Rectangle(-DeathStarPad, -DeathStarPad, tex.Width + DeathStarPad * 2, tex.Height + DeathStarPad * 2);
                sb.Draw(tex, center - Main.screenPosition, src, Color.White * opacity, 0f, src.Size() / 2f, scale, SpriteEffects.None, 0f);
                sb.ExitShaderRegion();
                gd.Textures[1] = null;
            }
            else {
                //着色器缺失回退贴图+白光
                Vector2 origin = tex.Size() / 2f;
                sb.Draw(tex, center - Main.screenPosition, null, Color.Lerp(light, Color.White, 0.9f) * opacity, 0f, origin, scale, SpriteEffects.None, 0f);
                GodDraw.BeginAdditive();
                sb.Draw(tex, center - Main.screenPosition, null, GodDraw.Add(Color.White, (DeathStarBaseGlow + visGlow) * opacity), 0f, origin, scale, SpriteEffects.None, 0f);
                GodDraw.End();
            }
            DrawRings(center, opacity, true, time);
        }

        private static readonly Vector2[] wakePoints = new Vector2[12];

        /// <summary>死兆星移动彩虹尾迹(随速度显隐)</summary>
        private void DrawRainbowWake(float opacity, float time) {
            float k = MathHelper.Clamp((NPC.velocity.Length() - 2f) / 10f, 0f, 1f) * opacity;
            if (k <= 0.01f) {
                return;
            }
            int n = 0;
            wakePoints[n++] = NPC.Center;
            for (int i = 0; i < NPC.oldPos.Length && n < wakePoints.Length; i++) {
                if (NPC.oldPos[i] == Vector2.Zero) {
                    break;
                }
                wakePoints[n++] = NPC.oldPos[i] + NPC.Size / 2f;
            }
            if (n < 3) {
                return;
            }
            ArraySegment<Vector2> points = new ArraySegment<Vector2>(wakePoints, 0, n);
            float width = VSlimeDirector.RingRadii[1] * SizeScale * 0.45f;
            GodDraw.BeginAdditive();
            GodDraw.Strip(GodDraw.SoftLine, points, t => width * (1f - t), t => GodDraw.Add(Main.hslToRgb((t * 0.8f + time * 0.3f) % 1f, 1f, 0.62f), 0.8f * k * (1f - t)));
            GodDraw.Strip(GodDraw.SoftLine, points, t => width * 0.35f * (1f - t), t => GodDraw.Add(Color.White, 0.6f * k * (1f - t)));
            GodDraw.End();
        }

        private const int RingHalfSegments = 24;
        private static readonly Vector2[] ringPoints = new Vector2[RingHalfSegments + 1];

        /// <summary>三层三维翻滚白色星环(按投影深度分前后半圈绘制)</summary>
        private void DrawRings(Vector2 center, float opacity, bool front, float time) {
            float[] radii = VSlimeDirector.RingRadii;
            GodDraw.BeginAdditive();
            for (int r = 0; r < radii.Length; r++) {
                float radius = radii[r] * SizeScale;
                RingBasis(r, time, out Vector2 u, out Vector2 v, out float depth);
                float spin = time * (0.5f - 0.18f * r) * (r % 2 == 0 ? 1f : -1f);
                float from = (depth >= 0f) == front ? 0f : MathHelper.Pi;
                for (int i = 0; i <= RingHalfSegments; i++) {
                    float a = from + MathHelper.Pi * i / RingHalfSegments;
                    ringPoints[i] = center + (MathF.Cos(a) * u + MathF.Sin(a) * v) * radius;
                }
                Color line = GodDraw.Add(Color.White, (front ? 0.8f : 0.45f) * opacity);
                GodDraw.Strip(GodDraw.SoftLine, ringPoints, _ => 2.4f, _ => line);
                for (int s = 0; s < 6; s++) {
                    float a = spin + MathHelper.TwoPi * s / 6f + r;
                    if (MathF.Sin(a) * depth > 0f != front) {
                        continue;
                    }
                    Vector2 p = center + (MathF.Cos(a) * u + MathF.Sin(a) * v) * radius;
                    GodDraw.Centered(GodDraw.ThinStar, p, GodDraw.Add(Color.White, opacity), time, 0.16f + 0.05f * MathF.Sin(time * 4f + s));
                }
            }
            GodDraw.End();
        }

        /// <summary>第r层星环屏幕基向量与深度sinα</summary>
        private static void RingBasis(int r, float time, out Vector2 u, out Vector2 v, out float depth) {
            float alpha = time * (0.55f + 0.2f * r) * (r % 2 == 0 ? 1f : -1f) + r * 1.3f;
            float beta = r * 1.05f + 0.45f * MathF.Sin(time * 0.3f + r * 2f);
            float ca = MathF.Cos(alpha);
            float cb = MathF.Cos(beta);
            float sb = MathF.Sin(beta);
            u = new Vector2(cb, sb);
            v = new Vector2(-ca * sb, ca * cb);
            depth = MathF.Sin(alpha);
        }
        #endregion

        #region 残影与描边
        private static Color OutlineColor(int phase) => phase >= VSlimeForm.DeathStar ? VSlimeVfx.StarGold
            : phase >= VSlimeForm.Singularity ? VSlimeVfx.StarIce : new Color(200, 140, 255);

        /// <summary>出招前发光描边(内实色外加法剪影)</summary>
        private void DrawOutline(Texture2D tex, Vector2 worldPos, Vector2 origin, Vector2 scale, float opacity) {
            float k = visOutline * opacity;
            if (k <= 0.01f) {
                return;
            }
            Color color = OutlineColor(Phase);
            float pulse = 0.85f + 0.15f * MathF.Sin(drawClock * 0.3f);
            Effect halo = BeginSilhouette(BlendState.Additive);
            if (halo == null) {
                return;
            }
            SilhouetteTaps(halo, tex, worldPos, origin, scale, color, 0.45f * k * pulse, OutlineOuter, OutlineTaps);
            EndSilhouette();
            BeginSilhouette(BlendState.AlphaBlend);
            SilhouetteTaps(halo, tex, worldPos, origin, scale, color, k, OutlineInner, OutlineTaps);
            EndSilhouette();
        }

        /// <summary>移动残影(一阶紫加,二阶暗底+紫晕,三阶彩虹,高速附光带)</summary>
        private void DrawAfterimages(float opacity) {
            float speedK = MathHelper.Clamp((NPC.velocity.Length() - VSlimeDirector.AfterimageMinSpeed) / 8f, 0f, 1f);
            float k = Math.Max(visTrail, speedK) * opacity;
            if (k <= 0.01f) {
                return;
            }
            bool deathStar = Phase >= VSlimeForm.DeathStar;
            bool dark = !deathStar && Phase >= VSlimeForm.Singularity;
            Texture2D tex = deathStar ? PaleTex : dark ? SingularityTex : TextureAssets.Npc[Type].Value;
            float size = (deathStar ? VSlimeDirector.DeathStarDrawScale : VSlimeDirector.BodyDrawScale) * SizeScale;
            Vector2 origin = deathStar ? tex.Size() / 2f : new Vector2(tex.Width / 2f, tex.Height);
            Vector2 anchor = deathStar ? NPC.Size / 2f : new Vector2(NPC.width / 2f, NPC.height + 2f);
            int count = NPC.oldPos.Length;
            float time = drawClock / 60f;
            if (visTrail > 0.05f) {
                DrawTrailStreak(Phase, visTrail * opacity, time);
            }
            Effect halo = BeginSilhouette(dark ? BlendState.AlphaBlend : BlendState.Additive);
            if (halo == null) {
                return;
            }
            for (int pass = 0; pass < (dark ? 2 : 1); pass++) {
                if (pass == 1) {
                    EndSilhouette();
                    BeginSilhouette(BlendState.Additive);
                }
                for (int i = count - 1; i >= 1; i--) {
                    if (NPC.oldPos[i] == Vector2.Zero) {
                        continue;
                    }
                    float t = 1f - i / (float)count;
                    Vector2 pos = NPC.oldPos[i] + anchor;
                    Vector2 scale = new Vector2(size * (0.85f + 0.15f * t));
                    if (!dark) {
                        Color color = deathStar ? Main.hslToRgb((i * 0.11f + time * 0.5f) % 1f, 1f, 0.62f) : VSlimeVfx.VoidBright;
                        SilhouetteTaps(halo, tex, pos, origin, scale, color, 0.42f * t * k, 0f, 1);
                    }
                    else if (pass == 0) {
                        SilhouetteTaps(halo, tex, pos, origin, scale, new Color(14, 6, 28), 0.55f * t * k, 0f, 1);
                    }
                    else {
                        SilhouetteTaps(halo, tex, pos, origin, scale, VSlimeVfx.Lavender, 0.14f * t * k, 2f, 4);
                    }
                }
            }
            EndSilhouette();
        }

        private static readonly Vector2[] streakPoints = new Vector2[12];

        /// <summary>高速下砸渐细光带</summary>
        private void DrawTrailStreak(int phase, float k, float time) {
            int n = 0;
            streakPoints[n++] = NPC.Center;
            for (int i = 0; i < NPC.oldPos.Length && n < streakPoints.Length; i++) {
                if (NPC.oldPos[i] == Vector2.Zero) {
                    break;
                }
                streakPoints[n++] = NPC.oldPos[i] + NPC.Size / 2f;
            }
            if (n < 3) {
                return;
            }
            ArraySegment<Vector2> points = new ArraySegment<Vector2>(streakPoints, 0, n);
            float width = NPC.width * 0.42f;
            Color outer = phase >= VSlimeForm.DeathStar ? Main.hslToRgb(time * 0.4f % 1f, 1f, 0.62f) : OutlineColor(phase);
            GodDraw.BeginAdditive();
            GodDraw.Strip(GodDraw.SoftLine, points, t => width * (1f - t), t => GodDraw.Add(outer, 0.75f * k * (1f - t)));
            GodDraw.Strip(GodDraw.SoftLine, points, t => width * 0.3f * (1f - t), t => GodDraw.Add(Color.White, 0.7f * k * (1f - t)));
            GodDraw.End();
        }

        /// <summary>开启VDRimHalo批次(着色器缺失返回null)</summary>
        private static Effect BeginSilhouette(BlendState blend) {
            Effect halo = CEEffectAssets.VDRimHalo?.Value;
            if (halo == null) {
                return null;
            }
            Main.spriteBatch.EnterShaderRegion(blend, halo);
            GraphicsDevice gd = Main.instance.GraphicsDevice;
            gd.Textures[1] = CEUtils.getExtraTex("TurbulentNoise");
            gd.SamplerStates[1] = SamplerState.LinearWrap;
            return halo;
        }

        private static void EndSilhouette() {
            Main.spriteBatch.ExitShaderRegion();
            Main.instance.GraphicsDevice.Textures[1] = null;
        }

        /// <summary>纯色剪影绕圈偏移叠画(taps=1画原位)</summary>
        private static void SilhouetteTaps(Effect halo, Texture2D tex, Vector2 worldPos, Vector2 origin, Vector2 scale, Color color, float opacity, float radius, int taps) {
            if (opacity <= 0.01f) {
                return;
            }
            ApplySilhouette(halo, tex, color, opacity);
            Vector2 screen = worldPos - Main.screenPosition;
            for (int i = 0; i < taps; i++) {
                Vector2 off = taps > 1 ? (MathHelper.TwoPi * i / taps).ToRotationVector2() * radius : Vector2.Zero;
                Main.spriteBatch.Draw(tex, screen + off, null, Color.White, 0f, origin, scale, SpriteEffects.None, 0f);
            }
        }

        /// <summary>配置VDRimHalo为纯色剪影</summary>
        private static void ApplySilhouette(Effect halo, Texture2D tex, Color color, float opacity) {
            halo.Parameters["uTime"]?.SetValue(Main.GlobalTimeWrappedHourly);
            halo.Parameters["uOpacity"]?.SetValue(opacity);
            halo.Parameters["uColor"]?.SetValue(color.ToVector3());
            halo.Parameters["uHotColor"]?.SetValue(color.ToVector3());
            halo.Parameters["uHeat"]?.SetValue(0f);
            halo.Parameters["uFlash"]?.SetValue(0f);
            halo.Parameters["uErode"]?.SetValue(0f);
            halo.Parameters["uNoiseScroll"]?.SetValue(Vector2.Zero);
            halo.Parameters["uRadialScroll"]?.SetValue(0f);
            halo.Parameters["uRadialMix"]?.SetValue(0f);
            halo.Parameters["uFrameCenter"]?.SetValue(new Vector2(0.5f));
            halo.Parameters["uImageSize"]?.SetValue(tex.Size());
            halo.CurrentTechnique.Passes[0].Apply();
        }
        #endregion

        #region 星门、漩涡、黑洞与流星
        /// <summary>星门绘制(VSlimePortal,open为0..1开度)</summary>
        private void DrawPortal(Vector2 center, float open, float opacity) {
            if (open <= 0.01f || opacity <= 0.01f) {
                return;
            }
            float radius = VSlimePortalDraw.Radius * SizeScale * open;
            VSlimePortalDraw.Draw(center, radius, opacity, drawClock / 60f);
        }

        /// <summary>归墟黑色吸积盘漩涡与外圈暗紫雾</summary>
        private static void DrawVortex(Vector2 center, float radius, float opacity) {
            if (radius <= 1f) {
                return;
            }
            Texture2D glow = GodDraw.Glow;
            GodDraw.BeginAdditive();
            GodDraw.Centered(glow, center, GodDraw.Add(VSlimeVfx.VoidPurple, 0.6f * opacity), 0f, radius * 5f / glow.Width);
            GodDraw.End();
            DrawSwirl(center, radius / HoleCoreFraction, 0.32f, new Color(70, 30, 120), VSlimeVfx.Lavender, -1.6f, opacity);
        }

        private const int RippleCount = 4;
        private const int RipplePeriod = 54;
        private const int RippleSegments = 72;
        private static readonly Vector2[] ripplePoints = new Vector2[RippleSegments + 1];

        private static readonly Color HoleMagenta = new(190, 35, 130);
        private static readonly Color HoleCrimson = new(235, 60, 24);
        private static readonly Color HoleWhiteGold = new(255, 244, 210);
        private const int HoleRingSegments = 96;
        private const float HoleDiskTilt = -0.32f; //吸积盘倾角(rad)
        private const int DiskArcSegments = 48;
        private static readonly Vector2[] diskArcPoints = new Vector2[DiskArcSegments + 1];

        /// <summary>绘制倾斜椭圆吸积盘半弧(front=false为后半盘,front=true为跨过黑洞前方的赤道盘,带滚动等离子流纹)</summary>
        internal static void DrawTiltedDiskHalf(Vector2 center, float major, float minor, float tilt, float halfWidth, Color color, bool front) {
            Vector2 right = tilt.ToRotationVector2();
            Vector2 down = right.RotatedBy(MathHelper.PiOver2);
            float start = front ? 0f : MathHelper.Pi;
            for (int i = 0; i <= DiskArcSegments; i++) {
                float u = i / (float)DiskArcSegments;
                float a = start + MathHelper.Pi * u;
                diskArcPoints[i] = center + right * (MathF.Cos(a) * major) + down * (MathF.Sin(a) * minor);
            }
            float scroll = Main.GlobalTimeWrappedHourly * (front ? -1.45f : 1.45f);
            GodDraw.Strip(GodDraw.SoftLine, diskArcPoints, t => {
                float taper = MathF.Sin(t * MathHelper.Pi);
                return halfWidth * (0.35f + 0.65f * taper);
            }, t => {
                float edge = MathF.Sin(t * MathHelper.Pi);
                //多普勒左侧微亮、两端柔和收口
                float doppler = front ? (0.85f + 0.25f * MathF.Sin(t * MathHelper.Pi * 0.85f + 0.2f)) : 0.72f;
                return GodDraw.Add(color, (0.2f + 0.8f * edge) * doppler);
            });
            //叠加流动的炽热吸积流纹,避免吸积盘呈静态塑料光带
            GodDraw.Strip(GodDraw.FireStreak, diskArcPoints, t => {
                float taper = MathF.Sin(t * MathHelper.Pi);
                return halfWidth * (0.42f + 0.72f * taper);
            }, t => {
                float edge = MathF.Sin(t * MathHelper.Pi);
                float doppler = front ? (0.7f + 0.25f * MathF.Sin(t * MathHelper.Pi * 0.85f + 0.2f)) : 0.55f;
                return GodDraw.Add(color, edge * doppler * 0.65f);
            }, scroll, scroll + 2.4f);
        }

        /// <summary>终极黑洞(星际卡冈图雅分层:后盘与南北引力透镜弧/升级VDSingularity核心/前方倾斜赤道吸积流/炽白光子环与时空涟漪)</summary>
        private void DrawUltimateHole(Vector2 center, float radius, float opacity) {
            if (radius <= 2f) {
                return;
            }
            float time = drawClock;
            Texture2D glow = GodDraw.Glow;
            float spin = time * 0.012f;
            float tilt = HoleDiskTilt + 0.04f * MathF.Sin(time * 0.015f);

            //后层:深空红紫晕 + 引力透镜上下拱弧 + 后半倾斜吸积盘
            GodDraw.BeginAdditive();
            GodDraw.Centered(glow, center, GodDraw.Add(HoleMagenta, 0.42f * opacity), 0f, radius * 5.8f / glow.Width);
            GodDraw.Centered(glow, center, GodDraw.Add(VSlimeVfx.HoleRed, 0.5f * opacity), 0f, radius * 3.4f / glow.Width);
            GodDraw.Centered(glow, center, GodDraw.Add(VSlimeVfx.HoleEmber, 0.45f * opacity), 0f, radius * 2.35f / glow.Width);
            //上下引力弯曲光拱(爱因斯坦透镜环)
            GodDraw.RingStrip(GodDraw.SoftLine, center, radius * 1.12f, radius * 0.14f, GodDraw.Add(HoleCrimson, 0.55f * opacity), spin, MathHelper.TwoPi, HoleRingSegments);
            GodDraw.RingStrip(GodDraw.SoftLine, center, radius * 1.05f, radius * 0.075f, GodDraw.Add(VSlimeVfx.HoleEmber, 0.78f * opacity), -spin, MathHelper.TwoPi, HoleRingSegments);
            DrawTiltedDiskHalf(center, radius * 2.45f, radius * 0.44f, tilt, radius * 0.24f, HoleCrimson * (0.68f * opacity), false);
            DrawTiltedDiskHalf(center, radius * 2.15f, radius * 0.36f, tilt, radius * 0.13f, VSlimeVfx.HoleEmber * (0.85f * opacity), false);
            DrawTiltedDiskHalf(center, radius * 1.85f, radius * 0.29f, tilt, radius * 0.055f, HoleWhiteGold * (0.75f * opacity), false);
            GodDraw.End();

            //中层:升级版VDSingularity(纯黑视界 + ISCO暗缝 + 炽白光子环 + 高对比等离子旋流)
            DrawSwirl(center, radius / HoleCoreFraction, HoleCoreFraction, VSlimeVfx.HoleEmber, HoleWhiteGold, 1.55f, opacity);

            //前层:横越黑洞正面的赤道吸积带 + 炽白光子锐边 + 脉冲引力波纹
            GodDraw.BeginAdditive();
            DrawTiltedDiskHalf(center, radius * 2.45f, radius * 0.44f, tilt, radius * 0.22f, HoleCrimson * (0.72f * opacity), true);
            DrawTiltedDiskHalf(center, radius * 2.15f, radius * 0.36f, tilt, radius * 0.12f, VSlimeVfx.HoleEmber * (0.95f * opacity), true);
            DrawTiltedDiskHalf(center, radius * 1.88f, radius * 0.30f, tilt, radius * 0.052f, HoleWhiteGold * (0.95f * opacity), true);
            GodDraw.RingStrip(GodDraw.SoftLine, center, radius * 1.006f, Math.Max(2.2f, radius * 0.014f), GodDraw.Add(HoleWhiteGold, 0.92f * opacity), 0f, MathHelper.TwoPi, HoleRingSegments);
            for (int k = 0; k < RippleCount; k++) {
                float phase = (time + k * RipplePeriod / (float)RippleCount) % RipplePeriod / RipplePeriod;
                float r = radius * (1.06f + 0.58f * phase);
                float fade = (1f - phase) * (1f - phase) * VSlimeDirector.Progress((int)(phase * 100f), 0, 8);
                float wobble = radius * 0.025f * (1f + phase);
                for (int i = 0; i <= RippleSegments; i++) {
                    float a = MathHelper.TwoPi * i / RippleSegments;
                    float rr = r + wobble * (MathF.Sin(a * 5f + time * 0.05f + k) + 0.6f * MathF.Sin(a * 9f - time * 0.07f));
                    ripplePoints[i] = center + a.ToRotationVector2() * rr;
                }
                Color ring = GodDraw.Add(Color.Lerp(HoleWhiteGold, VSlimeVfx.HoleEmber, phase), 0.7f * fade * opacity);
                float half = 2.8f + 4.5f * (1f - phase);
                GodDraw.Strip(GodDraw.SoftLine, ripplePoints, _ => half, _ => ring);
            }
            GodDraw.End();
        }

        /// <summary>开场流星彗头与长尾</summary>
        private void DrawMeteor(Vector2 center, float opacity) {
            Texture2D glow = GodDraw.Glow;
            GodDraw.BeginAdditive();
            for (int i = NPC.oldPos.Length - 1; i > 0; i--) {
                if (NPC.oldPos[i] == Vector2.Zero) {
                    continue;
                }
                float t = 1f - i / (float)NPC.oldPos.Length;
                Vector2 a = NPC.oldPos[i] + NPC.Size / 2f;
                Vector2 b = NPC.oldPos[i - 1] + NPC.Size / 2f;
                GodDraw.Line(a, b, 30f * t + 4f, GodDraw.Add(Color.Lerp(VSlimeVfx.VoidPurple, VSlimeVfx.Lavender, t), 0.8f * t * opacity), 0f);
                GodDraw.Line(a, b, 9f * t + 2f, GodDraw.Add(Color.White, t * opacity), 0f);
            }
            GodDraw.Centered(glow, center, GodDraw.Add(VSlimeVfx.VoidBright, 0.9f * opacity), 0f, 1.4f);
            GodDraw.Centered(GodDraw.Star, center, GodDraw.Add(Color.White, opacity), drawClock * 0.05f, 0.6f);
            GodDraw.End();
        }

        /// <summary>VDSingularity旋流盘(AlphaBlend预乘,缺失退回黑盘)</summary>
        internal static void DrawSwirl(Vector2 center, float half, float coreFraction, Color disk, Color hot, float spin, float opacity) {
            Effect shader = CEEffectAssets.VDSingularity?.Value;
            if (shader == null) {
                Texture2D disc = GodDraw.Disc;
                GodDraw.BeginAdditive();
                GodDraw.Centered(GodDraw.BloomRing, center, GodDraw.Add(disk, opacity), 0f, GodDraw.RingScale(half * 0.75f));
                GodDraw.End();
                Main.spriteBatch.Draw(disc, center - Main.screenPosition, null, Color.Black * opacity, 0f, disc.Size() / 2f, half * coreFraction * 2f / disc.Width, SpriteEffects.None, 0f);
                return;
            }
            Texture2D quad = CEUtils.getExtraTex("white");
            GraphicsDevice gd = Main.instance.GraphicsDevice;
            Main.spriteBatch.EnterShaderRegion(BlendState.AlphaBlend, shader);
            gd.Textures[1] = CEUtils.getExtraTex("TurbulentNoise");
            gd.SamplerStates[1] = SamplerState.LinearWrap;
            shader.Parameters["uTime"]?.SetValue(Main.GlobalTimeWrappedHourly);
            shader.Parameters["uColor"]?.SetValue(disk.ToVector3());
            shader.Parameters["uColor2"]?.SetValue(hot.ToVector3());
            shader.Parameters["uCoreRadius"]?.SetValue(coreFraction);
            shader.Parameters["uOpacity"]?.SetValue(opacity);
            shader.Parameters["uSpin"]?.SetValue(spin);
            shader.CurrentTechnique.Passes[0].Apply();
            Main.spriteBatch.Draw(quad, center - Main.screenPosition, null, Color.White, 0f, quad.Size() / 2f, half * 2f / quad.Width, SpriteEffects.None, 0f);
            Main.spriteBatch.ExitShaderRegion();
            gd.Textures[1] = null;
        }

        /// <summary>黑洞绘制(tint 0紫1白)</summary>
        internal static void DrawHole(Vector2 center, float radius, float tint, float opacity) {
            if (radius <= 1f) {
                return;
            }
            Color disk = Color.Lerp(VSlimeVfx.VoidBright, new Color(230, 236, 255), tint);
            Color hot = Color.Lerp(VSlimeVfx.Lavender, Color.White, tint);
            Texture2D glow = GodDraw.Glow;
            GodDraw.BeginAdditive();
            GodDraw.Centered(glow, center, GodDraw.Add(VSlimeVfx.VoidDeep, 0.8f * opacity), 0f, radius * 5.4f / glow.Width);
            GodDraw.End();
            DrawSwirl(center, radius / HoleCoreFraction, HoleCoreFraction, disk, hot, 1.4f, opacity);
            //视界边缘亮线标示判定边界
            GodDraw.BeginAdditive();
            GodDraw.RingStrip(GodDraw.SoftLine, center, radius, Math.Max(3f, radius * 0.035f), GodDraw.Add(hot, 0.85f * opacity), 0f, MathHelper.TwoPi, 64);
            GodDraw.End();
        }

        #endregion

        #region 挂件
        /// <summary>奇点星环、环身彗星、预警线与爆闪挂件</summary>
        private void DrawAttachments(VSlimeStateContext c, Vector2 center, float alpha) {
            bool halo = visHalo > 0.01f && Phase < VSlimeForm.DeathStar && wSlime > 0.3f;
            if (!halo && c.OrbitComets <= 0 && c.Pulse <= 0.01f && c.FanStrength <= 0.01f && c.MarkerStrength <= 0.01f && c.DashLine <= 0.01f) {
                return;
            }
            float time = drawClock / 60f;
            if (c.FanStrength > 0.01f || c.MarkerStrength > 0.01f || c.DashLine > 0.01f) {
                GodDraw.BeginAdditive();
                if (c.FanStrength > 0.01f) {
                    DrawFan(center, c.FanAngle, c.FanCount, c.FanStrength * alpha);
                }
                if (c.DashLine > 0.01f) {
                    float flicker = 0.75f + 0.25f * MathF.Sin(time * 22f);
                    GodDraw.Line(c.LockedPoint, c.LockedPoint2, 8f + 6f * c.DashLine, GodDraw.Add(VSlimeVfx.VoidBright, 0.75f * c.DashLine * flicker), 0.08f);
                    GodDraw.Line(c.LockedPoint, c.LockedPoint2, 2f, GodDraw.Add(Color.White, 0.85f * c.DashLine), 0.08f);
                }
                if (c.MarkerStrength > 0.01f) {
                    DrawMarker(c.MarkerPos, c.MarkerStrength, time);
                }
                GodDraw.End();
            }
            if (c.OrbitComets > 0) {
                Texture2D comet = CometTex;
                Rectangle frame = comet.Frame(1, 2, 0, 0);
                GodDraw.BeginAdditive();
                for (int i = VSlimeDirector.CometCount - c.OrbitComets; i < VSlimeDirector.CometCount; i++) {
                    Vector2 pos = center + CometOrbitOffset(i, StateTimer);
                    GodDraw.Centered(GodDraw.Glow, pos, GodDraw.Add(VSlimeVfx.StarBlue, 0.55f * alpha), 0f, 0.42f);
                }
                GodDraw.End();
                for (int i = VSlimeDirector.CometCount - c.OrbitComets; i < VSlimeDirector.CometCount; i++) {
                    Vector2 pos = center + CometOrbitOffset(i, StateTimer);
                    Main.spriteBatch.Draw(comet, pos - Main.screenPosition, frame, Color.White * alpha, time * 4f + i, frame.Size() / 2f, 1.3f * SizeScale, SpriteEffects.None, 0f);
                }
            }
            GodDraw.BeginAdditive();
            if (halo) {
                //奇点头顶白色十字星环
                float k = visHalo * alpha;
                Vector2 top = new Vector2(center.X, NPC.Top.Y - 54f * SizeScale + 4f * MathF.Sin(time * 3f));
                float ring = GodDraw.RingScale(70f * SizeScale);
                GodDraw.Centered(GodDraw.BloomRing, top, GodDraw.Add(Color.White, 0.9f * k), 0f, new Vector2(ring, ring * 0.3f));
                GodDraw.Centered(GodDraw.Star, top, GodDraw.Add(Color.White, k), 0f, new Vector2(0.55f, 0.85f) * SizeScale);
                GodDraw.Centered(GodDraw.ThinStar, top, GodDraw.Add(VSlimeVfx.Lavender, 0.8f * k), time * 0.8f, 0.5f * SizeScale);
            }
            if (c.Pulse > 0.01f) {
                Texture2D flash = GodDraw.Flash;
                GodDraw.Centered(flash, center, GodDraw.Add(Phase >= VSlimeForm.DeathStar ? Color.White : VSlimeVfx.Lavender, c.Pulse), 0f, (240f + 360f * c.Pulse) / flash.Width);
            }
            GodDraw.End();
        }

        /// <summary>星辰利箭扇形预警线(须在加法批次内调用)</summary>
        private static void DrawFan(Vector2 center, float angle, int count, float k) {
            for (int i = 0; i < count; i++) {
                Vector2 dir = (angle + MathHelper.TwoPi * i / count).ToRotationVector2();
                Vector2 from = center + dir * (60f * SizeScale);
                Vector2 to = center + dir * VSlimeDirector.ArrowLineLength;
                GodDraw.Line(from, to, 3f + 4f * k, GodDraw.Add(VSlimeVfx.VoidBright, 0.8f * k), 0.06f);
                GodDraw.Line(from, to, 1.2f, GodDraw.Add(Color.White, 0.9f * k), 0.06f);
            }
        }

        /// <summary>重力大跳落点标记(须在加法批次内调用)</summary>
        private static void DrawMarker(Vector2 at, float k, float time) {
            float shrink = 1f - 0.4f * k;
            float blink = 0.75f + 0.25f * MathF.Sin(time * 18f);
            GodDraw.RingStrip(GodDraw.SoftLine, at, 90f * shrink * SizeScale, 4f, GodDraw.Add(VSlimeVfx.Lavender, k * blink), time * 2f, MathHelper.TwoPi, 40);
            GodDraw.RingStrip(GodDraw.SoftLine, at, 54f * shrink * SizeScale, 2.5f, GodDraw.Add(Color.White, 0.7f * k), -time * 3f, MathHelper.TwoPi, 32);
            GodDraw.Centered(GodDraw.ThinStar, at, GodDraw.Add(Color.White, k), 0f, 0.4f * SizeScale);
        }

        private const int DeathRays = 28; //放射光芒道数
        private const float DeathRayReach = 1500f; //最长长度(px)
        private const int DeathGlints = 8; //微芒数
        private static readonly Vector2[] rayPoints = new Vector2[2];

        private static float Hash(int i) {
            float v = MathF.Sin(i * 12.9898f) * 43758.547f;
            return v - MathF.Floor(v);
        }

        /// <summary>尾杀全屏黑幕(放大两倍覆盖镜头缩放)</summary>
        private static void DrawBlackout(float k) {
            Rectangle area = new Rectangle(-Main.screenWidth / 2, -Main.screenHeight / 2, Main.screenWidth * 2, Main.screenHeight * 2);
            Main.spriteBatch.Draw(CEUtils.pixelTex, area, Color.Black * k);
        }

        /// <summary>尾杀放射白光(哈希稳定光芒+菱核+微芒,本体隐去仍绘)</summary>
        private void DrawFinaleCore(VSlimeStateContext c, Vector2 center) {
            float k = c.RayBurst;
            float open = GodDraw.EaseOut(k);
            float time = drawClock / 60f;
            GodDraw.BeginAdditive();
            GodDraw.Centered(GodDraw.Glow, center, GodDraw.Add(Color.White, 0.8f * k), 0f, 1.2f + 3.8f * open);
            for (int i = 0; i < DeathRays; i++) {
                float angle = MathHelper.TwoPi * (i + 0.5f * Hash(i + 50)) / DeathRays + time * 0.05f;
                float reach = DeathRayReach * (0.3f + 0.7f * Hash(i)) * open;
                float width = (4f + 10f * Hash(i + 100)) * (0.6f + 0.4f * k);
                rayPoints[0] = center;
                rayPoints[1] = center + angle.ToRotationVector2() * reach;
                GodDraw.Strip(GodDraw.SoftLine, rayPoints, t => width * (1f - t), t => GodDraw.Add(Color.White, k * (1f - 0.8f * t)));
            }
            GodDraw.Centered(GodDraw.ThinStar, center, GodDraw.Add(Color.White, k), 0f, new Vector2(1.1f, 2.6f) * (0.5f + 0.9f * open));
            GodDraw.Centered(GodDraw.ThinStar, center, GodDraw.Add(Color.White, k), MathHelper.PiOver2, new Vector2(0.8f, 1.7f) * (0.5f + 0.9f * open));
            for (int i = 0; i < DeathGlints; i++) {
                float a = MathHelper.TwoPi * Hash(i + 200);
                float r = 220f + 520f * Hash(i + 300);
                float twinkle = 0.5f + 0.5f * MathF.Sin(time * 6f + i * 1.9f);
                GodDraw.Centered(GodDraw.ThinStar, center + a.ToRotationVector2() * r * open, GodDraw.Add(Color.White, k * twinkle), 0f, 0.25f);
            }
            GodDraw.End();
        }

        /// <summary>环身第i只彗星相对偏移(按Timer旋转,与服务端出弹一致)</summary>
        public static Vector2 CometOrbitOffset(int index, int timer) {
            float angle = MathHelper.TwoPi * index / VSlimeDirector.CometCount + timer * 0.06f;
            float wobble = 1f + 0.08f * MathF.Sin(timer * 0.1f + index);
            return angle.ToRotationVector2() * (VSlimeDirector.CometOrbitRadius * SizeScale * wobble);
        }
        #endregion
    }
}
