using CalamityEntropy.Content.Items.Weapons.VoidSlime.EventHorizon;
using CalamityEntropy.Content.Particles;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.BossLoot.Moonrise
{
    /// <summary>月上梢头火焰(弦月白焰/满月蓝焰),穿5敌递减,无视35防御</summary>
    //ai[0]0白焰/1蓝焰,ai[1]序号(5倍数播音效),localAI[0]更新次数
    public class MoonriseFlame : ModProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.Flames;

        public const int VariantWhite = 0;              //ai[0]白焰
        public const int VariantBlue = 1;               //ai[0]蓝焰
        private const int Frames = 7;                   //竖排帧数
        private const int ExtraUpdates = 2;             //额外更新次数
        private const float SlowdownUpdates = 60f;      //减速淡出起点(更新)
        private const float LifeUpdates = 72f;          //总寿命(更新,合24帧)
        private const float Slowdown = 0.95f;           //减速与贴墙速度保留比
        private const int Size = 6;                     //撞墙边长(px)
        private const float InflateStart = 10f;         //判定外扩起点(px)
        private const float InflateEnd = 40f;           //判定外扩终点(px)
        private const int MaxHits = 5;                  //最大命中数
        private const float PierceFalloff = 0.9f;       //穿透伤害衰减比
        private const int IgnoredDefense = 35;          //无视防御
        private const float SoundEveryShots = 5f;       //喷射声间隔发数
        private const float ShotPitchBand = 0.15f;
        private const int SoundInstances = 3;
        //白/蓝火把粉尘与烟尘参数(蓝焰不出烟)
        private const float FlameDustChance = 0.25f;
        private const float FlameDustUntil = 50f;       //白焰切烟阈值(更新)
        private const float FlameDustRadius = 60f;      //火尘散布半径(px)
        private const float FlameDustRadiusStart = 0.5f;
        private const int DustBox = 4;                  //粉尘生成框(px)
        private const float FlameDustInherit = 0.2f;
        private const int FlameDustAlpha = 100;
        private const int BigDustOneIn = 4;             //无重力大火苗概率分母
        private const float BigDustScale = 4.5f;
        private const float BigDustSpeed = 2.4f;
        private const float SmallDustScale = 2.25f;
        private const float SmallDustSpeed = 1.2f;
        private const float DustFollowFade = 45f;       //跟随衰减周期(更新)
        private const float DustFollowRamp = 6f;        //跟随爬升周期(更新)
        private const float DustFollowMin = 0.1f;
        private const float SmokeChance = 0.5f;
        private const float SmokeRadius = 50f;          //烟散布半径(px)
        private const float SmokeSpeed = 7f;            //烟飘散速度(px/帧)
        private const float SmokeSpread = MathHelper.Pi / 16f;  //烟随机偏转(rad)
        private const float SmokeBackOffset = 2f;       //烟生成回退帧数
        private const int SmokeAlpha = 150;
        private const float SmokeScaleMin = 1.1f;
        private const float SmokeScaleMax = 1.3f;
        private const float SmokeRise = 0.3f;           //烟上浮速度(px/帧),经customData传递
        private const float SmokeRiseBand = 0.15f;
        //分段配色与叠层绘制(白焰双层,蓝焰单层变帧)
        private const float BandIgnite = 0.1f;          //进度分段:淡入至点火色
        private const float BandCore = 0.2f;            //点火至核心色
        private const float BandCoreEnd = 0.35f;        //核心色终点
        private const float BandBody = 0.7f;            //核心至火身色
        private const float BandTail = 0.85f;           //火身至余烬色
        private const float AppearUntil = 0.2f;         //不透明度淡入终点
        private const float ScaleGrowStart = 0.2f;
        private const float ScaleGrowEnd = 0.5f;
        private const float ScaleMin = 0.25f;
        private const int WhiteFrame = 3;               //白焰固定第3帧
        private const float FrameShiftStart = 0.5f;     //蓝焰帧3至帧5渐变起点
        private const float FirstFrame = 3f;
        private const float LastFrame = 5f;
        private const float StretchUpdates = 20f;       //火团反向拉伸(更新)
        private const float StepNormal = 0.2f;          //常态叠层步长
        private const float StepLate = 0.175f;          //燃尽期密步长
        private const float StepLateAfter = 50f;        //切密步长阈值(更新)
        private const float SpinRate = 2f;              //叠层自转(rad/秒)
        private const float DeepAlphaBoost = 80f;       //白焰外层A加成(0-255)
        private const float HaloOpacity = 0.25f;
        private const float OuterHaloLead = 0.5f;
        private const float InnerHaloLead = 0.2f;
        private const float InnerScale = 0.75f;
        //实心深焰底层与沿途火星
        private const float DeepScale = 0.85f;
        private const float DeepFrom = 0.12f;           //深焰进出进度区间
        private const float DeepFull = 0.3f;
        private const float DeepUntil = 0.8f;
        private const float EmberChance = 0.04f;        //每更新概率(3次/帧)
        private const float EmberSpeed = 0.45f;
        private const float EmberScale = 0.035f;
        private const int EmberLife = 18;               //帧
        private static readonly Color[] DeepColor = { new Color(52, 64, 118, 200), new Color(26, 30, 96, 210) };
        private static readonly Color EmberGold = new Color(255, 214, 130);
        private static readonly Color[] EmberMoon = { new Color(214, 236, 255), new Color(120, 150, 255) };
        //按ai[0]索引:前白焰后蓝焰
        private static readonly Color[] IgniteColor = { new Color(210, 230, 255, 200), new Color(115, 150, 253, 200) };
        private static readonly Color[] CoreColor = { new Color(255, 255, 255, 70), new Color(170, 204, 255, 70) };
        private static readonly Color[] BodyColor = { new Color(170, 204, 255, 100), new Color(88, 104, 238, 100) };
        private static readonly Color[] TailColor = { new Color(122, 132, 152, 100), new Color(50, 67, 217, 100) };
        private static readonly Vector3[] LightRGB = { new Vector3(0.6f, 0.65f, 0.75f), new Vector3(0.2f, 0.3f, 0.85f) }; //RGB 0-1
        private static readonly int[] FlameDust = { DustID.WhiteTorch, DustID.BlueTorch };
        private static readonly float[] ShotPitch = { 0.2f, -0.15f };   //喷射音高(白尖蓝沉)
        private static readonly Vector3 WhiteOuterTint = new Vector3(0.6f, 0.8f, 1f);  //白焰外层RGB保留比(偏蓝)
        private static readonly Color SmokeColor = new Color(130, 140, 165);
        private static readonly float TravelPerSpeed = TravelFactor();         //全寿命位移倍率(约67.7)

        private ref float Life => ref Projectile.localAI[0];
        private int Variant => Projectile.ai[0] == VariantBlue ? VariantBlue : VariantWhite;

        /// <summary>按射程reach(px)反算初速(px/更新)</summary>
        public static float SpeedForReach(float reach) {
            return Math.Max(reach - InflateEnd - Size * 0.5f, 0f) / TravelPerSpeed;
        }

        //模拟AI推进求总位移倍率
        private static float TravelFactor() {
            float total = 0f;
            float speed = 1f;
            for (float life = 1f; life < LifeUpdates; life++) {
                if (life >= SlowdownUpdates) {
                    speed *= Slowdown;
                }
                total += speed;
            }
            return total;
        }

        public override void SetStaticDefaults() {
            Main.projFrames[Type] = Frames;
        }

        public override void SetDefaults() {
            Projectile.width = Size;
            Projectile.height = Size;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.penetrate = MaxHits;
            Projectile.tileCollide = true;
            Projectile.extraUpdates = ExtraUpdates;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.ArmorPenetration = IgnoredDefense;
        }

        public override void AI() {
            Life++;
            if (Life >= LifeUpdates) {
                Projectile.Kill();
                return;
            }
            int variant = Variant;
            if (Life == 1f && !Main.dedServ && Projectile.ai[1] % SoundEveryShots == 0f) {
                SoundEngine.PlaySound(SoundID.Item34 with { Pitch = ShotPitch[variant], PitchVariance = ShotPitchBand, MaxInstances = SoundInstances }, Projectile.Center);
            }
            //遇水熄灭
            if (Projectile.wet && !Projectile.lavaWet) {
                Projectile.Kill();
                return;
            }
            if (Life >= SlowdownUpdates) {
                Projectile.velocity *= Slowdown;
            }
            Lighting.AddLight(Projectile.Center, LightRGB[variant] * Utils.Remap(Life, SlowdownUpdates, LifeUpdates, 1f, 0f));
            SpawnDust(variant);
        }

        private void SpawnDust(int variant) {
            float life = Life;
            bool white = variant == VariantWhite;
            if (!Main.dedServ && life < SlowdownUpdates && Main.rand.NextFloat() < EmberChance) {
                Vector2 velocity = Projectile.velocity.RotatedByRandom(0.6f) * EmberSpeed;
                PRTLoader.NewParticle<PRT_GlowSpark>(Projectile.Center + Main.rand.NextVector2Circular(16f, 16f), velocity, Main.rand.NextBool(3) ? EmberGold : EmberMoon[variant], EmberScale)
                    .Configure(1f, true, PRTDrawModeEnum.AdditiveBlend, velocity.ToRotation(), EmberLife);
            }
            if (life < (white ? FlameDustUntil : SlowdownUpdates) && Main.rand.NextFloat() < FlameDustChance) {
                Vector2 position = Projectile.Center + Main.rand.NextVector2Circular(FlameDustRadius, FlameDustRadius) * Utils.Remap(life, 0f, LifeUpdates, FlameDustRadiusStart, 1f);
                Dust dust = Dust.NewDustDirect(position, DustBox, DustBox, FlameDust[variant], Projectile.velocity.X * FlameDustInherit, Projectile.velocity.Y * FlameDustInherit, FlameDustAlpha);
                if (Main.rand.NextBool(BigDustOneIn)) {
                    dust.noGravity = true;
                    dust.scale *= BigDustScale;
                    dust.velocity *= BigDustSpeed;
                }
                else {
                    dust.scale *= SmallDustScale;
                    dust.velocity *= SmallDustSpeed;
                }
                dust.velocity += Projectile.velocity * Utils.Remap(life, 0f, DustFollowFade, 1f, DustFollowMin) * Utils.Remap(life, 0f, DustFollowRamp, DustFollowMin, 1f);
            }
            if (white && life >= FlameDustUntil && Main.rand.NextFloat() < SmokeChance) {
                Vector2 away = (Projectile.Center - Main.player[Projectile.owner].Center).SafeNormalize(Vector2.Zero).RotatedByRandom(SmokeSpread) * SmokeSpeed;
                Vector2 position = Projectile.Center + Main.rand.NextVector2Circular(SmokeRadius, SmokeRadius) - away * SmokeBackOffset;
                Dust smoke = Dust.NewDustDirect(position, DustBox, DustBox, DustID.Smoke, 0f, 0f, SmokeAlpha, SmokeColor);
                smoke.noGravity = true;
                smoke.velocity = away;
                smoke.scale *= Main.rand.NextFloat(SmokeScaleMin, SmokeScaleMax);
                smoke.customData = -(SmokeRise + SmokeRiseBand * Main.rand.NextFloat());
            }
        }

        public override void ModifyDamageHitbox(ref Rectangle hitbox) {
            int inflate = (int)Utils.Remap(Life, 0f, LifeUpdates, InflateStart, InflateEnd);
            hitbox.Inflate(inflate, inflate);
        }

        //隔墙不可命中
        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            if (!projHitbox.Intersects(targetHitbox)) {
                return false;
            }
            return Collision.CanHit(Projectile.Center, 0, 0, targetHitbox.Center.ToVector2(), 0, 0);
        }

        //撞墙保速拉开火团,退回位置停在墙前燃尽
        public override bool OnTileCollide(Vector2 oldVelocity) {
            Projectile.velocity = oldVelocity * Slowdown;
            Projectile.position -= Projectile.velocity;
            return false;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            target.AddBuff(ModContent.BuffType<DeepSpaceFrostbite>(), MoonriseStickyFlame.DebuffFrames);
            Projectile.damage = (int)(Projectile.damage * PierceFalloff);
        }

        public override bool PreDraw(ref Color lightColor) {
            float life = Life;
            float progress = Utils.Remap(life, 0f, LifeUpdates, 0f, 1f);
            if (progress >= 1f) {
                return false;
            }
            int variant = Variant;
            bool white = variant == VariantWhite;
            Texture2D texture = TextureAssets.Projectile[Type].Value;
            Rectangle frame = texture.Frame(1, Frames, 0, white ? WhiteFrame : (int)Utils.Remap(progress, FrameShiftStart, 1f, FirstFrame, LastFrame));
            Vector2 origin = frame.Size() * 0.5f;
            float fade = Utils.Remap(life, SlowdownUpdates, LifeUpdates, 1f, 0f);
            float scale = Utils.Remap(progress, ScaleGrowStart, ScaleGrowEnd, ScaleMin, 1f) * Projectile.scale;
            float step = life > StepLateAfter ? StepLate : StepNormal;
            float appear = Utils.Remap(progress, 0f, AppearUntil, 0f, 1f);
            Color band = BandColor(progress, variant);
            Vector2 back = Projectile.velocity * -Math.Min(life, StretchUpdates);
            Vector2 center = Projectile.Center - Main.screenPosition;
            float time = Main.GlobalTimeWrappedHourly;
            //实心深焰底层
            float deep = Utils.GetLerpValue(DeepFrom, DeepFull, progress, true) * Utils.GetLerpValue(1f, DeepUntil, progress, true) * fade;
            if (deep > 0.01f) {
                for (float k = 1f; k >= 0f; k -= step * 2f) {
                    Main.EntitySpriteDraw(texture, center + back * k, frame, DeepColor[variant] * ((1f - k) * deep), Projectile.rotation + k, origin, scale * DeepScale, SpriteEffects.None);
                }
            }
            //从尾到头叠旋转火团(白焰外暗实内亮小)
            int passes = white ? 2 : 1;
            for (int pass = 0; pass < passes; pass++) {
                for (float k = 1f; k >= 0f; k -= step) {
                    float weight = (1f - k) * appear;
                    Vector2 position = center + back * k;
                    Color color = band * weight;
                    float spin = 1f / step * (k + 1f) * time * SpinRate;
                    float spinA = Projectile.rotation + k * MathHelper.PiOver2 + spin;
                    float spinB = Projectile.rotation - k * MathHelper.PiOver2 - spin;
                    if (pass == 0) {
                        if (white) {
                            color = new Color((int)(color.R * WhiteOuterTint.X), (int)(color.G * WhiteOuterTint.Y), (int)(color.B * WhiteOuterTint.Z), (int)Math.Min(color.A + DeepAlphaBoost * weight, 255f));
                        }
                        Main.EntitySpriteDraw(texture, position + back * step * OuterHaloLead, frame, color * (fade * HaloOpacity), spinA + MathHelper.PiOver4, origin, scale, SpriteEffects.None);
                        Main.EntitySpriteDraw(texture, position, frame, color * fade, spinB, origin, scale, SpriteEffects.None);
                    }
                    else {
                        Main.EntitySpriteDraw(texture, position + back * step * InnerHaloLead, frame, color * (fade * HaloOpacity), spinA + MathHelper.PiOver2, origin, scale * InnerScale, SpriteEffects.None);
                        Main.EntitySpriteDraw(texture, position, frame, color * fade, spinB + MathHelper.PiOver2, origin, scale * InnerScale, SpriteEffects.None);
                    }
                }
            }
            return false;
        }

        private static Color BandColor(float progress, int variant) {
            if (progress < BandIgnite) {
                return Color.Lerp(Color.Transparent, IgniteColor[variant], Utils.GetLerpValue(0f, BandIgnite, progress, true));
            }
            if (progress < BandCore) {
                return Color.Lerp(IgniteColor[variant], CoreColor[variant], Utils.GetLerpValue(BandIgnite, BandCore, progress, true));
            }
            if (progress < BandCoreEnd) {
                return CoreColor[variant];
            }
            if (progress < BandBody) {
                return Color.Lerp(CoreColor[variant], BodyColor[variant], Utils.GetLerpValue(BandCoreEnd, BandBody, progress, true));
            }
            if (progress < BandTail) {
                return Color.Lerp(BodyColor[variant], TailColor[variant], Utils.GetLerpValue(BandBody, BandTail, progress, true));
            }
            return Color.Lerp(TailColor[variant], Color.Transparent, Utils.GetLerpValue(BandTail, 1f, progress, true));
        }
    }
}
