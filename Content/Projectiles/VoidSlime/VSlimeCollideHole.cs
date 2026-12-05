using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using InnoVault;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using VoidSlimeNPC = CalamityEntropy.Content.NPCs.VoidSlime.VoidSlime;
using VSlimeScreenFx = CalamityEntropy.Content.NPCs.VoidSlime.VSlimeScreenFx;
using VSlimeVfx = CalamityEntropy.Content.NPCs.VoidSlime.VSlimeVfx;

namespace CalamityEntropy.Content.Projectiles.VoidSlime
{
    /// <summary>
    /// 黑洞对撞的一个黑洞:两颗相对枢轴点对称,先在枢轴两侧 40 格凝出,再绕枢轴极速转到终点方位,随即沿直线冲向枢轴撞在一起
    /// 枢轴存在 velocity 里(不用于移动),出生时是玩家的位置;转到最后 20 帧之前,枢轴每帧最多 9 像素追着最近的玩家走,之后锁死
    /// ai[0] 起始角,ai[1] 要转过的角度,ai[2] 0 或 1 表示哪一颗;两颗用同一套输入各自算,结果对称
    /// 锁死那一刻起对撞路线(终点方位上过枢轴的直线)亮出来,连冲撞共 36 帧;0 号负责撞击时的辉星和表现,1 号只陪着消失
    /// 伤害 200 / 400 / 600
    /// </summary>
    public class VSlimeCollideHole : VSlimeBatchedProjectile
    {
        private const float HitScale = 0.85f;
        private const float TrackSpeed = 9f;

        public override string Texture => CEUtils.WhiteTexPath;

        private static int Total => VSlimeDirector.CollideSpawn + VSlimeDirector.CollideOrbit + VSlimeDirector.CollideRush;
        private static int LockAt => VSlimeDirector.CollideSpawn + VSlimeDirector.CollideOrbit - VSlimeDirector.CollideWarn;
        private Vector2 Pivot => Projectile.velocity;
        private int Side => (int)Projectile.ai[2];
        private float Age => Projectile.localAI[0];
        private float FinalAngle => Projectile.ai[0] + Projectile.ai[1];
        internal override float CullMargin => VSlimeDirector.CollideDistance * 2f;

        public override void SetExtraDefaults() {
            Projectile.width = 100;
            Projectile.height = 100;
        }

        public override bool ShouldUpdatePosition() => false;

        private float AngleAt(float t) {
            float p = VSlimeDirector.Progress((int)t, VSlimeDirector.CollideSpawn, VSlimeDirector.CollideOrbit);
            return Projectile.ai[0] + Projectile.ai[1] * VSlimeDirector.Smooth(p) + Side * MathHelper.Pi;
        }

        private float RadiusAt(float t) {
            float p = VSlimeDirector.Progress((int)t, VSlimeDirector.CollideSpawn + VSlimeDirector.CollideOrbit, VSlimeDirector.CollideRush);
            return VSlimeDirector.CollideDistance * (1f - VSlimeDirector.EaseIn(p));
        }

        private float Grow => VSlimeDirector.EaseOut(VSlimeDirector.Progress((int)Age, 0, VSlimeDirector.CollideSpawn));

        public override void AI() {
            if (Projectile.localAI[1] == 0f) {
                Projectile.localAI[1] = 1f;
                Projectile.timeLeft = Total + 2;
            }
            Projectile.localAI[0]++;
            if (Age <= LockAt) {
                Player p = Main.player[Player.FindClosest(Pivot, 1, 1)];
                if (p.active && !p.dead) {
                    Vector2 to = p.Center - Pivot;
                    float d = to.Length();
                    if (d > 0.5f) {
                        Projectile.velocity += to / d * Math.Min(d, TrackSpeed);
                    }
                }
            }
            Projectile.Center = Pivot + AngleAt(Age).ToRotationVector2() * RadiusAt(Age);
            Lighting.AddLight(Projectile.Center, 0.5f, 0.3f, 0.8f);
            if (Age == VSlimeDirector.CollideSpawn && Side == 0) {
                VSlimeVfx.Cue("BlackholeSpawn", Pivot, 1.4f, 0.6f, 3);
            }
            if (Age >= Total) {
                if (Side == 0) {
                    Collide();
                }
                Projectile.Kill();
            }
        }

