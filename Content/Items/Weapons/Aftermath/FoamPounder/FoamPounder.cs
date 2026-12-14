using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.Aftermath.FoamPounder
{
    /// <summary>热射线重机枪(类名沿用泡沫重机枪):按住朝光标连射贴枪口瞬发橙金热射线,每10帧耗9点魔力</summary>
    public class FoamPounder : ModItem
    {
        public const int BaseDamage = 175;
        /// <summary>每 5 帧一发,两发收一次 9 点魔力</summary>
        public const int UseFrames = 5;
        public const int ManaCost = 9;
        public const float ShootSpeed = 14f;
        public const float Knockback = 1.5f;
        /// <summary>0 到 1° 的随机散布</summary>
        public const float SpreadDegrees = 1f;
        public const float MuzzleLength = 46f;
        public static readonly Vector2 Holdout = new(-26f, -2f);
        public const int LunarBarCost = 5;
        public const int SunlightCost = 10;
        public const int BearingCost = 8;
        public const int SellGold = 25;

        /// <summary>这一发不收魔力;每件物品自己记,两发轮换</summary>
        private bool freeShot;

        public override void SetDefaults() {
            Item.width = 70;
            Item.height = 38;
            Item.damage = BaseDamage;
            Item.DamageType = DamageClass.Magic;
            Item.mana = ManaCost;
            Item.useTime = UseFrames;
            Item.useAnimation = UseFrames;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.noMelee = true;
            Item.autoReuse = true;
            Item.knockBack = Knockback;
            Item.UseSound = SoundID.Item91 with { Volume = 0.52f, Pitch = 0.24f, PitchVariance = 0.1f, MaxInstances = 4 };
            Item.shoot = ModContent.ProjectileType<FoamPounderRay>();
            Item.shootSpeed = ShootSpeed;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.sellPrice(gold: SellGold);
        }

        public override Vector2? HoldoutOffset() => Holdout;

        public override void ModifyManaCost(Player player, ref float reduce, ref float mult) {
            if (freeShot) {
                mult = 0f;
            }
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
            freeShot = !freeShot;
            Vector2 dir = velocity.SafeNormalize(Vector2.UnitX);
            Vector2 muzzle = position + dir * MuzzleLength;
            if (!Collision.CanHit(position, 0, 0, muzzle, 0, 0)) {
                muzzle = position;
            }
            Vector2 v = velocity.RotatedBy(MathHelper.ToRadians(Main.rand.NextFloat(-SpreadDegrees, SpreadDegrees)));
            Projectile.NewProjectile(source, muzzle, v, type, damage, knockback, player.whoAmI);
            //枪口炽热闪光、喷射火花与隔发叠加高能热射线灼烧底音
            if (!Main.dedServ) {
                if (freeShot) {
                    SoundEngine.PlaySound(SoundID.Item75 with { Volume = 0.28f, Pitch = 0.36f, PitchVariance = 0.1f, MaxInstances = 2 }, muzzle);
                }
                PRTLoader.NewParticle<PRT_SparkleCal>(muzzle, dir * 1.2f, new Color(255, 252, 236), Main.rand.NextFloat(0.68f, 0.96f))
                    .Configure(new Color(255, 138, 28), 7, Main.rand.NextFloat(-0.14f, 0.14f), 1.8f);
                for (int i = 0; i < 3; i++) {
                    Vector2 sv = dir.RotatedBy(Main.rand.NextFloat(-0.48f, 0.48f)) * Main.rand.NextFloat(3.5f, 8.5f);
                    Dust d = Dust.NewDustPerfect(muzzle, i == 0 ? DustID.SolarFlare : DustID.Torch, sv, 0, default, Main.rand.NextFloat(0.9f, 1.35f));
                    d.noGravity = true;
                }
            }
            return false;
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient(ItemID.LunarBar, LunarBarCost)
                .AddIngredient<BlazingSunlight>(SunlightCost)
                .AddIngredient<DimBearing>(BearingCost)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }

    /// <summary>
    /// 瞬发折线热射线:从枪口直连命中点/反弹点(最多反弹1次,最远90格,最多穿透2个敌人)
    /// 首帧完成整段折线光束探测与伤害判定,随后8帧平滑收束淡出,与5帧射速无缝衔接形成连贯炽金激光流
    /// </summary>
    public class FoamPounderRay : ModProjectile
    {
        public override string Texture => "CalamityEntropy/Assets/Extra/Glow";

        public const int Bounces = 1;
        public const int Pierce = 2;
        public const int LifeFrames = 9;
        public const float MaxRange = 1440f;
        private const float StepSize = 8f;
        private const float HitWidth = 14f;
        private static readonly Color Outer = new(255, 86, 16);
        private static readonly Color Orange = new(255, 148, 32);
        private static readonly Color Gold = new(255, 224, 112);
        private static readonly Color Core = new(255, 253, 240);

        private readonly Vector2[] vertices = new Vector2[Bounces + 2];
        private int vertexCount;
        private int bouncesHit;
        private bool endedOnTile;
        private Vector2 endNormal;
        private Vector2 bounceNormal;
        private int hitsRemaining = Pierce;
        private float totalLength;
        private bool traced;

        private float Age => Projectile.localAI[0];

        public override void SetStaticDefaults() {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = (int)MaxRange + 160;
        }

        public override void SetDefaults() {
            Projectile.width = 12;
            Projectile.height = 12;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = LifeFrames;
        }

        public override bool ShouldUpdatePosition() => false;

        public override void AI() {
            if (!traced) {
                traced = true;
                Projectile.rotation = Projectile.velocity.ToRotation();
                TraceBeam();
                SpawnBeamImpactVfx();
            }
            Projectile.localAI[0]++;
            float fade = 1f - MathHelper.Clamp((Age - 1f) / (LifeFrames - 1f), 0f, 1f);
            if (!Main.dedServ && fade > 0.1f && vertexCount >= 2) {
                DelegateMethods.v3_1 = new Vector3(0.85f, 0.45f, 0.12f) * fade;
                for (int i = 0; i < vertexCount - 1; i++) {
                    Utils.PlotTileLine(vertices[i], vertices[i + 1], 12f, DelegateMethods.CastLightOpen);
                }
            }
        }

        /// <summary>沿枪口初方向步进探测物块反弹(最多1次),全端结果确定一致</summary>
        private void TraceBeam() {
            Vector2 pos = Projectile.Center;
            Vector2 dir = Projectile.velocity.SafeNormalize(Vector2.UnitX);
            vertices[0] = pos;
            vertexCount = 1;
            bouncesHit = 0;
            endedOnTile = false;
            totalLength = 0f;

            int remainingBounces = Bounces;
            float traveled = 0f;
            while (traveled < MaxRange && vertexCount < vertices.Length) {
                float step = MathF.Min(StepSize, MaxRange - traveled);
                Vector2 next = pos + dir * step;
                if (IsSolidAt(next)) {
                    //二分细化碰撞点至约1像素精度
                    Vector2 lo = pos;
                    Vector2 hi = next;
                    for (int k = 0; k < 3; k++) {
                        Vector2 mid = (lo + hi) * 0.5f;
                        if (IsSolidAt(mid)) {
                            hi = mid;
                        }
                        else {
                            lo = mid;
                        }
                    }
                    Vector2 hitPos = lo;
                    bool hitX = IsSolidAt(new Vector2(hi.X, lo.Y));
                    bool hitY = IsSolidAt(new Vector2(lo.X, hi.Y));
                    if (!hitX && !hitY) {
                        hitX = true;
                        hitY = true;
                    }
                    Vector2 normal = new(hitX ? -MathF.Sign(dir.X) : 0f, hitY ? -MathF.Sign(dir.Y) : 0f);
                    if (normal == Vector2.Zero) {
                        normal = -dir;
                    }
                    else {
                        normal.Normalize();
                    }

                    traveled += Vector2.Distance(pos, hitPos);
                    vertices[vertexCount++] = hitPos;
                    if (remainingBounces > 0 && vertexCount < vertices.Length) {
                        remainingBounces--;
                        bouncesHit++;
                        bounceNormal = normal;
                        if (hitX) {
                            dir.X = -dir.X;
                        }
                        if (hitY) {
                            dir.Y = -dir.Y;
                        }
                        pos = hitPos + normal * 2f;
                        continue;
                    }
                    endedOnTile = true;
                    endNormal = normal;
                    totalLength = traveled;
                    return;
                }
                pos = next;
                traveled += step;
            }
            if (vertexCount < vertices.Length) {
                vertices[vertexCount++] = pos;
            }
            totalLength = traveled;
        }

        private static bool IsSolidAt(Vector2 p) => Collision.SolidCollision(p - new Vector2(3f, 3f), 6, 6);

        private void SpawnBeamImpactVfx() {
            if (Main.dedServ || vertexCount < 2) {
                return;
            }
            if (bouncesHit > 0) {
                Sparks(vertices[1], bounceNormal, 0.72f, true);
            }
            if (endedOnTile) {
                Sparks(vertices[vertexCount - 1], endNormal, 0.92f, true);
            }
        }

        public override bool? CanDamage() => traced && Age <= 1f && hitsRemaining > 0 ? null : false;

        public override bool? CanHitNPC(NPC target) => hitsRemaining > 0 ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            if (!traced || vertexCount < 2) {
                return false;
            }
            Vector2 topLeft = targetHitbox.TopLeft();
            Vector2 size = targetHitbox.Size();
            for (int i = 0; i < vertexCount - 1; i++) {
                float point = 0f;
                if (Collision.CheckAABBvLineCollision(topLeft, size, vertices[i], vertices[i + 1], HitWidth, ref point)) {
                    return true;
                }
            }
            return false;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            hitsRemaining--;
            Vector2 impact = ClosestPointOnBeam(target.Center);
            Vector2 outNormal = (impact - target.Center).SafeNormalize(-Projectile.velocity.SafeNormalize(Vector2.UnitX));
            Sparks(impact, outNormal, 0.95f, false);
        }

        private Vector2 ClosestPointOnBeam(Vector2 p) {
            Vector2 best = vertices[0];
            float bestDistSq = float.MaxValue;
            for (int i = 0; i < vertexCount - 1; i++) {
                Vector2 a = vertices[i];
                Vector2 b = vertices[i + 1];
                Vector2 ab = b - a;
                float lenSq = ab.LengthSquared();
                float t = lenSq > 0.001f ? MathHelper.Clamp(Vector2.Dot(p - a, ab) / lenSq, 0f, 1f) : 0f;
                Vector2 q = a + ab * t;
                float dSq = Vector2.DistanceSquared(p, q);
                if (dSq < bestDistSq) {
                    bestDistSq = dSq;
                    best = q;
                }
            }
            return best;
        }

        /// <summary>焊弧般炽烈橙金火花喷溅(含微重力下落火星),纯本地</summary>
        private static void Sparks(Vector2 pos, Vector2 normal, float size, bool wallHit) {
            if (Main.dedServ) {
                return;
            }
            if (wallHit) {
                SoundEngine.PlaySound(SoundID.Item10 with { Volume = 0.2f * size, Pitch = 0.55f, PitchVariance = 0.15f, MaxInstances = 4 }, pos);
            }
            PRTLoader.NewParticle<PRT_SparkleCal>(pos, Vector2.Zero, Core, 1.05f * size).Configure(Orange, 9, Main.rand.NextFloat(-0.2f, 0.2f), 1.85f);
            int sparkCount = (int)(10 * size);
            for (int i = 0; i < sparkCount; i++) {
                Vector2 spread = normal.RotatedBy(Main.rand.NextFloat(-1.15f, 1.15f)) * Main.rand.NextFloat(3.5f, 10.5f) * size;
                Color c = Color.Lerp(Outer, Gold, Main.rand.NextFloat());
                PRTLoader.NewParticle<PRT_SparkCal>(pos, spread, c, Main.rand.NextFloat(0.55f, 0.95f)).Configure(true, Main.rand.Next(12, 20));
            }
            int emberCount = (int)(8 * size);
            for (int i = 0; i < emberCount; i++) {
                Vector2 dv = normal.RotatedBy(Main.rand.NextFloat(-1.25f, 1.25f)) * Main.rand.NextFloat(2.2f, 7.5f) * size;
                Dust d = Dust.NewDustPerfect(pos, i % 3 == 0 ? DustID.SolarFlare : DustID.Torch, dv, 0, default, Main.rand.NextFloat(0.95f, 1.55f) * size);
                //一半火星带轻微重力自然坠落,复现热射线灼烧墙面的焊花瀑布感
                d.noGravity = i % 2 == 0;
            }
        }

        /// <summary>贴枪口瞬发炽金折线热射线:红橙外晕、高速滚涌火流、金黄光轴、白热细芯与双端星芒</summary>
        public override bool PreDraw(ref Color lightColor) {
            if (!traced || vertexCount < 2) {
                return false;
            }
            float progress = MathHelper.Clamp((Age - 1f) / (LifeFrames - 1f), 0f, 1f);
            float life = MathF.Pow(1f - progress, 1.35f);
            if (life <= 0.01f) {
                return false;
            }
            float widthScale = MathHelper.Lerp(1.08f, 0.22f, progress);
            float time = Main.GlobalTimeWrappedHourly;
            float flicker = 0.92f + 0.08f * MathF.Sin(time * 60f + Projectile.whoAmI * 2.1f);
            float scroll = time * 11f + Projectile.whoAmI * 0.37f;
            float uvSpan = MathF.Max(1.2f, totalLength / 220f);
            ArraySegment<Vector2> pts = new(vertices, 0, vertexCount);

            GodDraw.BeginAdditive();
            GodDraw.Strip(GodDraw.SoftLine, pts, _ => 12.5f * widthScale * flicker, _ => GodDraw.Add(Outer, 0.42f * life));
            GodDraw.Strip(GodDraw.FireStreak, pts, _ => 6.8f * widthScale * flicker, _ => GodDraw.Add(Orange, 0.72f * life), -scroll, uvSpan - scroll);
            GodDraw.Strip(GodDraw.SoftLine, pts, _ => 3.3f * widthScale * flicker, _ => GodDraw.Add(Gold, 0.88f * life));
            GodDraw.Strip(GodDraw.SoftLine, pts, _ => 1.45f * widthScale * flicker, _ => GodDraw.Add(Core, 0.96f * life));

            //枪口炽耀闪光
            Vector2 muzzle = vertices[0];
            GodDraw.Centered(GodDraw.Glow, muzzle, GodDraw.Add(Orange, 0.78f * life), 0f, 0.24f * widthScale * flicker);
            GodDraw.Centered(GodDraw.Glow, muzzle, GodDraw.Add(Core, 0.92f * life), 0f, 0.1f * widthScale);
            GodDraw.Centered(GodDraw.StarSolid, muzzle, GodDraw.Add(Gold, 0.85f * life), Projectile.rotation, 0.17f * widthScale * flicker);

            //反弹点与末端灼烧星爆
            for (int i = 1; i < vertexCount; i++) {
                bool isEnd = i == vertexCount - 1;
                float s = (isEnd ? 1f : 0.82f) * widthScale * flicker;
                GodDraw.Centered(GodDraw.Glow, vertices[i], GodDraw.Add(Outer, 0.72f * life), 0f, 0.32f * s);
                GodDraw.Centered(GodDraw.Glow, vertices[i], GodDraw.Add(Gold, 0.85f * life), 0f, 0.18f * s);
                GodDraw.Centered(GodDraw.Glow, vertices[i], GodDraw.Add(Core, 0.95f * life), 0f, 0.09f * s);
                GodDraw.Centered(GodDraw.StarSolid, vertices[i], GodDraw.Add(Gold, 0.9f * life), Projectile.rotation + time * 5f + i, 0.24f * s);
            }
            GodDraw.End();
            return false;
        }
    }
}
