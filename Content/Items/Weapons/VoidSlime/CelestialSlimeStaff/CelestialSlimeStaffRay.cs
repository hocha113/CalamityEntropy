using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.VoidSlime;
using CalamityEntropy.Content.Projectiles.VoidDestroyer;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.CelestialSlimeStaff
{
    /// <summary>天体史莱姆图腾伽玛射线,无限穿透单次命中</summary>
    //ai[0]朝向(rad),ai[1]形态(1超新星/2奇点)
    public class CelestialSlimeStaffRay : ModProjectile
    {
        #region 调参旋钮
        public const float Length = 2400f;              //px(150格)
        public const int Lifetime = 20;                 //帧
        public const int DamageFrames = 14;             //有效伤帧
        public const int Size = 16;                     //根部占位(px)
        public const float WidthMult = 1.5f;
        public const float HitWidth = 28f * WidthMult;  //判定宽(px)
        public const float HalfWidth = 13f * WidthMult; //画面半宽(px)
        //深空鞘与湍流光束
        public const float SheathWidth = 2.6f;
        public const float SheathAlpha = 0.5f;
        public const float FlowWidth = 2.6f;
        public const float FlowOpacity = 0.85f;
        //边缘电弧光丝
        public const float ArcOffset = 1.25f;           //半宽倍数
        public const float ArcWobble = 0.35f;
        public const float ArcFrequency = 0.012f;       //rad/px
        public const float ArcSpeed = 14f;
        public const float ArcHalfWidth = 1.6f;         //px
        public const float ArcOpacity = 0.9f;
        public const int ArcPoints = 64;
        //节奏与叠层参数
        public const int IgniteFrames = 4;              //帧
        public const int FadeFrames = 8;                //帧
        public const float FadeMinWidth = 0.3f;
        public const float MinVisibleHalfWidth = 0.5f;  //px
        public const float ScrollSpeed = 0.05f;
        public const float StreakRepeat = 320f;         //px
        public const float OuterWidth = 2f;
        public const float OuterOpacity = 0.55f;
        public const float CapFraction = 0.05f;
        public const float BodyWidth = 1.2f;
        public const float BodyOpacity = 0.9f;
        public const float StreakInset = 0.1f;
        public const float StreakWidth = 1.1f;
        public const float StreakEdge = 0.02f;
        public const float StreakMinHalf = 2f;          //px
        public const float StreakOpacity = 0.5f;
        public const float RootGlowSize = 7f;           //半宽倍数
        public const float RootFlashOpacity = 0.6f;
        public const float RootFlashSpin = 0.05f;       //rad/帧
        public const float RootFlashScale = 0.4f;
        public const float CoreWidthDark = 0.6f;        //奇点黑芯
        public const float CoreWidthBright = 0.35f;     //超新星白芯
        public const float LightStrength = 0.6f;
        public const float SoundPitch = 1.3f;
        public const float SoundVolume = 0.45f;
        public const int SoundMaxInstances = 2;
        #endregion

        //配色(2奇点金/其他超新星蓝白)
        private static Color OuterColor(int form) => form == 2 ? new Color(255, 170, 40) : new Color(170, 205, 255);
        private static Color BodyColor(int form) => form == 2 ? new Color(255, 214, 110) : new Color(235, 244, 255);
        private static Color SheathColor(int form) => form == 2 ? new Color(40, 16, 26) : new Color(14, 16, 46);
        private static Color ArcColor(int form) => form == 2 ? new Color(255, 236, 170) : new Color(200, 230, 255);

        public override string Texture => CEUtils.WhiteTexPath;

        private int Form => (int)Projectile.ai[1];
        private int Age => Lifetime - Projectile.timeLeft;
        private Vector2 Direction => Projectile.ai[0].ToRotationVector2();
        private Vector2 End => Projectile.Center + Direction * Length;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = (int)Length;
            ProjectileID.Sets.MinionShot[Type] = true;
        }

        public override void SetDefaults() {
            Projectile.width = Projectile.height = Size;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Summon;
            Projectile.penetrate = -1;
            Projectile.timeLeft = Lifetime;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
        }

        public override bool ShouldUpdatePosition() => false;
        public override bool? CanDamage() => Age < DamageFrames ? null : false;

        public override void AI() {
            int slimeType = ModContent.ProjectileType<CelestialSlimeStaffSlime>();
            foreach (Projectile p in Main.ActiveProjectiles) {
                if (p.owner == Projectile.owner && p.type == slimeType) {
                    Projectile.Center = p.Center + new Vector2(0f, CelestialSlimeStaffSlime.TotemOffsetY);
                    break;
                }
            }
            if (Main.dedServ) {
                return;
            }
            if (Projectile.localAI[0] == 0f) {
                Projectile.localAI[0] = 1f;
                VSlimeVfx.Cue("void_laser", Projectile.Center, SoundPitch, SoundVolume, SoundMaxInstances);
            }
            DelegateMethods.v3_1 = BodyColor(Form).ToVector3() * LightStrength;
            Utils.PlotTileLine(Projectile.Center, End, HalfWidth * 2f, DelegateMethods.CastLight);
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            float point = 0f;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center, End, HitWidth, ref point);
        }

        //画序:深空鞘→湍流束→加法外晕与电弧→普通混合芯线
        public override bool PreDraw(ref Color lightColor) {
            float ignite = GodDraw.EaseOut(Age / (float)IgniteFrames);
            float fade = GodDraw.Span(Projectile.timeLeft, 0f, FadeFrames);
            float half = HalfWidth * ignite * MathHelper.Lerp(FadeMinWidth, 1f, fade);
            if (half <= MinVisibleHalfWidth) {
                return false;
            }
            Vector2 start = Projectile.Center;
            Vector2 end = End;
            Color outer = OuterColor(Form);
            Color body = BodyColor(Form);
            float scroll = Age * ScrollSpeed;

            List<Vector2> axis = new() { start, Vector2.Lerp(start, end, 0.25f), Vector2.Lerp(start, end, 0.75f), end };
            GodDraw.BeginStraightAlpha();
            GodDraw.Strip(CEUtils.getExtraTex("white"), axis, t => half * SheathWidth * MathF.Sqrt(MathF.Sin(MathHelper.Clamp(t, StreakEdge, 1f - StreakEdge) * MathHelper.Pi)),
                t => GodDraw.Straight(SheathColor(Form), SheathAlpha * fade));
            GodDraw.End();

            VDBeamDraw.Draw(start, Direction, Length, half * FlowWidth, outer, body, 1f, FlowOpacity * fade, Projectile.identity * 0.37f);

            GodDraw.BeginAdditive();
            GodDraw.Line(start, end, half * OuterWidth, GodDraw.Add(outer, OuterOpacity * fade), CapFraction);
            GodDraw.Line(start, end, half * BodyWidth, GodDraw.Add(body, BodyOpacity * fade), CapFraction);
            List<Vector2> points = new() { start, Vector2.Lerp(start, end, StreakInset), Vector2.Lerp(start, end, 1f - StreakInset), end };
            GodDraw.Strip(GodDraw.FireStreak, points, t => half * StreakWidth * MathF.Sin(MathHelper.Clamp(t, StreakEdge, 1f - StreakEdge) * MathHelper.Pi) + StreakMinHalf,
                t => GodDraw.Add(body, StreakOpacity * fade), -scroll, Length / StreakRepeat - scroll);
            GodDraw.Centered(GodDraw.Glow, start, GodDraw.Add(outer, fade), 0f, half * RootGlowSize / GodDraw.Glow.Width);
            GodDraw.Centered(GodDraw.Flash, start, GodDraw.Add(body, RootFlashOpacity * fade), Age * RootFlashSpin, RootFlashScale * ignite);
            DrawArcs(start, half, fade);
            GodDraw.End();

            GodDraw.BeginStraightAlpha();
            Color core = Form == 2 ? Color.Black : Color.White;
            GodDraw.Line(start, end, half * (Form == 2 ? CoreWidthDark : CoreWidthBright), core * fade, CapFraction, CEUtils.getExtraTex("white"));
            GodDraw.End();
            return false;
        }

        //边缘流动电弧光丝(须在加法批次内调用)
        private void DrawArcs(Vector2 start, float half, float fade) {
            Vector2 dir = Direction;
            Vector2 normal = new(-dir.Y, dir.X);
            float time = Main.GlobalTimeWrappedHourly * ArcSpeed;
            Color arc = ArcColor(Form);
            Vector2[] points = new Vector2[ArcPoints];
            for (int side = -1; side <= 1; side += 2) {
                for (int i = 0; i < ArcPoints; i++) {
                    float t = i / (float)(ArcPoints - 1);
                    float along = t * Length;
                    float taper = MathF.Sqrt(MathF.Sin(t * MathHelper.Pi));
                    float wobble = MathF.Sin(along * ArcFrequency + time * side + Projectile.identity) + 0.5f * MathF.Sin(along * ArcFrequency * 2.7f - time * 1.3f);
                    float offset = side * half * (ArcOffset + ArcWobble * wobble) * taper;
                    points[i] = start + dir * along + normal * offset;
                }
                GodDraw.Strip(GodDraw.SoftLine, points, t => ArcHalfWidth, t => GodDraw.Add(arc, ArcOpacity * fade * MathF.Sin(t * MathHelper.Pi)));
            }
        }
    }
}