        /// <summary>撞在一起:白光、震屏,一圈 15 发辉星从撞击点炸开</summary>
        private void Collide() {
            Vector2 at = Pivot;
            if (!Main.dedServ) {
                VSlimeVfx.Burst(at, 3.2f, VSlimeVfx.VoidBright, Color.White);
                VSlimeVfx.Shake(at, 12f);
                VSlimeVfx.Flash(at, 0.25f);
                VSlimeVfx.Cue("blackholeEnd", at, 1.2f, 0.9f, 3);
            }
            if (VaultUtils.isClient) {
                return;
            }
            int type = ModContent.ProjectileType<VSlimeStar>();
            float offset = FinalAngle + MathHelper.Pi / VSlimeDirector.CollideBurst;
            for (int i = 0; i < VSlimeDirector.CollideBurst; i++) {
                Vector2 dir = (offset + MathHelper.TwoPi * i / VSlimeDirector.CollideBurst).ToRotationVector2();
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), at, dir * 3f, type, VoidSlimeNPC.ProjDamage(VSlimeDirector.DmgStar), 0f, Main.myPlayer,
                    VSlimeStar.ModeBurst, 1.05f, 14f);
            }
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            if (Grow < 0.8f) {
                return false;
            }
            return CircleHits(Projectile.Center, VSlimeDirector.CollideHoleRadius * HitScale, targetHitbox);
        }

        /// <summary>对撞路线:终点方位上过枢轴的那条直线,只由 0 号画</summary>
        internal override bool GetLine(out VSlimeLine line) {
            line = default;
            int lineFrom = LockAt;
            if (Side != 0 || Age < lineFrom) {
                return false;
            }
            Vector2 dir = (FinalAngle).ToRotationVector2();
            float reach = VSlimeDirector.CollideDistance + VSlimeDirector.CollideHoleRadius;
            float p = VSlimeDirector.Progress((int)Age, lineFrom, VSlimeDirector.CollideWarn);
            line = new VSlimeLine {
                Start = Pivot - dir * reach,
                End = Pivot + dir * reach,
                HalfWidth = 4f + 10f * p,
                Intensity = (0.5f + 0.5f * p) * (0.75f + 0.25f * MathF.Sin(Age * 1.6f)),
                Hue = 0.75f,
            };
            return true;
        }

        public override bool PreDraw(ref Color lightColor) {
            float r = VSlimeDirector.CollideHoleRadius * Grow;
            VoidSlimeNPC.DrawHole(Projectile.Center, r, 0f, Math.Min(1f, Grow * 1.4f));
            return false;
        }
    }

    /// <summary>
    /// 最终闪光:先是一片 40 度的彩虹扇形预警,从玩家方向偏 270 度处顺时针追向玩家;2.5 秒后白光一闪,爆发 40 度的白色扇形死光
    /// 死光每秒转 135 度,先顺时针 3 秒,1 秒内减速再反向加速到同样快,逆时针 3 秒,最后 50 帧收窄熄灭
    /// 蓄力时画面朝死兆星收拢吸暗,爆发那一拍死兆星周围局部反色;换向那 1 秒扇面轻微痉挛,伴着高频的电流声
    /// ai[0] 蓄力帧数,ai[1] 爆发那一拍权威端锁定的角 + 10(过线后各端从同一个角起转),ai[2] 本体下标
    /// 判定扇角比视觉窄 15%,痉挛只是画面;伤害 320 / 640 / 960,死于它用「中微子」那条死亡文本
    /// </summary>
    public class VSlimeFinalFlash : VSlimeHostileProjectile, NPCs.VoidSlime.IVSlimeAnnihilator
    {
        private const float LockMark = 10f;
        private const int Segments = 2;
        /// <summary>吸暗的峰值、反色的半径(世界像素)、痉挛的最大偏角(弧度)、电流声的间隔</summary>
        private const float VacuumPeak = 0.85f;
        private const float InvertRadius = 380f;
        private const float SpasmAngle = 0.03f;
        private const int ZapInterval = 6;

        public override string Texture => CEUtils.WhiteTexPath;

        private static int BeamFrames => VSlimeDirector.FlashSpinA + VSlimeDirector.FlashTurn + VSlimeDirector.FlashSpinB + VSlimeDirector.FlashFadeOut;
        private int Charge => Math.Max(30, (int)Projectile.ai[0]);
        private float Age => Projectile.localAI[0];
        private bool Firing => Age >= Charge;
        private bool Locked => Projectile.ai[1] != 0f;

        private static Asset<Effect> effect;
        private static Asset<Texture2D> noise;
        private static readonly Vector2[] wedge = new Vector2[Segments];
        private static readonly Vector2[] bolt = new Vector2[10];

        public override void SetStaticDefaults() {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = 8000;
        }

        public override void SetExtraDefaults() {
            Projectile.width = 40;
            Projectile.height = 40;
        }

        public override bool ShouldUpdatePosition() => false;

        /// <summary>开火后第 t 帧相对锁定角转过的角度,角速度的积分写成闭式:匀速、余弦换向、匀速反转、线性减到 0</summary>
        private static float Swept(float t) {
            float w = VSlimeDirector.FlashSpin;
            float a = VSlimeDirector.FlashSpinA;
            float turn = VSlimeDirector.FlashTurn;
            float b = VSlimeDirector.FlashSpinB;
            float fade = VSlimeDirector.FlashFadeOut;
            if (t <= a) {
                return w * t;
            }
            float s = w * a;
            if (t <= a + turn) {
                return s + w * turn / MathHelper.Pi * MathF.Sin(MathHelper.Pi * (t - a) / turn);
            }
            if (t <= a + turn + b) {
                return s - w * (t - a - turn);
            }
            float u = Math.Min(t - a - turn - b, fade);
            return s - w * b - w * (u - u * u / (2f * fade));
        }

        /// <summary>扇面强度:爆发 6 帧涨满,熄灭段收到 0</summary>
        private float Power => GodDraw.Span(Age, Charge, Charge + 6) * (1f - GodDraw.Span(Age, Charge + BeamFrames - VSlimeDirector.FlashFadeOut, Charge + BeamFrames));

        /// <summary>换向那 1 秒的权重,两头 0、角速度过零那一刻最大</summary>
        private float TurnWeight {
            get {
                float t = (Age - Charge - VSlimeDirector.FlashSpinA) / VSlimeDirector.FlashTurn;
                return t <= 0f || t >= 1f ? 0f : MathF.Sin(t * MathHelper.Pi);
            }
        }

        /// <summary>画面上的朝向:换向时叠两层正弦的小抖动,判定不吃它</summary>
        private float DrawRotation => Projectile.rotation + TurnWeight * SpasmAngle * MathF.Sin(Age * 1.9f) * (0.6f + 0.4f * MathF.Sin(Age * 0.7f));

        public override void AI() {
            if (Projectile.localAI[1] == 0f) {
                Projectile.localAI[1] = 1f;
                Projectile.timeLeft = Charge + BeamFrames + 4;
                Projectile.rotation = AimNearest();
                if (!Main.dedServ) {
                    VSlimeVfx.Cue("blackholeCharge", Projectile.Center, 0.85f, 1f, 2);
                    VSlimeVfx.Cue("lasercharge", Projectile.Center, 0.6f, 0.8f, 2);
                }
            }
            Projectile.localAI[0]++;
            var boss = OwnerBoss(Projectile.ai[2]);
            if (boss == null) {
                Projectile.Kill();
                return;
            }
            Projectile.Center = boss.NPC.Center;

            if (!Firing) {
                //预警扇从偏 270 度处顺时针追到玩家方向,蓄满时正好压在玩家身上
                float p = VSlimeDirector.Smooth(Age / Charge);
                Projectile.rotation = AimNearest() - MathHelper.Pi * 1.5f * (1f - p);
                float k = Age / Charge;
                VSlimeScreenFx.ReportVacuum(Projectile.Center, VacuumPeak * k * k);
            }
            if (Age == Charge) {
                if (!VaultUtils.isClient) {
                    Projectile.ai[1] = Projectile.rotation + LockMark;
                    Projectile.netUpdate = true;
                }
                if (!Main.dedServ) {
                    VSlimeVfx.Flash(Projectile.Center, 0.7f);
                    VSlimeVfx.SkyFlash(1f);
                    VSlimeVfx.Shake(Projectile.Center, 16f);
                    VSlimeScreenFx.FireInvert(Projectile.Center, InvertRadius);
                    VSlimeVfx.Cue("AshesBeam", Projectile.Center, 0.8f, 1f, 2);
                    SoundEngine.PlaySound(SoundID.Item122 with { Volume = 1f, Pitch = -0.4f }, Projectile.Center);
                }
            }
            if (Firing) {
                float baseAngle = Locked ? Projectile.ai[1] - LockMark : Projectile.rotation - Swept(Age - 1 - Charge);
                Projectile.rotation = baseAngle + Swept(Age - Charge);
                if (!Main.dedServ) {
                    float power = Power;
                    NPCs.VoidDestroyer.VDScreenFx.ReportLens(Projectile.Center, 0.07f * power, 520f);
                    if (Age % 8 == 0) {
                        VSlimeVfx.Shake(Projectile.Center, 3f * power);
                    }
                    if (TurnWeight > 0.05f && Age % ZapInterval == 0) {
                        SoundEngine.PlaySound(SoundID.Item93 with { Volume = 0.5f * TurnWeight, Pitch = Main.rand.NextFloat(0.3f, 0.8f), MaxInstances = 3 }, Projectile.Center);
                    }
                    Vector2 dir = Projectile.rotation.ToRotationVector2();
                    DelegateMethods.v3_1 = new Vector3(1f, 1f, 1.1f) * power;
                    Utils.PlotTileLine(Projectile.Center, Projectile.Center + dir * 1600f, 120f, DelegateMethods.CastLightOpen);
                }
            }
        }

        private float AimNearest() {
            Player p = Main.player[Player.FindClosest(Projectile.position, Projectile.width, Projectile.height)];
            return p.active && !p.dead ? (p.Center - Projectile.Center).ToRotation() : Projectile.rotation;
        }

        /// <summary>扇形判定:目标框中心与四角任一点落在收窄过的扇角里、且在射程内就算中</summary>
        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            if (!Firing || Power < 0.5f) {
                return false;
            }
            float half = VSlimeDirector.FlashSpread * 0.5f * VSlimeDirector.FlashHitShrink;
            Vector2 c = Projectile.Center;
            Span<Vector2> probes = stackalloc Vector2[5] {
                targetHitbox.Center.ToVector2(), targetHitbox.TopLeft(), targetHitbox.TopRight(), targetHitbox.BottomLeft(), targetHitbox.BottomRight()
            };
            foreach (Vector2 q in probes) {
                Vector2 d = q - c;
                float len = d.Length();
                if (len > 30f && len < VSlimeDirector.FlashLength && Math.Abs(MathHelper.WrapAngle(d.ToRotation() - Projectile.rotation)) <= half) {
                    return true;
                }
            }
            return false;
        }

        public override bool PreDraw(ref Color lightColor) {
            effect ??= ModContent.Request<Effect>("CalamityEntropy/Assets/Effects/VSlimeFinalFlash", AssetRequestMode.ImmediateLoad);
            noise ??= ModContent.Request<Texture2D>("CalamityEntropy/Content/NPCs/SunMoonGods/Sage/Fx/SageFogNoise", AssetRequestMode.ImmediateLoad);
            Effect fx = effect.Value;
            Vector2 origin = Projectile.Center;
            Vector2 dir = DrawRotation.ToRotationVector2();
            float length = VSlimeDirector.FlashLength;
            float tanHalf = MathF.Tan(VSlimeDirector.FlashSpread * 0.5f);
            float intensity = Firing ? Power : GodDraw.Span(Age, 0f, 12f) * (0.6f + 0.4f * Age / Charge);
            if (intensity <= 0.01f) {
                return false;
            }
            if (fx != null) {
                GraphicsDevice gd = Main.instance.GraphicsDevice;
                Main.spriteBatch.End();
                gd.Textures[1] = noise.Value;
                gd.SamplerStates[1] = SamplerState.LinearWrap;
                Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, fx,
                    Main.GameViewMatrix.TransformationMatrix);
                fx.CurrentTechnique = fx.Techniques[Firing ? "Beam" : "Warn"];
                fx.Parameters["uFlash"]?.SetValue(new Vector4(Main.GlobalTimeWrappedHourly, length, VSlimeDirector.FlashSpread, 0f));
                fx.CurrentTechnique.Passes[0].Apply();
                wedge[0] = origin;
                wedge[1] = origin + dir * length;
                Color color = Color.White * intensity;
                GodDraw.Strip(CEUtils.pixelTex, wedge, t => Math.Max(1f, t * length * tanHalf), _ => color);
                Main.spriteBatch.End();
                gd.Textures[1] = null;
                Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
            }
            if (Firing) {
                DrawEdgeLightning(origin, intensity);
            }
            DrawRoot(origin, intensity);
            return false;
        }

        /// <summary>扇面两条边上闪过的黑色雷电:每帧重掷的折线,真 alpha 的暗色带,压在白色射线上看得清</summary>
        private void DrawEdgeLightning(Vector2 origin, float power) {
            float half = VSlimeDirector.FlashSpread * 0.5f;
            GodDraw.BeginStraightAlpha();
            for (int side = -1; side <= 1; side += 2) {
                //平时每边每帧约一半概率闪一道,换向时几乎帧帧都闪
                if (Main.rand.NextFloat() > 0.45f + 0.45f * TurnWeight) {
                    continue;
                }
                float edge = DrawRotation + side * half * 0.97f;
                float from = Main.rand.NextFloat(120f, 900f);
                float span = Main.rand.NextFloat(300f, 700f);
                for (int i = 0; i < bolt.Length; i++) {
                    float d = from + span * i / (bolt.Length - 1);
                    float jitter = Main.rand.NextFloat(-1f, 1f) * (10f + d * 0.02f);
                    bolt[i] = origin + edge.ToRotationVector2() * d + (edge + MathHelper.PiOver2).ToRotationVector2() * jitter;
                }
                Color dark = GodDraw.Straight(new Color(6, 4, 12), 0.9f * power);
                GodDraw.Strip(GodDraw.FireStreak, bolt, t => 5f * MathF.Sin(t * MathHelper.Pi) + 1.5f, _ => dark);
            }
            GodDraw.End();
        }

        /// <summary>根部的聚能核:蓄力时越聚越亮,开火后是一团白热的光</summary>
        private void DrawRoot(Vector2 origin, float k) {
            float charge = Firing ? 1f : Age / Charge;
            GodDraw.BeginAdditive();
            GodDraw.Centered(GodDraw.Glow, origin, GodDraw.Add(Color.White, (0.4f + 0.6f * charge) * k), 0f, 0.5f + 0.6f * charge);
            GodDraw.Centered(GodDraw.Flash, origin, GodDraw.Add(Color.White, 0.8f * charge * k), Main.GlobalTimeWrappedHourly, 0.4f + 0.5f * charge);
            GodDraw.Centered(GodDraw.ThinStar, origin, GodDraw.Add(Color.White, k), 0f, 0.6f + 0.6f * charge);
            GodDraw.End();
        }
    }
}
