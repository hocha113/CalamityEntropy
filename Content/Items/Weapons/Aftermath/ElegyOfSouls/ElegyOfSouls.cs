using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.Aftermath.ElegyOfSouls
{
    /// <summary>魂之挽歌,三段循环(两段挥砍放追踪灵魂,三段掷剑追斩)</summary>
    public class ElegyOfSouls : ModItem
    {
        public const int BaseDamage = 130;
        public const int UseFrames = 24;
        public const float SoulMult = 0.75f;
        public const int SwingSouls = 3;
        public const float SoulSpread = 0.35f;
        public const float SoulLaunchSpeed = 12f;
        public const float ThrowMinDistance = 160f;
        public const float ThrowMaxDistance = 1000f;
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
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.knockBack = BaseKnockback;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.autoReuse = true;
            Item.UseSound = null;
            Item.shoot = ModContent.ProjectileType<ElegyOfSoulsHeld>();
            Item.shootSpeed = 12f;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.sellPrice(gold: SellGold);
        }

        public override bool MeleePrefix() => true;

        public override bool CanUseItem(Player player) => player.ownedProjectileCounts[ModContent.ProjectileType<ElegyOfSoulsThrown>()] < 1;

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
            int step = player.GetModPlayer<ElegyOfSoulsPlayer>().NextStep();
            if (step < 2) {
                Projectile.NewProjectile(source, position, velocity, type, damage, knockback, player.whoAmI, step == 0 ? -1f : 1f);
                return false;
            }
            float distance = MathHelper.Clamp(Main.MouseWorld.Distance(player.Center), ThrowMinDistance, ThrowMaxDistance);
            Vector2 dir = velocity.SafeNormalize(Vector2.UnitX);
            Projectile.NewProjectile(source, player.Center, dir * ElegyOfSoulsThrown.OutSpeed, ModContent.ProjectileType<ElegyOfSoulsThrown>(), damage, knockback,
                player.whoAmI, 0f, 0f, distance);
            CEUtils.PlaySound("sf_use", 0.6f, player.Center, volume: 0.8f * CEUtils.WeapSound);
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

    /// <summary>掷出剑刃,ai[0]0飞出/1追斩/2飞回,ai[1]已斩次数,ai[2]飞出距离</summary>
    //localAI[0]已飞路程,localAI[1]追斩帧数,主人端定态同步
    public class ElegyOfSoulsThrown : ModProjectile
    {
        public override string Texture => "CalamityEntropy/Content/Items/Weapons/Aftermath/ElegyOfSouls/ElegyOfSouls";

        public const float OutSpeed = 30f;
        public const float SeekRange = 25f * 16f;
        public const float StrikeSpeed = 34f;
        public const float StrikeTurn = 0.25f;
        public const float ReturnSpeed = 36f;
        public const float CatchDistance = 50f;
        public const int Strikes = 5;
        public const int StrikeTimeout = 180;
        public const int SoulsPerStrike = 2;
        public const float SoulHeight = 30f * 16f;
        public const float SoulSideOffset = 60f;
        private const float Spin = 0.55f;
        private const int SyncInterval = 10;
        private const int TrailLength = 10;

        private int State => (int)Projectile.ai[0];

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 2;
        }

        public override void SetDefaults() {
            Projectile.width = 60;
            Projectile.height = 60;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 10;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = 600;
        }

        public override void AI() {
            Player owner = Main.player[Projectile.owner];
            if (!owner.active || owner.dead) {
                Projectile.Kill();
                return;
            }
            bool mine = Projectile.owner == Main.myPlayer;
            Projectile.rotation += Spin * (Projectile.velocity.X >= 0f ? 1f : -1f);
            switch (State) {
                case 0:
                    Projectile.localAI[0] += Projectile.velocity.Length();
                    if (Projectile.localAI[0] >= Projectile.ai[2] && mine) {
                        SetState(1);
                    }
                    break;
                case 1:
                    Projectile.localAI[1]++;
                    NPC target = Projectile.FindTargetWithinRange(SeekRange);
                    if (target == null || Projectile.localAI[1] > StrikeTimeout) {
                        if (mine) {
                            SetState(2);
                        }
                        break;
                    }
                    Projectile.velocity = Vector2.Lerp(Projectile.velocity, Projectile.DirectionTo(target.Center) * StrikeSpeed, StrikeTurn);
                    break;
                default:
                    Vector2 toOwner = owner.Center - Projectile.Center;
                    Projectile.velocity = Vector2.Lerp(Projectile.velocity, toOwner.SafeNormalize(Vector2.UnitY) * ReturnSpeed, 0.2f);
                    if (toOwner.Length() < CatchDistance && mine) {
                        Projectile.Kill();
                        return;
                    }
                    break;
            }
            if (mine && Projectile.timeLeft % SyncInterval == 0) {
                Projectile.netUpdate = true;
            }
            Lighting.AddLight(Projectile.Center, 0.5f, 0.65f, 1f);
            if (!Main.dedServ && Main.rand.NextBool(2)) {
                Dust d = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(30f, 30f), DustID.DungeonSpirit, -Projectile.velocity * 0.1f, 0, default, 1.1f);
                d.noGravity = true;
            }
        }

        private void SetState(int state) {
            Projectile.ai[0] = state;
            Projectile.netUpdate = true;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            ExcaliburHitFx.Spawn(target.Center, new Color(0.85f, 0.9f, 1f, 0.5f), Color.White, DustID.SilverFlame, 1.2f);
            CEUtils.PlaySound("sf_hit", 1.1f, target.Center, volume: 0.8f * CEUtils.WeapSound);
            if (Projectile.owner != Main.myPlayer) {
                return;
            }
            int damage = (int)(Projectile.damage * ElegyOfSouls.SoulMult);
            for (int i = 0; i < SoulsPerStrike; i++) {
                float side = i == 0 ? -1f : 1f;
                Vector2 from = target.Center + new Vector2(side * SoulSideOffset, -SoulHeight);
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), from, new Vector2(side * 2f, 8f), ModContent.ProjectileType<ElegyOfSoulsSoul>(), damage,
                    Projectile.knockBack * 0.3f, Projectile.owner, 1f);
            }
            Projectile.ai[1]++;
            if (Projectile.ai[1] >= Strikes) {
                SetState(2);
            }
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = Projectile.GetTexture();
            Vector2 origin = tex.Size() / 2f;
            Vector2 half = Projectile.Size / 2f;
            GodDraw.BeginAdditive();
            for (int i = Projectile.oldPos.Length - 1; i >= 1; i--) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    continue;
                }
                float t = 1f - i / (float)Projectile.oldPos.Length;
                Main.spriteBatch.Draw(tex, Projectile.oldPos[i] + half - Main.screenPosition, null, GodDraw.Add(new Color(150, 190, 255), 0.5f * t), Projectile.oldRot[i], origin,
                    Projectile.scale, SpriteEffects.None, 0f);
            }
            GodDraw.Centered(GodDraw.Glow, Projectile.Center, GodDraw.Add(new Color(140, 180, 255), 0.5f), 0f, 0.7f);
            GodDraw.End();
            Main.spriteBatch.Draw(tex, Projectile.Center - Main.screenPosition, null, Color.Lerp(lightColor, Color.White, 0.5f), Projectile.rotation, origin, Projectile.scale,
                SpriteEffects.None, 0f);
            return false;
        }
    }

    /// <summary>追踪灵魂,ai[0]=1为蓝色灵魂,直飞10帧后索敌</summary>
    public class ElegyOfSoulsSoul : ModProjectile
    {
        public override string Texture => "Terraria/Images/NPC_" + NPCID.DungeonSpirit;

        public const int CruiseFrames = 10;
        public const float SeekRange = 900f;
        public const float Speed = 15f;
        public const float Turn = 0.12f;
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
