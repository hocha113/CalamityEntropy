using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Core.Graphics;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.Aftermath.ElegyOfSouls
{
    /// <summary>魂之挽歌,回旋镖模式:直飞50格或60格内索敌追斩4次(4帧局部无敌),返回时于目标头顶裂隙降下4个80%追踪灵魂</summary>
    public class ElegyOfSouls : ModItem
    {
        public const int BaseDamage = 175;
        public const int UseFrames = 40;
        public const float SoulMult = 0.8f;
        public const int SwingSouls = 3;
        public const float SoulSpread = 0.35f;
        public const float SoulLaunchSpeed = 12f;
        public const float ThrowMaxDistance = 50f * 16f; //直飞50格后返回
        private const float BaseKnockback = 6f;
        private const int SpriteWidth = 96;
        private const int SpriteHeight = 92;
        private const int SellGold = 25;
        private const int EssenceCost = 12;

        public override void SetDefaults() {
            Item.width = SpriteWidth;
            Item.height = SpriteHeight;
            Item.damage = BaseDamage;
            Item.DamageType = DamageClass.Melee;
            Item.useTime = UseFrames;
            Item.useAnimation = UseFrames;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = BaseKnockback;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.autoReuse = true;
            Item.UseSound = null;
            Item.shoot = ModContent.ProjectileType<ElegyOfSoulsThrown>();
            Item.shootSpeed = ElegyOfSoulsThrown.OutSpeed;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.sellPrice(gold: SellGold);
        }

        //回旋镖前缀规则:吃近战攻速但不出传奇词条
        public override bool MeleePrefix() => false;
        public override bool WeaponPrefix() => true;
        public override bool AllowPrefix(int pre) => pre != PrefixID.Legendary && pre != PrefixID.Legendary2;

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
            Vector2 dir = velocity.SafeNormalize(Vector2.UnitX * player.direction);
            Projectile.NewProjectile(source, player.MountedCenter, dir * ElegyOfSoulsThrown.OutSpeed, type, damage, knockback,
                player.whoAmI, 0f, 0f, -1f);
            CEUtils.PlaySound("sf_use", 0.72f, player.Center, 4, 0.75f * CEUtils.WeapSound);
            return false;
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient<WraithSoulEssence>(EssenceCost)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }

    /// <summary>三段计数(0/1挥砍,2掷剑)</summary>
    public class ElegyOfSoulsPlayer : ModPlayer
    {
        private int step;

        public int NextStep() {
            int s = step;
            step = (step + 1) % 3;
            return s;
        }
    }

    /// <summary>魂之挽歌挥砍,ai[0]挥向±1,时长吃近战攻速</summary>
    public class ElegyOfSoulsHeld : ModProjectile
    {
        public override string Texture => "CalamityEntropy/Content/Items/Weapons/Aftermath/ElegyOfSouls/ElegyOfSouls";

        private const float SwingArc = 4f;
        private const float BladeLength = 130f;
        private const int HitWidth = 64;
        private const float SoulAt = 0.2f;
        private static readonly Color SmearDark = new(52, 64, 104);
        private static readonly Color SmearLight = new(222, 236, 255);

        private float counter;
        private bool init = true;
        private bool soulsShot;
        private bool hitSounded;

        public override void SetDefaults() {
            Projectile.DamageType = DamageClass.Melee;
            Projectile.width = 1;
            Projectile.height = 1;
            Projectile.friendly = true;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.timeLeft = 100000;
            Projectile.extraUpdates = 3;
            Projectile.ownerHitCheck = true;
        }

        public override bool ShouldUpdatePosition() => false;

        public override void AI() {
            Player owner = Projectile.GetOwner();
            if (!owner.active || owner.dead) {
                Projectile.Kill();
                return;
            }
            float total = owner.itemTimeMax * Projectile.MaxUpdates;
            float progress = counter / total;
            counter++;
            if (init) {
                init = false;
                float meleeScale = owner.HeldItem.scale;
                owner.ApplyMeleeScale(ref meleeScale);
                Projectile.scale *= meleeScale;
                CEUtils.PlaySound("sf_use", 1f + Projectile.ai[0] * 0.12f, Projectile.Center, volume: 0.6f * CEUtils.WeapSound);
            }
            Projectile.timeLeft = 3;
            float side = Projectile.velocity.X > 0f ? -1f : 1f;
            Projectile.rotation = Projectile.velocity.ToRotation() + (SwingArc * -0.5f + SwingArc * CEUtils.GetRepeatedCosFromZeroToOne(progress, 3)) * Projectile.ai[0] * side;
            Projectile.Center = owner.MountedCenter;
            if (progress > SoulAt && !soulsShot) {
                soulsShot = true;
                if (Main.myPlayer == Projectile.owner) {
                    Vector2 aim = Projectile.velocity.SafeNormalize(Vector2.UnitX);
                    int damage = (int)(Projectile.damage * ElegyOfSouls.SoulMult);
                    for (int i = 0; i < ElegyOfSouls.SwingSouls; i++) {
                        float spread = (i - (ElegyOfSouls.SwingSouls - 1) * 0.5f) * ElegyOfSouls.SoulSpread;
                        Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, aim.RotatedBy(spread) * ElegyOfSouls.SoulLaunchSpeed,
                            ModContent.ProjectileType<ElegyOfSoulsSoul>(), damage, Projectile.knockBack * 0.3f, Projectile.owner);
                    }
                }
            }
            owner.direction = Projectile.velocity.X > 0f ? 1 : -1;
            owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, Projectile.rotation - MathHelper.PiOver2);
            owner.heldProj = Projectile.whoAmI;
            owner.itemTime = 2;
            owner.itemAnimation = 2;
            if (counter > total) {
                owner.itemTime = 1;
                owner.itemAnimation = 1;
                Projectile.Kill();
            }
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
            => CEUtils.LineThroughRect(Projectile.Center, Projectile.Center + Projectile.rotation.ToRotationVector2() * BladeLength * Projectile.scale, targetHitbox, HitWidth);

        public override void CutTiles() {
            Utils.PlotTileLine(Projectile.Center, Projectile.Center + Projectile.rotation.ToRotationVector2() * BladeLength * Projectile.scale, HitWidth, DelegateMethods.CutTiles);
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            if (!hitSounded) {
                hitSounded = true;
                CEUtils.PlaySound("sf_hit", 1f, Projectile.Center, volume: CEUtils.WeapSound);
            }
            ExcaliburHitFx.Spawn(target.Center, new Color(0.85f, 0.9f, 1f, 0.5f), Color.White, DustID.SilverFlame);
        }

        public override bool PreDraw(ref Color lightColor) {
            Player owner = Projectile.GetOwner();
            Texture2D tex = Projectile.GetTexture();
            int dir = (int)Projectile.ai[0] * (Projectile.velocity.X > 0f ? -1 : 1);
            Vector2 origin = dir > 0 ? new Vector2(0f, tex.Height) : new Vector2(tex.Width, tex.Height);
            SpriteEffects effect = dir > 0 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
            float rot = dir > 0 ? Projectile.rotation + MathHelper.PiOver4 : Projectile.rotation + MathHelper.Pi * 0.75f;
            Vector2 pos = Projectile.Center + owner.gfxOffY * Vector2.UnitY - Main.screenPosition;
            Main.EntitySpriteDraw(tex, pos, null, Color.Lerp(lightColor, Color.White, 0.3f), rot, origin, Projectile.scale, effect);

            float total = owner.itemTimeMax * Projectile.MaxUpdates;
            float k = counter / total;
            float smear = MathF.Cos(CEUtils.GetRepeatedCosFromZeroToOne(k, 3) * MathHelper.Pi - MathHelper.PiOver2);
            Texture2D bs = CEExtraAssets.SemiCircularSmear;
            Main.spriteBatch.UseBlendState(BlendState.Additive);
            Main.spriteBatch.Draw(bs, pos, null, Color.Lerp(SmearDark, SmearLight, k) * smear, Projectile.rotation + MathHelper.ToRadians(32) * -dir, bs.Size() / 2f,
                Projectile.scale * 1.9f, SpriteEffects.None, 0);
            Main.spriteBatch.Draw(bs, pos, null, Color.Lerp(SmearLight, SmearDark, k) * smear, Projectile.rotation + MathHelper.ToRadians(32) * -dir, bs.Size() / 2f,
                Projectile.scale * 1.7f, SpriteEffects.None, 0);
            GodDraw.End();
            return false;
        }
    }

    /// <summary>回旋镖剑刃:带分形同款刀光与白色残影,直飞50格或60格内索敌减速追斩4次(4帧局部无敌)后高速旋回并在目标头顶裂隙降下4魂</summary>
    //ai[0]0飞出/1追斩/2高速返回,ai[1]已斩次数,ai[2]锁定目标NPC下标(-1无);localAI[0]已飞路程,localAI[1]追斩帧数
    public class ElegyOfSoulsThrown : ModProjectile
    {
        public override string Texture => "CalamityEntropy/Content/Items/Weapons/Aftermath/ElegyOfSouls/ElegyOfSouls";

        public const float OutSpeed = 28f;
        public const float MaxOutDistance = 50f * 16f; //直飞50格返回
        public const float SeekRange = 60f * 16f; //60格索敌半径
        public const float StrikeSpeed = 30f;
        public const float StrikeTurn = 0.28f;
        public const float ReturnSpeed = 40f;
        public const float CatchDistance = 54f;
        public const int Strikes = 4; //打满4次伤害后返回
        public const int HitCooldown = 4; //4帧局部无敌帧
        public const int StrikeTimeout = 150;
        public const int ReturnSouls = 4; //返回时落下4个追踪灵魂
        public const float SoulHeight = 24f * 16f; //目标头顶时空裂缝高度
        public const float SoulSideSpan = 90f;
        private const float SpinNormal = 0.52f;
        private const float SpinReturn = 0.86f;
        private const int SyncInterval = 10;
        private const int TrailLength = 14;
        private const int BaseHitbox = 68;
        private const float StartScale = 0.5f;
        private const float FullScale = 1f;
        private const float GrowDistance = 360f; //飞出至目标期间平滑涨满(px)
        private static readonly Color SmearDark = new(70, 105, 190);
        private static readonly Color SmearLight = new(225, 240, 255);

        private int State => (int)Projectile.ai[0];
        private int spinSign;
        private float travelDist;
        private Vector2 lastHitCenter;
        private bool hasHitTarget;
        private bool soulsReleased;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 2;
        }

        public override void SetDefaults() {
            Projectile.width = BaseHitbox;
            Projectile.height = BaseHitbox;
            Projectile.scale = StartScale;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = HitCooldown;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = 600;
        }

        private NPC LockedTarget() {
            int idx = (int)Projectile.ai[2];
            if (idx < 0 || idx >= Main.maxNPCs) {
                return null;
            }
            NPC npc = Main.npc[idx];
            return npc.CanBeChasedBy(Projectile) && npc.Distance(Projectile.Center) <= SeekRange * 1.25f ? npc : null;
        }

        public override void AI() {
            Player owner = Main.player[Projectile.owner];
            if (!owner.active || owner.dead) {
                Projectile.Kill();
                return;
            }
            if (spinSign == 0) {
                spinSign = Projectile.velocity.X >= 0f ? 1 : -1;
            }
            bool mine = Projectile.owner == Main.myPlayer;
            float spin = State == 2 ? SpinReturn : SpinNormal;
            Projectile.rotation += spin * spinSign;

            switch (State) {
                case 0: {
                    Projectile.localAI[0] += Projectile.velocity.Length();
                    if (mine) {
                        //先干脆脱手飞出约4帧(110px)再启动60格索敌减速,避免贴脸瞬间卡在手里
                        if (Projectile.localAI[0] >= 110f) {
                            NPC near = Projectile.FindTargetWithinRange(SeekRange);
                            if (near != null) {
                                Projectile.velocity *= 0.45f;
                                Projectile.ai[2] = near.whoAmI;
                                SetState(1);
                                break;
                            }
                        }
                        if (Projectile.localAI[0] >= MaxOutDistance) {
                            BeginReturn(owner);
                        }
                    }
                    break;
                }
                case 1: {
                    Projectile.localAI[1]++;
                    NPC target = LockedTarget();
                    if (target == null && mine) {
                        target = Projectile.FindTargetWithinRange(SeekRange);
                        if (target != null) {
                            Projectile.ai[2] = target.whoAmI;
                            Projectile.netUpdate = true;
                        }
                    }
                    if (target == null || Projectile.localAI[1] > StrikeTimeout) {
                        if (mine) {
                            BeginReturn(owner);
                        }
                        break;
                    }
                    Vector2 toTarget = target.Center - Projectile.Center;
                    float dist = toTarget.Length();
                    float wantSpeed = dist < 110f ? StrikeSpeed * 0.65f : StrikeSpeed;
                    Projectile.velocity = Vector2.Lerp(Projectile.velocity, toTarget.SafeNormalize(Vector2.UnitY) * wantSpeed, StrikeTurn);
                    break;
                }
                default: {
                    Vector2 toOwner = owner.Center - Projectile.Center;
                    Projectile.velocity = Vector2.Lerp(Projectile.velocity, toOwner.SafeNormalize(Vector2.UnitY) * ReturnSpeed, 0.24f);
                    if (toOwner.Length() < CatchDistance && mine) {
                        Projectile.Kill();
                        return;
                    }
                    break;
                }
            }

            if (mine && Projectile.timeLeft % SyncInterval == 0) {
                Projectile.netUpdate = true;
            }
            travelDist += Projectile.velocity.Length();
            float wantScale = State == 2 || hasHitTarget
                ? FullScale
                : MathHelper.Lerp(StartScale, FullScale, GodDraw.EaseOut(MathHelper.Clamp(travelDist / GrowDistance, 0f, 1f)));
            Projectile.scale = MathF.Max(Projectile.scale, wantScale);
            Lighting.AddLight(Projectile.Center, 0.55f, 0.7f, 1f);
            if (!Main.dedServ && Main.rand.NextBool(2)) {
                Dust d = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(34f * Projectile.scale, 34f * Projectile.scale), DustID.DungeonSpirit, -Projectile.velocity * 0.1f, 0, default, 1.15f);
                d.noGravity = true;
            }
        }

        private void BeginReturn(Player owner) {
            if (State == 2) {
                return;
            }
            ReleaseReturnSouls();
            //给返回瞬间一记朝向玩家的起转拉回速度
            Vector2 toOwner = (owner.Center - Projectile.Center).SafeNormalize(Vector2.UnitY);
            Projectile.velocity = toOwner * (ReturnSpeed * 0.65f);
            SetState(2);
        }

        /// <summary>剑体返回时从目标头顶开启时空裂缝落下4个80%面板追踪灵魂</summary>
        private void ReleaseReturnSouls() {
            if (soulsReleased || Projectile.owner != Main.myPlayer) {
                return;
            }
            NPC target = LockedTarget();
            if (!hasHitTarget && target == null) {
                return;
            }
            soulsReleased = true;
            Vector2 anchor = target != null ? target.Center : lastHitCenter;
            Vector2 riftCenter = anchor + new Vector2(0f, -SoulHeight);
            //于目标头顶开启全端同步的时空裂隙演出
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), riftCenter, Vector2.Zero, ModContent.ProjectileType<ElegyOfSoulsRift>(), 0, 0f, Projectile.owner);
            int damage = (int)(Projectile.damage * ElegyOfSouls.SoulMult);
            for (int i = 0; i < ReturnSouls; i++) {
                float u = ReturnSouls > 1 ? i / (float)(ReturnSouls - 1) : 0.5f;
                float offX = MathHelper.Lerp(-SoulSideSpan, SoulSideSpan, u);
                Vector2 from = riftCenter + new Vector2(offX, Main.rand.NextFloat(-16f, 16f));
                Vector2 vel = new Vector2(offX * 0.03f, 8.5f + Main.rand.NextFloat(-1f, 1.5f));
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), from, vel, ModContent.ProjectileType<ElegyOfSoulsSoul>(), damage,
                    Projectile.knockBack * 0.3f, Projectile.owner, 1f);
            }
            if (!Main.dedServ) {
                CEUtils.PlaySound("soulshine", 1.15f, riftCenter, 4, 0.55f * CEUtils.WeapSound);
                for (int i = 0; i < 14; i++) {
                    Vector2 p = riftCenter + new Vector2(Main.rand.NextFloat(-SoulSideSpan, SoulSideSpan), Main.rand.NextFloat(-12f, 12f));
                    Dust d = Dust.NewDustPerfect(p, DustID.DungeonSpirit, new Vector2(Main.rand.NextFloat(-1.5f, 1.5f), Main.rand.NextFloat(1f, 4f)), 0, default, 1.5f);
                    d.noGravity = true;
                }
            }
        }

        private void SetState(int state) {
            Projectile.ai[0] = state;
            Projectile.netUpdate = true;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            ExcaliburHitFx.Spawn(target.Center, new Color(0.85f, 0.9f, 1f, 0.5f), Color.White, DustID.SilverFlame, 1.15f);
            CEUtils.PlaySound("sf_hit", 1.1f, target.Center, 6, 0.7f * CEUtils.WeapSound);
            if (Projectile.owner != Main.myPlayer) {
                return;
            }
            lastHitCenter = target.Center;
            hasHitTarget = true;
            Projectile.ai[2] = target.whoAmI;
            if (State == 0) {
                Projectile.velocity *= 0.45f;
                SetState(1);
            }
            if (State == 1) {
                Projectile.ai[1]++;
                if (Projectile.ai[1] >= Strikes) {
                    BeginReturn(Main.player[Projectile.owner]);
                }
                else {
                    Projectile.netUpdate = true;
                }
            }
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            return Utils.CenteredRectangle(Projectile.Center, new Vector2(BaseHitbox * Projectile.scale)).Intersects(targetHitbox);
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = Projectile.GetTexture();
            Vector2 origin = tex.Size() / 2f;
            Vector2 half = Projectile.Size / 2f;
            Vector2 centerScreen = Projectile.Center - Main.screenPosition;
            int dir = spinSign == 0 ? 1 : spinSign;

            //白色残影与分形同款双层旋转刀光(SemiCircularSmear + SlashSmear)
            Main.spriteBatch.UseBlendState(BlendState.Additive);
            for (int i = Projectile.oldPos.Length - 1; i >= 1; i--) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    continue;
                }
                float t = 1f - i / (float)Projectile.oldPos.Length;
                Main.spriteBatch.Draw(tex, Projectile.oldPos[i] + half - Main.screenPosition, null, Color.White * (0.62f * t * t), Projectile.oldRot[i], origin,
                    Projectile.scale * (0.88f + 0.12f * t), SpriteEffects.None, 0f);
            }
            Texture2D bs = CEExtraAssets.SemiCircularSmear;
            Texture2D ss = CEExtraAssets.SlashSmear;
            float smearRot = Projectile.rotation + MathHelper.ToRadians(32) * -dir;
            float smearScale = Projectile.scale * (State == 2 ? 1.65f : 1.45f);
            Main.spriteBatch.Draw(bs, centerScreen, null, Color.Lerp(SmearDark, SmearLight, 0.55f) * 0.85f, smearRot, bs.Size() / 2f, smearScale, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(bs, centerScreen, null, SmearLight * 0.65f, smearRot + MathHelper.Pi, bs.Size() / 2f, smearScale * 0.9f, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(ss, centerScreen, null, Color.White * 0.88f, smearRot, ss.Size() / 2f, smearScale * 0.96f, dir > 0 ? SpriteEffects.None : SpriteEffects.FlipVertically, 0f);
            Main.spriteBatch.Draw(GodDraw.Glow, centerScreen, null, new Color(165, 205, 255) * 0.42f, 0f, GodDraw.Glow.Size() / 2f, 0.68f * Projectile.scale, SpriteEffects.None, 0f);
            Main.spriteBatch.ExitShaderRegion();

            Main.spriteBatch.Draw(tex, centerScreen, null, Color.Lerp(lightColor, Color.White, 0.55f), Projectile.rotation, origin, Projectile.scale,
                SpriteEffects.None, 0f);
            return false;
        }
    }

    /// <summary>魂之挽歌返回时于目标头顶张开的时空裂隙(纯视觉,各端同步绘制)</summary>
    public class ElegyOfSoulsRift : ModProjectile
    {
        public override string Texture => CEUtils.WhiteTexPath;

        private const int Life = 36;
        private const int OpenFrames = 8;
        private const int CloseFrames = 10;
        private const float HalfSpan = 108f;
        private const int Segments = 18;
        private static readonly Vector2[] riftPts = new Vector2[Segments];
        private static readonly Color RiftDeep = new(14, 10, 32);
        private static readonly Color RiftBlue = new(90, 155, 255);
        private static readonly Color RiftPale = new(220, 240, 255);

        private float Age => Projectile.localAI[0];

        public override void SetDefaults() {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.friendly = false;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = Life;
        }

        public override bool? CanDamage() => false;
        public override bool ShouldUpdatePosition() => false;

        public override void AI() {
            Projectile.localAI[0]++;
            float env = GodDraw.EaseOut(Math.Min(1f, Age / OpenFrames)) * GodDraw.Span(Projectile.timeLeft, 0f, CloseFrames);
            Lighting.AddLight(Projectile.Center, RiftBlue.ToVector3() * (0.9f * env));
            if (!Main.dedServ && Main.rand.NextBool(2) && env > 0.25f) {
                Vector2 p = Projectile.Center + new Vector2(Main.rand.NextFloat(-HalfSpan, HalfSpan) * env, Main.rand.NextFloat(-6f, 6f));
                Dust d = Dust.NewDustPerfect(p, DustID.DungeonSpirit, new Vector2(Main.rand.NextFloat(-0.6f, 0.6f), Main.rand.NextFloat(1.5f, 3.8f)), 0, default, 1.1f * env);
                d.noGravity = true;
            }
        }

        public override bool PreDraw(ref Color lightColor) {
            float open = GodDraw.EaseOut(Math.Min(1f, Age / OpenFrames));
            float fade = GodDraw.Span(Projectile.timeLeft, 0f, CloseFrames);
            float env = open * fade;
            if (env <= 0.01f) {
                return false;
            }
            float span = HalfSpan * open;
            float time = Main.GlobalTimeWrappedHourly;
            for (int i = 0; i < Segments; i++) {
                float u = i / (float)(Segments - 1);
                float x = MathHelper.Lerp(-span, span, u);
                float jagged = MathF.Sin(u * MathHelper.Pi) * MathF.Sin(u * 13f + Projectile.whoAmI) * 5.5f;
                riftPts[i] = Projectile.Center + new Vector2(x, jagged);
            }
            //外层冰蓝裂隙光晕 + 中层暗黑空间裂口 + 亮白边缘与中心星芒
            GodDraw.BeginAdditive();
            GodDraw.Strip(GodDraw.SoftLine, riftPts, t => 26f * MathF.Sin(t * MathHelper.Pi) * env, t => GodDraw.Add(RiftBlue, 0.78f * env));
            GodDraw.End();

            GodDraw.BeginStraightAlpha();
            GodDraw.Strip(GodDraw.SoftLineAlpha, riftPts, t => 11f * MathF.Sin(t * MathHelper.Pi) * env, t => GodDraw.Straight(RiftDeep, 0.94f * env));
            GodDraw.End();

            GodDraw.BeginAdditive();
            GodDraw.Strip(GodDraw.SoftLine, riftPts, t => 3.2f * MathF.Sin(t * MathHelper.Pi) * env, t => GodDraw.Add(RiftPale, 0.95f * env));
            GodDraw.Centered(GodDraw.ThinStar, Projectile.Center, GodDraw.Add(RiftPale, 0.85f * env), time * 1.4f, new Vector2(0.75f, 0.28f) * env);
            GodDraw.End();
            return false;
        }
    }

    /// <summary>追踪灵魂,ai[0]=1为蓝色灵魂,直飞10帧后索敌</summary>
    public class ElegyOfSoulsSoul : ModProjectile
    {
        public override string Texture => "Terraria/Images/NPC_" + NPCID.DungeonSpirit;

        public const int CruiseFrames = 6;
        public const float SeekRange = 1120f;
        public const float Speed = 22f;
        public const float Turn = 0.22f;
        private const int Frames = 3;
        private const int FrameTicks = 6;
        private const int TrailLength = 8;
        private static readonly Color PaleSoul = new(210, 230, 255);
        private static readonly Color BlueSoul = new(90, 140, 255);

        private bool Blue => Projectile.ai[0] >= 1f;

        public override void SetStaticDefaults() {
            Main.projFrames[Type] = Frames;
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 2;
        }

        public override void SetDefaults() {
            Projectile.width = 22;
            Projectile.height = 22;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 180;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
        }

        public override void AI() {
            Projectile.localAI[0]++;
            if (Projectile.localAI[0] > CruiseFrames) {
                NPC target = Projectile.FindTargetWithinRange(SeekRange);
                if (target != null) {
                    Projectile.velocity = Vector2.Lerp(Projectile.velocity, Projectile.DirectionTo(target.Center) * Speed, Turn);
                }
            }
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
            if (++Projectile.frameCounter >= FrameTicks) {
                Projectile.frameCounter = 0;
                Projectile.frame = (Projectile.frame + 1) % Frames;
            }
            Color c = Blue ? BlueSoul : PaleSoul;
            Lighting.AddLight(Projectile.Center, c.ToVector3() * 0.5f);
        }

        public override void OnKill(int timeLeft) {
            if (Main.dedServ) {
                return;
            }
            for (int i = 0; i < 8; i++) {
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.DungeonSpirit, Main.rand.NextVector2Circular(3f, 3f), 0, default, 1.2f);
                d.noGravity = true;
            }
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Rectangle frame = tex.Frame(1, Frames, 0, Projectile.frame);
            Vector2 origin = frame.Size() / 2f;
            Vector2 half = Projectile.Size / 2f;
            Color c = Blue ? BlueSoul : PaleSoul;
            GodDraw.BeginAdditive();
            for (int i = Projectile.oldPos.Length - 1; i >= 1; i--) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    continue;
                }
                float t = 1f - i / (float)Projectile.oldPos.Length;
                Main.spriteBatch.Draw(tex, Projectile.oldPos[i] + half - Main.screenPosition, frame, GodDraw.Add(c, 0.4f * t), Projectile.oldRot[i], origin, 0.9f, SpriteEffects.None, 0f);
            }
            GodDraw.Centered(GodDraw.Glow, Projectile.Center, GodDraw.Add(c, 0.5f), 0f, 0.3f);
            Main.spriteBatch.Draw(tex, Projectile.Center - Main.screenPosition, frame, GodDraw.Add(c, 0.9f), Projectile.rotation, origin, 1f, SpriteEffects.None, 0f);
            GodDraw.End();
            return false;
        }
    }
}
