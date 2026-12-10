using CalamityEntropy.Content.Buffs;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.Aftermath.PlunderBlaze
{
    /// <summary>劫掠怒焰暗影火,仿原版喷火器AI与绘制,穿4敌递减并挂8秒虚空之火</summary>
    //ai[0]轮内序号(5的倍数播音效),localAI[0]已过更新次数
    public class PlunderBlazeFlame : ModProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.Flames;

        public const float Speed = 7f * 1.3f * RangeMult;   //px/更新
        public const float RangeMult = 1.33f;           //射程倍率(约832px)
        private const int Frames = 7;                   //竖排帧数
        private const int ExtraUpdates = 2;             //额外更新次数
        private const float SlowdownUpdates = 60f;      //减速淡出起点(更新)
        private const float LifeUpdates = 72f;          //总寿命(更新,合24帧)
        private const float Slowdown = 0.95f;           //减速与贴墙速度保留比
        private const int Size = 6;                     //撞墙边长(px)
        private const float InflateStart = 10f;         //判定外扩起点(px)
        private const float InflateEnd = 40f;           //判定外扩终点(px)
        private const int MaxHits = 4;                  //最大命中数
        private const float PierceFalloff = 0.85f;      //穿透伤害衰减比
        private const int IgnoredDefense = 30;          //无视防御
        private const int VoidFireFrames = 480;         //虚空之火(帧,8秒)
        private const float LethalMargin = 1.25f;       //致死判定倍率(补联机血量误差)
        private const int MarkFrames = 10;              //致死标记时长(帧)
        private const float SoundEveryShots = 5f;       //喷射声间隔发数
        private const float ShotPitch = -0.25f;
        private const float ShotPitchBand = 0.15f;
        private const int SoundInstances = 3;
        //粉尘参数(紫火把粉尘)
        private const float FlameDustChance = 0.25f;
        private const float FlameDustUntil = 50f;       //此前出火尘,此后出烟(更新)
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
        //分段配色与叠层绘制参数
        private const float BandIgnite = 0.1f;          //进度分段:淡入至点火色
        private const float BandCore = 0.2f;            //点火至核心色
        private const float BandCoreEnd = 0.35f;        //核心色终点
        private const float BandBody = 0.7f;            //核心至火身色
        private const float BandTail = 0.85f;           //火身至余烬色
        private const float AppearUntil = 0.2f;         //不透明度淡入终点
        private const float ScaleGrowStart = 0.2f;
        private const float ScaleGrowEnd = 0.5f;
        private const float ScaleMin = 0.25f;
        private const float FrameShiftStart = 0.5f;     //帧3至帧5渐变起点
        private const float FirstFrame = 3f;
        private const float LastFrame = 5f;
        private const float StretchUpdates = 20f;       //火团反向拉伸(更新)
        private const float StepNormal = 0.2f;          //常态叠层步长
        private const float StepLate = 0.175f;          //燃尽期密步长
        private const float StepLateAfter = 50f;        //切密步长阈值(更新)
        private const float SpinRate = 2f;              //叠层自转(rad/秒)
        private const float DeepAlphaBoost = 80f;       //外层A加成(0-255)
        private const float HaloOpacity = 0.25f;
        private const float OuterHaloLead = 0.5f;
        private const float InnerHaloLead = 0.2f;
        private const float InnerScale = 0.75f;
        private static readonly Color IgniteColor = new Color(140, 90, 255, 200);
        private static readonly Color CoreColor = new Color(90, 150, 255, 70);
        private static readonly Color BodyColor = new Color(150, 80, 255, 100);
        private static readonly Color TailColor = new Color(70, 40, 140, 100);
        private static readonly Color SmokeColor = new Color(60, 50, 80);
        private static readonly Vector3 LightRGB = new Vector3(0.45f, 0.25f, 0.8f); //RGB 0-1

        private ref float Life => ref Projectile.localAI[0];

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
            if (Life == 1f && !Main.dedServ && Projectile.ai[0] % SoundEveryShots == 0f) {
                SoundEngine.PlaySound(SoundID.Item34 with { Pitch = ShotPitch, PitchVariance = ShotPitchBand, MaxInstances = SoundInstances }, Projectile.Center);
            }
            //遇水熄灭
            if (Projectile.wet && !Projectile.lavaWet) {
                Projectile.Kill();
                return;
            }
            if (Life >= SlowdownUpdates) {
                Projectile.velocity *= Slowdown;
            }
            Lighting.AddLight(Projectile.Center, LightRGB * Utils.Remap(Life, SlowdownUpdates, LifeUpdates, 1f, 0f));
            SpawnDust();
        }

        private void SpawnDust() {
            float life = Life;
            if (life < FlameDustUntil && Main.rand.NextFloat() < FlameDustChance) {
                Vector2 position = Projectile.Center + Main.rand.NextVector2Circular(FlameDustRadius, FlameDustRadius) * Utils.Remap(life, 0f, LifeUpdates, FlameDustRadiusStart, 1f);
                Dust dust = Dust.NewDustDirect(position, DustBox, DustBox, DustID.PurpleTorch, Projectile.velocity.X * FlameDustInherit, Projectile.velocity.Y * FlameDustInherit, FlameDustAlpha);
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
            if (life >= FlameDustUntil && Main.rand.NextFloat() < SmokeChance) {
                Vector2 away = (Projectile.Center - Main.player[Projectile.owner].Center).SafeNormalize(Vector2.Zero).RotatedByRandom(SmokeSpread) * SmokeSpeed;
                Vector2 position = Projectile.Center + Main.rand.NextVector2Circular(SmokeRadius, SmokeRadius) - away * SmokeBackOffset;
                Dust smoke = Dust.NewDustDirect(position, DustBox, DustBox, DustID.Smoke, 0f, 0f, SmokeAlpha, SmokeColor);
                smoke.noGravity = true;
                smoke.velocity = away;
                smoke.scale *= Main.rand.NextFloat(SmokeScaleMin, SmokeScaleMax);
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

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers) {
            NPC victim = target.realLife >= 0 ? Main.npc[target.realLife] : target;
            if (!PlunderBlazeGlobalNPC.Eligible(victim)) {
                return;
            }
            //击杀在拥有者端结算、掉落在服务端;借AddBuff先于伤害包同步标记
            modifiers.ModifyHitInfo += (ref NPC.HitInfo hit) => {
                if (hit.InstantKill || hit.Damage * LethalMargin >= victim.life) {
                    victim.AddBuff(ModContent.BuffType<PlunderBlazeMark>(), MarkFrames);
                }
            };
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            target.AddBuff(ModContent.BuffType<VoidFire>(), VoidFireFrames);
            Projectile.damage = (int)(Projectile.damage * PierceFalloff);
        }

        public override bool PreDraw(ref Color lightColor) {
            float life = Life;
            float progress = Utils.Remap(life, 0f, LifeUpdates, 0f, 1f);
            if (progress >= 1f) {
                return false;
            }
            Texture2D texture = TextureAssets.Projectile[Type].Value;
            Rectangle frame = texture.Frame(1, Frames, 0, (int)Utils.Remap(progress, FrameShiftStart, 1f, FirstFrame, LastFrame));
            Vector2 origin = frame.Size() * 0.5f;
            float fade = Utils.Remap(life, SlowdownUpdates, LifeUpdates, 1f, 0f);
            float scale = Utils.Remap(progress, ScaleGrowStart, ScaleGrowEnd, ScaleMin, 1f) * Projectile.scale;
            float step = life > StepLateAfter ? StepLate : StepNormal;
            float appear = Utils.Remap(progress, 0f, AppearUntil, 0f, 1f);
            Color band = BandColor(progress);
            Vector2 back = Projectile.velocity * -Math.Min(life, StretchUpdates);
            Vector2 center = Projectile.Center - Main.screenPosition;
            float time = Main.GlobalTimeWrappedHourly;
            //从尾到头叠双层旋转火团,外暗实内亮小
            for (int pass = 0; pass < 2; pass++) {
                for (float k = 1f; k >= 0f; k -= step) {
                    float weight = (1f - k) * appear;
                    Vector2 position = center + back * k;
                    Color color = band * weight;
                    float spin = 1f / step * (k + 1f) * time * SpinRate;
                    float spinA = Projectile.rotation + k * MathHelper.PiOver2 + spin;
                    float spinB = Projectile.rotation - k * MathHelper.PiOver2 - spin;
                    if (pass == 0) {
                        color.G /= 2;
                        color.A = (byte)Math.Min(color.A + DeepAlphaBoost * weight, 255f);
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

        private static Color BandColor(float progress) {
            if (progress < BandIgnite) {
                return Color.Lerp(Color.Transparent, IgniteColor, Utils.GetLerpValue(0f, BandIgnite, progress, true));
            }
            if (progress < BandCore) {
                return Color.Lerp(IgniteColor, CoreColor, Utils.GetLerpValue(BandIgnite, BandCore, progress, true));
            }
            if (progress < BandCoreEnd) {
                return CoreColor;
            }
            if (progress < BandBody) {
                return Color.Lerp(CoreColor, BodyColor, Utils.GetLerpValue(BandCoreEnd, BandBody, progress, true));
            }
            if (progress < BandTail) {
                return Color.Lerp(BodyColor, TailColor, Utils.GetLerpValue(BandBody, BandTail, progress, true));
            }
            return Color.Lerp(TailColor, Color.Transparent, Utils.GetLerpValue(BandTail, 1f, progress, true));
        }
    }
}
