using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Core.Integrations.BossLog;
using InnoVault;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.VoidSlime
{
    /// <summary>
    /// 虚空史莱姆图鉴舞台:极光银河天幕下完整呈现三形态演进;
    /// 虚空果冻弹性大跳 → 星门黑洞坍缩升华奇点(白十字星环与绕转小辉星)→ 死兆星(VSlimeDeathStar 着色器与三层三维星环)
    /// </summary>
    internal sealed class VoidSlimePortraitActor : CEBossPortraitActor
    {
        public static VoidSlimePortraitActor Instance => instance ??= new VoidSlimePortraitActor();
        private static VoidSlimePortraitActor instance;

        private const string TexRoot = "CalamityEntropy/Content/NPCs/VoidSlime/";

        [VaultLoaden(TexRoot + "VoidSlime")]
        internal static Asset<Texture2D> VoidTex = null;
        [VaultLoaden(TexRoot + "VoidSlime_Singularity")]
        internal static Asset<Texture2D> SingularityTex = null;
        [VaultLoaden(TexRoot + "VoidSlime_Pale")]
        internal static Asset<Texture2D> PaleTex = null;
        [VaultLoaden("CalamityEntropy/Content/NPCs/SunMoonGods/Sage/Fx/SageFogNoise")]
        internal static Asset<Texture2D> FogNoise = null;

        private static Asset<Effect> portalFx;
        private static Asset<Effect> deathStarFx;

        private const float JellyScale = 1.02f;
        private const float SingularityScale = 0.94f;
        private const float DeathStarScale = 0.72f;
        private const float RingScale = 0.92f;
        private const float FloorY = 114f;  //一形态弹跳落点底边 Y(场景 px)
        private const int DeathStarPad = 8;
        private static readonly Vector4 DeathStarLook = new(2f, 12f, 6f, 0.25f);

        private const float CycleLength = 15.0f;
        private const float Act1End = 5.2f;
        private const float SingularitySwapAt = 6.05f;
        private const float Act2End = 9.7f;
        private const float DeathStarSwapAt = 10.45f;
        private const float Act3End = 14.3f;
        private const int TrailLen = 10;

        private enum Form { Void, Singularity, DeathStar }

        private readonly CEPortraitMotes motes = new();
        private readonly Vector2[] oldPos = new Vector2[TrailLen];
        private Vector2 pos;
        private Vector2 prevPos;
        private Form form;
        private float cycle;
        private float spring;
        private float springVel;
        private float bodyScaleMul;
        private float bodyGlow;
        private float haloAlpha;
        private float portalOpen;
        private Vector2 portalPos;
        private float vortexRadius;
        private float flashPulse;
        private float shockwave;
        private Vector2 shockCenter;
        private float starTimer;
        private bool leap1Kicked;
        private bool leap1Landed;
        private bool leap2Kicked;
        private bool leap2Landed;
        private bool swappedSingularity;
        private bool swappedDeathStar;
        private bool resetPortalFired;

        public override Vector2 SceneHalfSize => new(300f, 250f);

        public override CEBossLogTheme Theme => VoidSlimeLogTheme.Instance;

        private static Effect PortalEffect => Main.dedServ ? null
            : (portalFx ??= ModContent.Request<Effect>("CalamityEntropy/Assets/Effects/VSlimePortal", AssetRequestMode.ImmediateLoad)).Value;

        private static Effect DeathStarEffect => Main.dedServ ? null
            : (deathStarFx ??= ModContent.Request<Effect>("CalamityEntropy/Assets/Effects/VSlimeDeathStar", AssetRequestMode.ImmediateLoad)).Value;

        private VoidSlimePortraitActor() { }

        protected override void Reset() {
            motes.Clear();
            form = Form.Void;
            cycle = 0f;
            pos = new Vector2(-88f, FloorY);
            prevPos = pos;
            spring = 0f;
            springVel = 0.22f;
            bodyScaleMul = 1f;
            bodyGlow = 0f;
            haloAlpha = 0f;
            portalOpen = 0f;
            portalPos = Vector2.Zero;
            vortexRadius = 0f;
            flashPulse = 0f;
            shockwave = 0f;
            starTimer = 0f;
            leap1Kicked = leap1Landed = leap2Kicked = leap2Landed = false;
            swappedSingularity = swappedDeathStar = resetPortalFired = false;
            for (int i = 0; i < TrailLen; i++) {
                oldPos[i] = pos;
            }
        }

        protected override void Update(float dt) {
            float frames = dt * 60f;
            prevPos = pos;
            cycle += dt;
            if (cycle >= CycleLength) {
                cycle -= CycleLength;
                form = Form.Void;
                pos = new Vector2(-88f, FloorY);
                prevPos = pos;
                springVel = 0.3f;
                leap1Kicked = leap1Landed = leap2Kicked = leap2Landed = false;
                swappedSingularity = swappedDeathStar = resetPortalFired = false;
                for (int i = 0; i < TrailLen; i++) {
                    oldPos[i] = pos;
                }
            }

            float wantSquash = 0f;
            float wantScale = 1f;
            float wantGlow = 0f;
            float wantHalo = 0f;
            float wantPortal = 0f;
            float wantVortex = 0f;

            if (cycle < Act1End) {
                //第一幕:虚空果冻两段弹性大跳
                form = Form.Void;
                if (cycle < 0.7f) {
                    pos = new Vector2(-88f, FloorY);
                    wantSquash = 0.04f * MathF.Sin(Time * 5f);
                }
                else if (cycle < 1.1f) {
                    float k = (cycle - 0.7f) / 0.4f;
                    wantSquash = 0.3f * CEBossLogSkin.Ease(k);
                    wantGlow = 0.25f * k;
                }
                else if (cycle < 2.25f) {
                    if (!leap1Kicked) {
                        leap1Kicked = true;
                        springVel = -0.36f;
                        StarBurst(pos - new Vector2(0f, 32f), 14, VSlimeVfx.VoidBright, VSlimeVfx.StarGold);
                    }
                    float k = (cycle - 1.1f) / 1.15f;
                    pos = new Vector2(MathHelper.Lerp(-88f, 94f, k), FloorY - MathF.Sin(k * MathHelper.Pi) * 168f);
                    wantSquash = -0.18f * MathF.Sin(k * MathHelper.Pi);
                }
                else if (cycle < 3.05f) {
                    pos = new Vector2(94f, FloorY);
                    if (!leap1Landed) {
                        leap1Landed = true;
                        springVel = 0.38f;
                        TriggerShock(pos - new Vector2(0f, 18f));
                        StarBurst(pos - new Vector2(0f, 18f), 18, VSlimeVfx.VoidBright, VSlimeVfx.StarCore);
                    }
                    if (cycle > 2.7f) {
                        wantSquash = 0.28f * CEBossLogSkin.Ease((cycle - 2.7f) / 0.35f);
                    }
                }
                else if (cycle < 4.15f) {
                    if (!leap2Kicked) {
                        leap2Kicked = true;
                        springVel = -0.34f;
                        StarBurst(pos - new Vector2(0f, 30f), 12, VSlimeVfx.Lavender, VSlimeVfx.StarGold);
                    }
                    float k = (cycle - 3.05f) / 1.1f;
                    pos = new Vector2(MathHelper.Lerp(94f, 0f, k), FloorY - MathF.Sin(k * MathHelper.Pi) * 150f);
                    wantSquash = -0.16f * MathF.Sin(k * MathHelper.Pi);
                }
                else {
                    pos = new Vector2(0f, FloorY);
                    if (!leap2Landed) {
                        leap2Landed = true;
                        springVel = 0.34f;
                        TriggerShock(pos - new Vector2(0f, 18f));
                        StarBurst(pos - new Vector2(0f, 18f), 16, VSlimeVfx.VoidBright, VSlimeVfx.StarGold);
                    }
                }
            }
            else if (cycle < Act2End) {
                //第二幕:星门坍缩 → 奇点形态悬空与头顶白十字星环
                if (cycle < SingularitySwapAt) {
                    float k = (cycle - Act1End) / (SingularitySwapAt - Act1End);
                    portalPos = new Vector2(0f, 18f);
                    wantPortal = CEBossLogSkin.Ease(k);
                    wantVortex = 56f * MathF.Sin(k * MathHelper.Pi);
                    wantScale = 1f - 0.85f * CEBossLogSkin.Ease(MathHelper.Clamp((k - 0.2f) / 0.75f, 0f, 1f));
                    wantGlow = k;
                    pos = Vector2.Lerp(new Vector2(0f, FloorY), new Vector2(0f, 54f), CEBossLogSkin.Ease(k));
                    if (Main.rand.NextBool(2)) {
                        Vector2 from = portalPos + Main.rand.NextVector2CircularEdge(130f, 130f);
                        motes.Spawn(from, (portalPos - from) * 0.065f, new Vector2(2.4f, 2.4f), VSlimeVfx.Lavender, 0.35f, drag: 0.96f, additive: true);
                    }
                }
                else {
                    if (!swappedSingularity) {
                        swappedSingularity = true;
                        form = Form.Singularity;
                        pos = new Vector2(0f, 72f);
                        bodyScaleMul = 0.2f;
                        springVel = 0.3f;
                        flashPulse = 1f;
                        TriggerShock(new Vector2(0f, 18f));
                        StarBurst(new Vector2(0f, 18f), 26, VSlimeVfx.StarIce, Color.White);
                    }
                    float k = (cycle - SingularitySwapAt) / (Act2End - SingularitySwapAt);
                    Vector2 hover = new(MathF.Sin(Time * 0.9f) * 58f, 66f + MathF.Sin(Time * 1.9f) * 18f);
                    pos += (hover - pos) * MathHelper.Clamp(0.08f * frames, 0f, 1f);
                    wantHalo = 1f;
                    wantPortal = k < 0.25f ? 1f - k / 0.25f : 0f;
                    wantSquash = 0.05f * MathF.Sin(Time * 3.8f);
                }
            }
            else if (cycle < Act3End) {
                //第三幕:坍缩爆闪 → 死兆星形态与三层三维翻滚白星环
                if (cycle < DeathStarSwapAt) {
                    float k = (cycle - Act2End) / (DeathStarSwapAt - Act2End);
                    Vector2 target = new(0f, 4f);
                    pos += (target - pos) * MathHelper.Clamp(0.14f * frames, 0f, 1f);
                    wantVortex = 72f * MathF.Sin(k * MathHelper.Pi);
                    wantScale = 1f - 0.8f * CEBossLogSkin.Ease(k);
                    wantGlow = k;
                    wantHalo = 1f - k;
                    if (Main.rand.NextBool(2)) {
                        Vector2 from = pos + Main.rand.NextVector2CircularEdge(145f, 145f);
                        motes.Spawn(from, (pos - from) * 0.075f, new Vector2(2.6f, 2.6f), Color.White, 0.32f, drag: 0.96f, additive: true);
                    }
                }
                else {
                    if (!swappedDeathStar) {
                        swappedDeathStar = true;
                        form = Form.DeathStar;
                        pos = new Vector2(0f, -6f);
                        prevPos = pos;
                        bodyScaleMul = 0.25f;
                        springVel = 0.26f;
                        flashPulse = 1f;
                        TriggerShock(pos);
                        StarBurst(pos, 30, VSlimeVfx.StarGold, Color.White);
                        for (int i = 0; i < TrailLen; i++) {
                            oldPos[i] = pos;
                        }
                    }
                    float t = cycle - DeathStarSwapAt;
                    Vector2 target = new(MathF.Sin(t * 0.95f) * 84f, -8f + MathF.Sin(t * 1.9f) * 32f);
                    pos += (target - pos) * MathHelper.Clamp(0.08f * frames, 0f, 1f);
                    wantSquash = 0.04f * MathF.Sin(Time * 3.2f);
                    wantGlow = 0.2f + 0.15f * MathF.Sin(Time * 4f);
                }
            }
            else {
                //尾幕:星门开启收束回第一形态
                float k = (cycle - Act3End) / (CycleLength - Act3End);
                portalPos = pos;
                wantPortal = MathF.Sin(k * MathHelper.Pi);
                wantScale = 1f - CEBossLogSkin.Ease(k);
                wantGlow = k;
                if (!resetPortalFired && k > 0.55f) {
                    resetPortalFired = true;
                    flashPulse = 0.85f;
                    StarBurst(pos, 18, VSlimeVfx.VoidBright, Color.White);
                }
            }

            //与战斗端同参数的阻尼弹簧形变
            springVel += (wantSquash - spring) * VSlimeDirector.SpringStiffness * frames;
            springVel *= MathF.Pow(1f - VSlimeDirector.SpringDamping, frames);
            spring = MathHelper.Clamp(spring + springVel * frames, -0.55f, 0.65f);

            bodyScaleMul = MathHelper.Lerp(bodyScaleMul, wantScale, MathHelper.Clamp(0.2f * frames, 0f, 1f));
            bodyGlow = MathHelper.Lerp(bodyGlow, wantGlow, MathHelper.Clamp(0.18f * frames, 0f, 1f));
            haloAlpha = MathHelper.Lerp(haloAlpha, wantHalo, MathHelper.Clamp(0.14f * frames, 0f, 1f));
            portalOpen = MathHelper.Lerp(portalOpen, wantPortal, MathHelper.Clamp(0.22f * frames, 0f, 1f));
            vortexRadius = MathHelper.Lerp(vortexRadius, wantVortex, MathHelper.Clamp(0.2f * frames, 0f, 1f));
            flashPulse = MathF.Max(0f, flashPulse - dt * 1.8f);
            if (shockwave > 0f) {
                shockwave += dt * 1.35f;
                if (shockwave >= 1f) {
                    shockwave = 0f;
                }
            }

            for (int i = TrailLen - 1; i >= 1; i--) {
                oldPos[i] = oldPos[i - 1];
            }
            oldPos[0] = pos;

            //星尘微粒
            starTimer += dt;
            if (starTimer > 0.14f) {
                starTimer = 0f;
                Vector2 half = SceneHalfSize;
                Color c = form == Form.DeathStar
                    ? Main.hslToRgb(Main.rand.NextFloat(), 0.9f, 0.72f)
                    : Color.Lerp(VSlimeVfx.VoidBright, VSlimeVfx.AuroraTeal, Main.rand.NextFloat(0.45f));
                motes.Spawn(new Vector2(Main.rand.NextFloat(-half.X, half.X), half.Y + 6f),
                    new Vector2(Main.rand.NextFloat(-0.25f, 0.25f), -Main.rand.NextFloat(0.35f, 0.85f)),
                    new Vector2(Main.rand.NextFloat(1.4f, 2.6f), Main.rand.NextFloat(1.4f, 2.6f)),
                    c * 0.85f, Main.rand.NextFloat(3f, 5.5f), drag: 1f, additive: true);
            }
            motes.Update(frames);
        }

        private void TriggerShock(Vector2 at) {
            shockCenter = at;
            shockwave = 0.01f;
        }

        private void StarBurst(Vector2 at, int count, Color outer, Color core) {
            for (int i = 0; i < count; i++) {
                float ang = MathHelper.TwoPi * i / count + Main.rand.NextFloat(-0.08f, 0.08f);
                Vector2 dir = ang.ToRotationVector2();
                Color c = i % 3 == 0 ? core : outer;
                motes.Spawn(at + dir * 8f, dir * Main.rand.NextFloat(1.8f, 5.2f),
                    new Vector2(3.6f, 1.8f), c, Main.rand.NextFloat(0.45f, 0.95f), drag: 0.945f, rot: ang, additive: true);
            }
        }

        //绘制

        public override void Draw(SpriteBatch sb, in CEPortraitFrame frame) {
            DrawSky(sb, in frame);

            if (!frame.Masked && portalOpen > 0.02f) {
                DrawPortal(sb, in frame, portalPos, 86f * portalOpen, MathHelper.Clamp(portalOpen * 1.2f, 0f, 1f));
            }
            if (!frame.Masked && vortexRadius > 2f) {
                DrawVortex(sb, in frame, form == Form.DeathStar ? pos : new Vector2(0f, 18f), vortexRadius, MathHelper.Clamp(vortexRadius / 48f, 0f, 1f));
            }

            if (bodyScaleMul > 0.04f) {
                if (form == Form.DeathStar) {
                    DrawDeathStar(sb, in frame);
                }
                else {
                    DrawJelly(sb, in frame);
                }
            }

            if (!frame.Masked) {
                if (shockwave > 0.001f) {
                    float fade = 1f - shockwave;
                    float r = 24f + 195f * CEBossLogSkin.Ease(shockwave);
                    Color ringCol = form == Form.DeathStar ? Color.White : form == Form.Singularity ? VSlimeVfx.StarIce : VSlimeVfx.VoidBright;
                    CEPortraitDraw.Ellipse(sb, shockCenter, new Vector2(r, r * (form == Form.Void ? 0.45f : 1f)), 0f,
                        ringCol with { A = 0 } * (0.75f * fade), 5f * fade + 1f, 48);
                }
                if (flashPulse > 0.01f) {
                    Texture2D flash = GodDraw.Flash;
                    if (flash != null) {
                        Vector2 at = form == Form.DeathStar ? pos : new Vector2(pos.X, pos.Y - 48f);
                        sb.Draw(flash, at, null, Color.White with { A = 0 } * flashPulse, Time * 0.8f, flash.Size() * 0.5f,
                            (180f + 220f * flashPulse) / flash.Width, SpriteEffects.None, 0f);
                    }
                }
            }

            motes.Draw(sb, in frame);
        }

        /// <summary>虚空星海天幕:深空渐变 + 斜贯银河光带与暗尘带 + 两道紫青极光帘 + 繁星</summary>
        private void DrawSky(SpriteBatch sb, in CEPortraitFrame frame) {
            Vector2 half = frame.SceneHalf;
            CEPortraitDraw.VerticalGradient(sb, -half.X, half.X, -half.Y, half.Y,
                frame.Dim(VSlimeVfx.SkyTop), frame.Dim(VSlimeVfx.SkyHorizon), 24);
            if (frame.Masked) {
                return;
            }

            //斜贯银河:宽紫晕 + 亮芯 + 真 alpha 暗尘带 + 密星带
            Texture2D glow = CEExtraAssets.Glow;
            if (glow != null) {
                const float Ang = -0.42f;
                Vector2 mid = new(0f, -14f);
                sb.Draw(glow, mid, null, new Color(150, 80, 230) with { A = 0 } * 0.34f, Ang, glow.Size() * 0.5f,
                    new Vector2(820f / glow.Width, 220f / glow.Height), SpriteEffects.None, 0f);
                sb.Draw(glow, mid, null, new Color(236, 196, 255) with { A = 0 } * 0.24f, Ang, glow.Size() * 0.5f,
                    new Vector2(760f / glow.Width, 72f / glow.Height), SpriteEffects.None, 0f);
                sb.Draw(glow, mid + new Vector2(0f, 5f), null, new Color(8, 2, 18) * 0.5f, Ang, glow.Size() * 0.5f,
                    new Vector2(700f / glow.Width, 32f / glow.Height), SpriteEffects.None, 0f);

                Vector2 along = Ang.ToRotationVector2();
                Vector2 across = along.RotatedBy(MathHelper.PiOver2);
                for (int i = 0; i < 64; i++) {
                    float u = (CEPortraitDraw.Hash01(i, 2.3f) - 0.5f) * 620f;
                    float v = (CEPortraitDraw.Hash01(i, 5.9f) + CEPortraitDraw.Hash01(i, 8.7f) - 1f) * 58f;
                    Vector2 p = mid + along * u + across * v;
                    float tw = 0.5f + 0.5f * MathF.Sin(Time * 1.8f + i * 2.1f);
                    Color sc = Color.Lerp(VSlimeVfx.Lavender, Color.White, i % 5 * 0.25f) with { A = 0 };
                    CEPortraitDraw.Fill(sb, p, new Vector2(1.4f, 1.4f), sc * (0.28f + 0.5f * tw));
                }

                //两道极光帘:竖向柔和光柱沿正弦排开
                for (int c = 0; c < 2; c++) {
                    float drift = Time * (0.35f + 0.14f * c);
                    for (int i = 0; i < 20; i++) {
                        float u = i / 19f;
                        float x = MathHelper.Lerp(-half.X - 30f, half.X + 30f, u);
                        float wave = MathF.Sin(u * 5.2f + drift + c * 2.1f) * 26f + MathF.Sin(u * 11f - drift * 1.4f + c) * 10f;
                        float baseY = -half.Y * (0.22f - 0.22f * c) + wave;
                        float h = 135f + 35f * MathF.Sin(u * 15f + Time * 0.6f + c * 3f);
                        float shim = 0.55f + 0.45f * MathF.Sin(u * 19f - Time * 0.9f + c * 1.7f);
                        Color col = Color.Lerp(VSlimeVfx.AuroraViolet, VSlimeVfx.AuroraTeal, 0.28f + 0.28f * MathF.Sin(u * 7f + Time * 0.35f + c * 2.4f));
                        CEPortraitDraw.Glow(sb, new Vector2(x, baseY - h * 0.35f), new Vector2(72f, h), col * (0.16f * shim));
                    }
                }
            }

            //背景星野
            for (int i = 0; i < 52; i++) {
                float hx = CEPortraitDraw.Hash01(i, 3.3f);
                float hy = CEPortraitDraw.Hash01(i, 7.1f);
                Vector2 p = new(-half.X + hx * half.X * 2f, -half.Y + hy * half.Y * 2f);
                float tw = 0.55f + 0.45f * MathF.Sin(Time * (1.1f + hx * 1.4f) + i * 2.3f);
                Color c = Color.Lerp(VSlimeVfx.Lavender, Color.White, hy) with { A = 0 };
                if (i % 7 == 0) {
                    CEPortraitDraw.Star(sb, p, 2.5f + 1.8f * tw, c * (0.35f + 0.5f * tw));
                }
                else {
                    CEPortraitDraw.Fill(sb, p, new Vector2(1.2f + hy * 0.8f), c * (0.25f + 0.45f * tw));
                }
            }

            //一形态地平弱光带,柔光渐隐托住弹跳落点
            if (form == Form.Void) {
                CEPortraitDraw.Glow(sb, new Vector2(0f, FloorY + 10f), new Vector2(460f, 56f), VSlimeVfx.VoidPurple * 0.34f);
                CEPortraitDraw.Glow(sb, new Vector2(0f, FloorY + 2f), new Vector2(340f, 8f), VSlimeVfx.Lavender * 0.28f);
            }
        }

        private void DrawJelly(SpriteBatch sb, in CEPortraitFrame frame) {
            bool singularity = form == Form.Singularity;
            Texture2D tex = (singularity ? SingularityTex : VoidTex)?.Value;
            if (tex == null) {
                return;
            }
            float baseScale = (singularity ? SingularityScale : JellyScale) * bodyScaleMul;
            Vector2 scale = new Vector2(1f + spring * 0.55f, 1f - spring) * baseScale;
            Vector2 origin = new(tex.Width * 0.5f, tex.Height);
            Vector2 mid = pos - new Vector2(0f, tex.Height * scale.Y * 0.5f);
            Vector2 extent = new(tex.Width * scale.X, tex.Height * scale.Y);

            if (!frame.Masked) {
                //腾空残影
                float speed = Vector2.Distance(pos, prevPos);
                if (speed > 2.2f) {
                    float a = MathHelper.Clamp((speed - 2.2f) / 6f, 0f, 1f);
                    Color ghostCol = (singularity ? VSlimeVfx.Lavender : VSlimeVfx.VoidBright) with { A = 0 };
                    for (int i = TrailLen - 1; i >= 1; i--) {
                        float fade = 1f - i / (float)TrailLen;
                        sb.Draw(tex, oldPos[i], null, ghostCol * (0.3f * fade * a), 0f, origin, scale * (0.9f + 0.1f * fade), SpriteEffects.None, 0f);
                    }
                }
                CEPortraitDraw.Glow(sb, mid, extent * 1.9f, (singularity ? VSlimeVfx.Lavender : VSlimeVfx.VoidBright) * 0.42f);
                if (haloAlpha > 0.02f) {
                    CEPortraitDraw.Glow(sb, mid, extent * 2.3f, Color.White * (0.24f * haloAlpha));
                }
            }

            sb.Draw(tex, pos, null, frame.Tint(Color.White), 0f, origin, scale, SpriteEffects.None, 0f);

            if (!frame.Masked) {
                if (bodyGlow > 0.02f) {
                    sb.Draw(tex, pos, null, Color.White with { A = 0 } * (0.7f * bodyGlow), 0f, origin, scale, SpriteEffects.None, 0f);
                }
                //奇点头顶白色十字星环 + 绕转小辉星
                if (singularity && haloAlpha > 0.02f) {
                    Vector2 top = new(pos.X, pos.Y - tex.Height * scale.Y - 38f + 4f * MathF.Sin(Time * 3f));
                    Texture2D ring = CEExtraAssets.BloomRing;
                    if (ring != null) {
                        float rs = 56f * 2f / (ring.Width * GodDraw.BloomRingVisible);
                        sb.Draw(ring, top, null, Color.White with { A = 0 } * (0.85f * haloAlpha), 0f, ring.Size() * 0.5f, new Vector2(rs, rs * 0.3f), SpriteEffects.None, 0f);
                    }
                    Texture2D star = CEExtraAssets.StarTexture;
                    if (star != null) {
                        sb.Draw(star, top, null, Color.White with { A = 0 } * haloAlpha, 0f, star.Size() * 0.5f, new Vector2(0.22f, 0.34f), SpriteEffects.None, 0f);
                        sb.Draw(star, top, null, VSlimeVfx.Lavender with { A = 0 } * (0.75f * haloAlpha), Time * 0.8f, star.Size() * 0.5f, 0.2f, SpriteEffects.None, 0f);
                    }
                    for (int i = 0; i < 6; i++) {
                        float ang = Time * 1.15f + MathHelper.TwoPi * i / 6f;
                        Vector2 p = mid + new Vector2(MathF.Cos(ang) * 124f, MathF.Sin(ang) * 44f);
                        Color sc = VSlimeVfx.StarletColor(i % 3);
                        CEPortraitDraw.Glow(sb, p, 24f, sc * (0.55f * haloAlpha));
                        CEPortraitDraw.Star(sb, p, 5.5f, Color.White with { A = 0 } * (0.85f * haloAlpha), 1.4f);
                    }
                }
            }
        }

        private void DrawDeathStar(SpriteBatch sb, in CEPortraitFrame frame) {
            Texture2D tex = PaleTex?.Value;
            if (tex == null) {
                return;
            }
            float baseScale = DeathStarScale * bodyScaleMul;
            Vector2 scale = new Vector2(1f + spring * 0.4f, 1f - spring * 0.7f) * baseScale;

            if (!frame.Masked) {
                //彩虹移动尾迹
                for (int i = 1; i < TrailLen; i++) {
                    float t = 1f - i / (float)TrailLen;
                    Color hue = Main.hslToRgb((i * 0.09f + Time * 0.32f) % 1f, 1f, 0.62f) with { A = 0 };
                    CEPortraitDraw.Line(sb, oldPos[i - 1], oldPos[i], 28f * t * bodyScaleMul, hue * (0.45f * t));
                    CEPortraitDraw.Line(sb, oldPos[i - 1], oldPos[i], 9f * t * bodyScaleMul, Color.White with { A = 0 } * (0.45f * t));
                }
                DrawRings(sb, pos, false);
                CEPortraitDraw.Glow(sb, pos, tex.Width * baseScale * 3.1f, Color.White * (0.46f + 0.14f * MathF.Sin(Time * 3f)));
            }

            Effect fx = DeathStarEffect;
            Texture2D noise = FogNoise?.Value;
            if (!frame.Masked && fx != null && noise != null) {
                GraphicsDevice gd = sb.GraphicsDevice;
                sb.End();
                gd.Textures[1] = noise;
                gd.SamplerStates[1] = SamplerState.LinearWrap;
                CEBossPortraitStage.BeginShader(sb, in frame, fx);
                fx.Parameters["uBody"]?.SetValue(new Vector4(Time, MathHelper.Clamp(0.35f + bodyGlow, 0f, 1f), 1f / tex.Width, 1f / tex.Height));
                fx.Parameters["uLook"]?.SetValue(DeathStarLook);
                fx.CurrentTechnique.Passes[0].Apply();
                Rectangle src = new(-DeathStarPad, -DeathStarPad, tex.Width + DeathStarPad * 2, tex.Height + DeathStarPad * 2);
                sb.Draw(tex, pos, src, Color.White, 0f, src.Size() * 0.5f, scale, SpriteEffects.None, 0f);
                sb.End();
                gd.Textures[1] = null;
                CEBossPortraitStage.BeginAlpha(sb, in frame);
            }
            else {
                sb.Draw(tex, pos, null, frame.Tint(Color.White), 0f, tex.Size() * 0.5f, scale, SpriteEffects.None, 0f);
            }

            if (!frame.Masked) {
                DrawRings(sb, pos, true);
            }
        }

        /// <summary>三层三维翻滚白星环(按投影深度分前后半圈绘制,与战斗端 RingBasis 同式)</summary>
        private void DrawRings(SpriteBatch sb, Vector2 center, bool front) {
            float[] radii = VSlimeDirector.RingRadii;
            const int HalfSegs = 20;
            for (int r = 0; r < radii.Length; r++) {
                float radius = radii[r] * RingScale * bodyScaleMul;
                RingBasis(r, Time, out Vector2 u, out Vector2 v, out float depth);
                float from = (depth >= 0f) == front ? 0f : MathHelper.Pi;
                Color line = Color.White with { A = 0 } * (front ? 0.78f : 0.4f);
                Vector2 prev = center + (MathF.Cos(from) * u + MathF.Sin(from) * v) * radius;
                for (int i = 1; i <= HalfSegs; i++) {
                    float a = from + MathHelper.Pi * i / HalfSegs;
                    Vector2 next = center + (MathF.Cos(a) * u + MathF.Sin(a) * v) * radius;
                    CEPortraitDraw.Line(sb, prev, next, front ? 2.2f : 1.5f, line);
                    prev = next;
                }
                float spin = Time * (0.5f - 0.18f * r) * (r % 2 == 0 ? 1f : -1f);
                for (int s = 0; s < 6; s++) {
                    float a = spin + MathHelper.TwoPi * s / 6f + r;
                    if (MathF.Sin(a) * depth > 0f != front) {
                        continue;
                    }
                    Vector2 p = center + (MathF.Cos(a) * u + MathF.Sin(a) * v) * radius;
                    float sz = 4.2f + 1.5f * MathF.Sin(Time * 4f + s);
                    CEPortraitDraw.Star(sb, p, sz, Color.White with { A = 0 } * (front ? 0.95f : 0.55f), 1.3f);
                }
            }
        }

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

        private void DrawPortal(SpriteBatch sb, in CEPortraitFrame frame, Vector2 center, float radius, float opacity) {
            if (radius <= 2f || opacity <= 0.01f) {
                return;
            }
            Effect fx = PortalEffect;
            Texture2D noise = FogNoise?.Value;
            if (fx != null && noise != null) {
                float zoom = frame.Canvas.Width / (frame.SceneHalf.X * 2f);
                float pixels = radius * zoom * Main.UIScale;
                float turn = Time * 0.32f;
                fx.Parameters["uLook"]?.SetValue(new Vector4(Time, 1f, 1f, MathF.Max(1f, pixels / 1.5f)));
                fx.Parameters["uTurn"]?.SetValue(new Vector4(1f, MathF.Cos(turn), MathF.Sin(turn), 0f));

                GraphicsDevice gd = sb.GraphicsDevice;
                sb.End();
                gd.Textures[1] = noise;
                gd.SamplerStates[1] = SamplerState.LinearWrap;
                CEBossPortraitStage.BeginShader(sb, in frame, fx);
                fx.CurrentTechnique.Passes[0].Apply();
                sb.Draw(CEUtils.pixelTex, center, null, Color.White * opacity, 0f, new Vector2(0.5f), radius * 2.5f, SpriteEffects.None, 0f);
                sb.End();
                gd.Textures[1] = null;
                CEBossPortraitStage.BeginAlpha(sb, in frame);
                return;
            }
            CEPortraitDraw.Ellipse(sb, center, new Vector2(radius, radius), 0f, VSlimeVfx.VoidBright with { A = 0 } * opacity, 3f, 36);
        }

        private void DrawVortex(SpriteBatch sb, in CEPortraitFrame frame, Vector2 center, float radius, float opacity) {
            Effect shader = CEEffectAssets.VDSingularity?.Value;
            Texture2D noise = CEExtraAssets.TurbulentNoise;
            CEPortraitDraw.Glow(sb, center, radius * 4.2f, VSlimeVfx.VoidPurple * (0.55f * opacity));
            if (shader != null && noise != null) {
                GraphicsDevice gd = sb.GraphicsDevice;
                sb.End();
                gd.Textures[1] = noise;
                gd.SamplerStates[1] = SamplerState.LinearWrap;
                CEBossPortraitStage.BeginShader(sb, in frame, shader);
                shader.Parameters["uTime"]?.SetValue(Time);
                shader.Parameters["uColor"]?.SetValue(VSlimeVfx.VoidBright.ToVector3());
                shader.Parameters["uColor2"]?.SetValue(VSlimeVfx.Lavender.ToVector3());
                shader.Parameters["uCoreRadius"]?.SetValue(0.38f);
                shader.Parameters["uOpacity"]?.SetValue(opacity);
                shader.Parameters["uSpin"]?.SetValue(-1.6f);
                shader.CurrentTechnique.Passes[0].Apply();
                sb.Draw(CEUtils.pixelTex, center, null, Color.White, 0f, new Vector2(0.5f), radius * 4f, SpriteEffects.None, 0f);
                sb.End();
                gd.Textures[1] = null;
                CEBossPortraitStage.BeginAlpha(sb, in frame);
            }
        }
    }
}
