using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.VoidSlime;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.CelestialSlimeStaff
{
    /// <summary>天体史莱姆本体,不占栏位,按主人计数弹幕决定形态与成长</summary>
    //目标与开火仅主人端决策,ai[1]开火序号变更驱动远端图腾发光
    public class CelestialSlimeStaffSlime : ModProjectile
    {
        #region 调参旋钮
        public const float GrowthPerSlot = 0.3f;        //每多1栏增伤30%
        public const int NovaSlots = 5;                 //超新星形态栏位
        public const int SingularitySlots = 9;          //奇点形态栏位
        public const float SeekRange = 100 * 16f;       //索敌半径(px,100格)
        public const int HitboxWidth = 28;              //px
        public const int HitboxHeight = 20;             //px
        public const int KeepAliveFrames = 2;           //帧
        //悬停与跟随
        public const float HoverX = -40f;               //px
        public const float HoverY = -52f;               //px
        public const float BobAmplitude = 5f;           //px
        public const float BobSpeed = 2f;               //rad/秒
        public const float TeleportDistance = 2000f;    //px
        public const float FollowFactor = 0.12f;
        public const float FollowMaxSpeed = 18f;        //px/帧
        public const float FollowSmoothing = 0.15f;
        //三类攻击参数
        public const int EnergyInterval = 30;           //帧
        public const int EnergyCount = 3;
        public const float EnergyMult = 1f;
        public const float EnergyLaunchSpeed = 5.6f;    //px/更新(弹速-60%)
        public const float EnergySpread = 0.6f;         //rad
        public const float EnergyAimBias = 0.35f;
        public const int RayInterval = 150;             //帧(2.5秒)
        public const float RayMult = 5f;
        public const int StarInterval = 60;             //帧
        public const int StarCount = 3;
        public const float StarMult = 0.33f;
        public const float StarLaunchSpeed = 4.8f;      //px/更新(弹速-60%)
        //贴图与视效
        public const int Frames = 4;
        public const int FrameWidth = 32;               //px
        public const int FrameHeight = 22;              //px
        public const int FrameTicks = 8;                //帧
        public const float TotemOffsetY = -3f;          //px
        public const float HaloOffsetY = -18f;          //px
        public const float LightBase = 0.6f;
        public const float LightNova = 1f;
        public const float LightFire = 0.4f;
        public const float GlowDecay = 0.05f;
        public const float TotemGlowBase = 0.3f;
        public const float TotemGlowFire = 0.6f;
        public const float TotemGlowDiameter = 64f;     //px
        public const float TotemGlowGrow = 24f;         //px
        public const float NovaGlowOpacity = 0.5f;
        public const float NovaGlowDiameter = 96f;      //px
        public const float HaloBobSpeed = 3f;           //rad/秒
        public const float HaloBobAmplitude = 1f;       //px
        public const float HaloGlowOpacity = 0.4f;
        public const float HaloGlowDiameter = 36f;      //px
        public const int FlashFrames = 20;              //帧
        public const float FlashOpacity = 1.2f;
        public const float FlashDiameter = 48f;         //px
        public const float FlashGrow = 80f;             //px
        public const float FlashBurstSize = 0.7f;
        public const float FlashPitch = 1.2f;
        public const float FlashVolume = 0.5f;
        public const int FlashMaxSounds = 2;
        #endregion

        public static readonly Color HaloGlowColor = new(255, 214, 110);

        private static readonly string Dir = typeof(CelestialSlimeStaffSlime).Namespace.Replace('.', '/') + "/";
        private static Texture2D TotemTex => ModContent.Request<Texture2D>(Dir + "CelestialSlimeStaffTotem", AssetRequestMode.ImmediateLoad).Value;
        private static Texture2D HaloTex => ModContent.Request<Texture2D>(Dir + "CelestialSlimeStaffHalo", AssetRequestMode.ImmediateLoad).Value;

        private int form = -1;      //0太阳/1超新星/2奇点,-1未初始化
        private float glow;         //图腾发光(0-1)
        private int flashTimer;
        private int lastSerial;
        //攻击计时(帧),仅主人端
        private int energyTimer;
        private int rayTimer;
        private int starTimer;

        public Vector2 TotemCenter => Projectile.Center + new Vector2(0f, TotemOffsetY);

        //形态主色与拖尾色(0太阳/1超新星/2奇点)
        public static Color MainColor(int form) => form == 1 ? new Color(236, 244, 255) : form == 2 ? new Color(255, 206, 86) : new Color(255, 164, 58);
        public static Color TrailColor(int form) => form == 1 ? new Color(196, 220, 255) : form == 2 ? new Color(255, 178, 52) : new Color(255, 112, 36);

        public override void SetStaticDefaults() {
            Main.projFrames[Type] = Frames;
            Main.projPet[Type] = true;
            ProjectileID.Sets.MinionTargettingFeature[Type] = true;
        }

        public override void SetDefaults() {
            Projectile.width = HitboxWidth;
            Projectile.height = HitboxHeight;
            Projectile.minion = true;
            Projectile.minionSlots = 0f;
            Projectile.DamageType = DamageClass.Summon;
            Projectile.penetrate = -1;
            Projectile.timeLeft = KeepAliveFrames;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.netImportant = true;
        }

        public override bool? CanCutTiles() => false;
        public override bool MinionContactDamage() => false;
        public override bool? CanDamage() => false;

        public override void AI() {
            Player owner = Main.player[Projectile.owner];
            int counterType = ModContent.ProjectileType<CelestialSlimeStaffCounter>();
            int slots = 0;
            int baseDamage = 0;
            foreach (Projectile p in Main.ActiveProjectiles) {
                if (p.owner == Projectile.owner && p.type == counterType) {
                    slots++;
                    baseDamage = Math.Max(baseDamage, p.originalDamage);
                }
            }
            //无计数弹幕或增益则自然消失
            if (!owner.active || owner.dead || slots == 0 || !owner.HasBuff(ModContent.BuffType<CelestialSlimeStaffBuff>())) {
                return;
            }
            Projectile.timeLeft = KeepAliveFrames;
            Projectile.originalDamage = (int)(baseDamage * (1f + GrowthPerSlot * (slots - 1)));

            int newForm = slots >= SingularitySlots ? 2 : slots >= NovaSlots ? 1 : 0;
            if (newForm != form) {
                if (form >= 0) {
                    FormFlash(newForm);
                }
                form = newForm;
            }

            Follow(owner);
            if (++Projectile.frameCounter >= FrameTicks) {
                Projectile.frameCounter = 0;
                Projectile.frame = (Projectile.frame + 1) % Main.projFrames[Type];
            }
            int serial = (int)Projectile.ai[1];
            if (serial != lastSerial) {
                lastSerial = serial;
                glow = 1f;
            }
            glow = Math.Max(0f, glow - GlowDecay);
            if (flashTimer > 0) {
                flashTimer--;
            }
            float light = (form == 1 ? LightNova : LightBase) + LightFire * glow;
            Lighting.AddLight(Projectile.Center, MainColor(form).ToVector3() * light);

            if (Projectile.owner == Main.myPlayer) {
                Attack();
            }
        }

        private void Follow(Player owner) {
            float bob = MathF.Sin(Main.GlobalTimeWrappedHourly * BobSpeed + Projectile.identity) * BobAmplitude;
            Vector2 home = owner.MountedCenter + new Vector2(HoverX * owner.direction, HoverY + bob);
            Vector2 diff = home - Projectile.Center;
            if (diff.Length() > TeleportDistance) {
                Projectile.Center = home;
                Projectile.velocity = Vector2.Zero;
                Projectile.netUpdate = true;
                return;
            }
            Vector2 want = diff * FollowFactor;
            if (want.Length() > FollowMaxSpeed) {
                want *= FollowMaxSpeed / want.Length();
            }
            Projectile.velocity = Vector2.Lerp(Projectile.velocity, want, FollowSmoothing);
        }

        private void Attack() {
            if (energyTimer < EnergyInterval) {
                energyTimer++;
            }
            if (form >= 1 && rayTimer < RayInterval) {
                rayTimer++;
            }
            if (form >= 2 && starTimer < StarInterval) {
                starTimer++;
            }
            NPC target = FindTarget();
            if (target == null) {
                return;
            }
            IEntitySource source = Projectile.GetSource_FromThis();
            int damage = Projectile.damage;
            bool fired = false;
            if (energyTimer >= EnergyInterval) {
                energyTimer = 0;
                fired = true;
                Vector2 aim = (target.Center - TotemCenter).SafeNormalize(-Vector2.UnitY);
                Vector2 launch = Vector2.Lerp(-Vector2.UnitY, aim, EnergyAimBias).SafeNormalize(-Vector2.UnitY);
                for (int i = 0; i < EnergyCount; i++) {
                    float offset = MathHelper.Lerp(-EnergySpread, EnergySpread, i / (float)(EnergyCount - 1));
                    Projectile.NewProjectile(source, TotemCenter, launch.RotatedBy(offset) * EnergyLaunchSpeed, ModContent.ProjectileType<CelestialSlimeStaffEnergy>(),
                        (int)(damage * EnergyMult), Projectile.knockBack, Projectile.owner, target.whoAmI, form);
                }
            }
            if (form >= 1 && rayTimer >= RayInterval) {
                rayTimer = 0;
                fired = true;
                float rotation = (target.Center - TotemCenter).ToRotation();
                Projectile.NewProjectile(source, TotemCenter, Vector2.Zero, ModContent.ProjectileType<CelestialSlimeStaffRay>(),
                    (int)(damage * RayMult), 0f, Projectile.owner, rotation, form);
            }
            if (form >= 2 && starTimer >= StarInterval) {
                starTimer = 0;
                fired = true;
                float start = Main.rand.NextFloat(MathHelper.TwoPi);
                for (int i = 0; i < StarCount; i++) {
                    Vector2 velocity = (start + MathHelper.TwoPi * i / StarCount).ToRotationVector2() * StarLaunchSpeed;
                    Projectile.NewProjectile(source, TotemCenter, velocity, ModContent.ProjectileType<CelestialSlimeStaffDarkStar>(),
                        (int)(damage * StarMult), Projectile.knockBack, Projectile.owner, target.whoAmI, damage);
                }
            }
            if (fired) {
                Projectile.ai[1]++;
                Projectile.netUpdate = true;
            }
        }

        //优先主人手动锁定目标,否则取最近
        private NPC FindTarget() {
            NPC manual = Projectile.OwnerMinionAttackTargetNPC;
            if (manual != null && manual.CanBeChasedBy(Projectile) && Projectile.Distance(manual.Center) <= SeekRange) {
                return manual;
            }
            NPC best = null;
            float bestDistance = SeekRange;
            foreach (NPC npc in Main.ActiveNPCs) {
                if (!npc.CanBeChasedBy(Projectile)) {
                    continue;
                }
                float distance = Projectile.Distance(npc.Center);
                if (distance < bestDistance) {
                    bestDistance = distance;
                    best = npc;
                }
            }
            return best;
        }

        private void FormFlash(int newForm) {
            flashTimer = FlashFrames;
            if (Main.dedServ) {
                return;
            }
            VSlimeVfx.Burst(Projectile.Center, FlashBurstSize, TrailColor(newForm), MainColor(newForm));
            VSlimeVfx.Cue("soulshine", Projectile.Center, FlashPitch, FlashVolume, FlashMaxSounds);
        }

        //画序:图腾柔光→图腾→开火叠加→史莱姆→光环与切态闪光
        public override bool PreDraw(ref Color lightColor) {
            if (form < 0) {
                return false;
            }
            Texture2D sheet = TextureAssets.Projectile[Type].Value;
            Texture2D totem = TotemTex;
            Texture2D halo = HaloTex;
            Texture2D soft = GodDraw.Glow;
            Vector2 center = Projectile.Center;
            Vector2 totemPos = TotemCenter;
            Vector2 haloPos = center + new Vector2(0f, HaloOffsetY + MathF.Sin(Main.GlobalTimeWrappedHourly * HaloBobSpeed) * HaloBobAmplitude);
            Vector2 totemScreen = (totemPos - Main.screenPosition).Floor();
            Color main = MainColor(form);
            Color trail = TrailColor(form);
            float flash = flashTimer / (float)FlashFrames;

            GodDraw.BeginAdditive();
            GodDraw.Centered(soft, totemPos, GodDraw.Add(trail, TotemGlowBase + TotemGlowFire * glow), 0f, (TotemGlowDiameter + TotemGlowGrow * glow) / soft.Width);
            if (form == 1) {
                GodDraw.Centered(soft, center, GodDraw.Add(Color.White, NovaGlowOpacity), 0f, NovaGlowDiameter / soft.Width);
            }
            GodDraw.End();

            Main.spriteBatch.Draw(totem, totemScreen, null, Color.White, 0f, totem.Size() / 2f, 1f, SpriteEffects.None, 0f);
            if (glow > 0f) {
                GodDraw.BeginAdditive();
                Main.spriteBatch.Draw(totem, totemScreen, null, GodDraw.Add(main, glow), 0f, totem.Size() / 2f, 1f, SpriteEffects.None, 0f);
                GodDraw.End();
            }

            Rectangle frame = new Rectangle(form * FrameWidth, Projectile.frame * FrameHeight, FrameWidth, FrameHeight);
            Main.spriteBatch.Draw(sheet, (center - Main.screenPosition).Floor(), frame, Color.White, 0f, frame.Size() / 2f, 1f, SpriteEffects.None, 0f);

            GodDraw.BeginAdditive();
            GodDraw.Centered(soft, haloPos, GodDraw.Add(HaloGlowColor, HaloGlowOpacity), 0f, HaloGlowDiameter / soft.Width);
            Main.spriteBatch.Draw(halo, (haloPos - Main.screenPosition).Floor(), null, Color.White, 0f, halo.Size() / 2f, 1f, SpriteEffects.None, 0f);
            if (flash > 0f) {
                GodDraw.Centered(soft, center, GodDraw.Add(Color.White, FlashOpacity * flash), 0f, (FlashDiameter + FlashGrow * (1f - flash)) / soft.Width);
            }
            GodDraw.End();
            return false;
        }
    }
}
