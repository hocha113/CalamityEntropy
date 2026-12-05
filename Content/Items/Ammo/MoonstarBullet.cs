using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Ammo
{
    public class MoonstarBullet : ModItem
    {
        public override void SetStaticDefaults() {
            Item.ResearchUnlockCount = 99;
        }

        public override void SetDefaults() {
            Item.damage = 16;
            Item.DamageType = DamageClass.Ranged;
            Item.width = 10;
            Item.height = 28;
            Item.maxStack = Item.CommonMaxStack;
            Item.consumable = true;
            Item.knockBack = 3f;
            Item.value = Item.sellPrice(silver: 1);
            Item.rare = ItemRarityID.Cyan;
            Item.shoot = ModContent.ProjectileType<MoonstarBulletProj>();
            Item.shootSpeed = 2f;
            Item.ammo = AmmoID.Bullet;
        }

        public override void AddRecipes() {
            CreateRecipe(200)
                .AddIngredient(ItemID.EmptyBullet, 200)
                .AddIngredient<WraithSoulEssence>()
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }

    /// <summary>
    /// 穿墙;碰到拥有者屏幕边缘时弹向屏幕内最近的敌怪(没有就镜面反射),伤害降到 66% 并分出第二发,每发只弹一次
    /// 屏幕只有拥有者知道:反弹在拥有者端算,新位置、速度与分裂弹随同步包下发,远端按 ai[0] 由 0 变 1 补放特效
    /// ai[0] 已反弹,ai[1] 配色(0 月 / 1 星,分裂弹用星),ai[2] 收束
    /// </summary>
    public class MoonstarBulletProj : TracerAmmoProj
    {
        #region 调参旋钮
        public const float BounceDamage = 0.66f;
        public const float SplitAngle = 0.045f;         //弧度,两发各偏一半
        public const int BouncedLifetime = 300;         //反弹后剩余飞行,按更新计
        public const float TargetRange = 2400f;         //像素
        public const float TargetViewMargin = 64f;      //屏幕外这一圈内的敌怪也算
        public const float EdgeNudge = 2f;
        public const int TracerPoints = 8;
        public const float TracerWidth = 8f;
        public const float HeadLength = 18f;
        public const float HeadWidth = 6f;
        public const int GlitterInterval = 3;           //按更新计
        public const int CrackCount = 3;
        public const float GlowSparkVisibleLength = 1712f;  //GlowSpark 贴图可见高度,像素
        public static readonly Vector2 CrackSquash = new(0.25f, 1.6f);
        public static readonly Color[] Body = { new(110, 222, 240), new(168, 140, 255) };
        public static readonly Color[] Core = { new(230, 252, 255), new(240, 232, 255) };
        public static readonly Color[] Head = { new(150, 235, 255), new(200, 180, 255) };
        private static readonly SoundStyle BounceSound = new SoundStyle("CalamityEntropy/Assets/Sounds/crystalsound", 1, 3) with { Volume = 0.45f, Pitch = 0.35f, PitchVariance = 0.2f, MaxInstances = 3, SoundLimitBehavior = SoundLimitBehavior.IgnoreNew };
        private static readonly SoundStyle HitSound = new SoundStyle("CalamityEntropy/Assets/Sounds/crystalsound", 1, 3) with { Volume = 0.22f, Pitch = 0.55f, PitchVariance = 0.3f, MaxInstances = 2, SoundLimitBehavior = SoundLimitBehavior.IgnoreNew };
        #endregion

        private bool wasInView;
        private bool seenUnbounced;
        private bool bounceHandled;
        private int glitterTick;

        private bool Bounced => Projectile.ai[0] != 0f;
        private int Variant => Projectile.ai[1] != 0f ? 1 : 0;

        protected override int Updates => 6;

        protected override void SetAmmoDefaults() {
            Projectile.tileCollide = false;
        }

        protected override AmmoTracer CreateTracer() => new(TracerPoints, TracerWidth, Body[Variant]) { CoreColor = Core[Variant] };

        protected override void FlightAI() {
            if (!Bounced) {
                seenUnbounced = true;
                if (Projectile.owner == Main.myPlayer) {
                    CheckScreenEdge();
                }
            }
            else if (!bounceHandled) {
                bounceHandled = true;
                Projectile.timeLeft = Math.Min(Projectile.timeLeft, BouncedLifetime);
                //远端:看到了拥有者端的反弹;分裂弹生来已反弹,不放
                if (seenUnbounced && !Main.dedServ) {
                    Vector2 dir = Projectile.velocity.SafeNormalize(Forward);
                    Tracer?.TrimBeyond(Projectile.Center, Forward);
                    BounceFX(Projectile.Center, SnapToAxis(dir - Forward));
                }
            }
            Projectile.rotation = Projectile.velocity.ToRotation();
            Lighting.AddLight(Projectile.Center, Body[Variant].ToVector3() * 0.4f);
            if (!Main.dedServ && ++glitterTick % GlitterInterval == 0) {
                Vector2 vel = -Forward * 0.3f + Main.rand.NextVector2Circular(0.4f, 0.4f);
                PRTLoader.NewParticle<PRT_SparkleCal>(Projectile.Center + Main.rand.NextVector2Circular(3f, 3f), vel, Color.White, Main.rand.NextFloat(0.18f, 0.26f))
                    .Configure(Body[Variant], Main.rand.Next(14, 19), 0.05f, 1.6f);
            }
        }

        //拥有者屏幕在世界里的范围,算上游戏缩放
        private static void GetView(out Vector2 min, out Vector2 max) {
            Vector2 screen = new(Main.screenWidth, Main.screenHeight);
            Vector2 center = Main.screenPosition + screen / 2f;
            Vector2 half = screen / Main.GameViewMatrix.Zoom / 2f;
            min = center - half;
            max = center + half;
        }

        private void CheckScreenEdge() {
            GetView(out Vector2 min, out Vector2 max);
            Vector2 c = Projectile.Center;
            bool inside = c.X > min.X && c.X < max.X && c.Y > min.Y && c.Y < max.Y;
            //从屏幕外射进来的子弹要先进过屏幕
            if (inside) {
                wasInView = true;
                return;
            }
            if (wasInView) {
                Bounce(min, max);
            }
        }

        private void Bounce(Vector2 min, Vector2 max) {
            Vector2 c = Projectile.Center;
            Vector2 normal = new(c.X <= min.X ? 1f : c.X >= max.X ? -1f : 0f, c.Y <= min.Y ? 1f : c.Y >= max.Y ? -1f : 0f);
            if (normal == Vector2.Zero) {
                normal = -Forward;
            }
            Vector2 edge = Vector2.Clamp(c, min, max) + normal * EdgeNudge;
            float speed = Projectile.velocity.Length();
            Vector2 dir;
            NPC target = FindTarget(edge, min, max);
            if (target != null) {
                float frames = Vector2.Distance(edge, target.Center) / Math.Max(speed * Updates, 1f);
                dir = (target.Center + target.velocity * frames - edge).SafeNormalize(normal);
            }
            else {
                dir = Forward;
                if (normal.X != 0f) {
                    dir.X = -dir.X;
                }
                if (normal.Y != 0f) {
                    dir.Y = -dir.Y;
                }
            }
            Projectile.Center = edge;
            Projectile.ai[0] = 1f;
            Projectile.damage = (int)(Projectile.damage * BounceDamage);
            Projectile.velocity = dir.RotatedBy(SplitAngle) * speed;
            Projectile.timeLeft = Math.Min(Projectile.timeLeft, BouncedLifetime);
            Projectile.netUpdate = true;
            bounceHandled = true;
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), edge, dir.RotatedBy(-SplitAngle) * speed, Type,
                Projectile.damage, Projectile.knockBack, Projectile.owner, 1f, 1f);
            if (!Main.dedServ) {
                BounceFX(edge, normal);
            }
        }

        private NPC FindTarget(Vector2 from, Vector2 min, Vector2 max) {
            NPC best = null;
            float bestDist = TargetRange;
            Vector2 lo = min - new Vector2(TargetViewMargin);
            Vector2 hi = max + new Vector2(TargetViewMargin);
            foreach (NPC npc in Main.ActiveNPCs) {
                Vector2 p = npc.Center;
                if (p.X < lo.X || p.X > hi.X || p.Y < lo.Y || p.Y > hi.Y || !npc.CanBeChasedBy(Projectile)) {
                    continue;
                }
                float d = Vector2.Distance(from, p);
                if (d < bestDist) {
                    bestDist = d;
                    best = npc;
                }
            }
            return best;
        }

        private static Vector2 SnapToAxis(Vector2 v) {
            if (v == Vector2.Zero) {
                return -Vector2.UnitY;
            }
            return Math.Abs(v.X) >= Math.Abs(v.Y) ? new Vector2(Math.Sign(v.X), 0f) : new Vector2(0f, Math.Sign(v.Y));
        }

        //normal 指向屏幕内
        private void BounceFX(Vector2 at, Vector2 normal) {
            Color body = Body[0];
            Vector2 along = normal.RotatedBy(MathHelper.PiOver2);
            SoundEngine.PlaySound(BounceSound, at);
            PRTLoader.NewParticle<PRT_GlowSparkCal>(at, along * 0.01f, body, 0.03f).Configure(false, 12, new Vector2(0.3f, 2.1f));
            PRTLoader.NewParticle<PRT_SparkleCal>(at, Vector2.Zero, Color.White, 0.9f).Configure(body, 12, 0f, 2.2f);
            //镜面裂纹:从反弹点向屏幕内斜出几道细光,中心按半长外移让它们从反弹点长出来
            for (int i = 0; i < CrackCount; i++) {
                Vector2 dir = normal.RotatedBy((i - (CrackCount - 1) * 0.5f) * 0.75f + Main.rand.NextFloat(-0.2f, 0.2f));
                float scale = Main.rand.NextFloat(0.011f, 0.017f);
                float halfLength = GlowSparkVisibleLength * scale * CrackSquash.Y * 0.5f;
                PRTLoader.NewParticle<PRT_GlowSparkCal>(at + dir * halfLength, dir * 0.01f, i % 2 == 0 ? Color.White : Body[1], scale)
                    .Configure(false, Main.rand.Next(10, 15), CrackSquash);
            }
            for (int i = 0; i < 6; i++) {
                Vector2 dir = normal.RotatedBy(Main.rand.NextFloat(-1f, 1f));
                Color c = i % 2 == 0 ? Color.White : Body[i % 4 == 1 ? 0 : 1];
                PRTLoader.NewParticle<PRT_GlowSparkCal>(at, dir * Main.rand.NextFloat(3f, 8f), c, Main.rand.NextFloat(0.010f, 0.015f))
                    .Configure(false, Main.rand.Next(9, 14), new Vector2(0.3f, 1.4f));
            }
        }

        protected override void ImpactFX(Vector2 at, Vector2 forward, bool onTile) {
            Color body = Body[Variant];
            SoundEngine.PlaySound(HitSound, at);
            PRTLoader.NewParticle<PRT_SparkleCal>(at, Vector2.Zero, Color.White, 0.6f).Configure(body, 10, 0f, 2f);
            for (int i = 0; i < 5; i++) {
                Vector2 dir = (-forward).RotatedBy(Main.rand.NextFloat(-1.3f, 1.3f));
                PRTLoader.NewParticle<PRT_GlowSparkCal>(at, dir * Main.rand.NextFloat(3f, 7f), i % 2 == 0 ? Color.White : body, Main.rand.NextFloat(0.010f, 0.015f))
                    .Configure(false, Main.rand.Next(8, 12), new Vector2(0.3f, 1.4f));
            }
        }

        protected override void DrawBody(Color lightColor, float opacity) {
            AmmoTracer.DrawHead(Projectile.Center, Projectile.rotation, Head[Variant], HeadLength, HeadWidth, opacity);
        }
    }
}
