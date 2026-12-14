using CalamityEntropy.Assets.Register;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.AetherRay
{
    /// <summary>以太射线持握弹幕,停火后待射线淡完收起,枪身几何供射线与双子共用</summary>
    //ai[0]过载标记(主人端读右键同步)
    public class AetherRayHeld : ModProjectile
    {
        public override string Texture => "CalamityEntropy/Content/Items/Weapons/VoidSlime/AetherRay/AetherRay";

        #region 调参旋钮
        public const int KeepAliveFrames = 3;           //每帧续命,消失由主人端裁决
        public const float HoldForward = 10f;           //握把前移(px)
        public const float HoldDropY = 2f;              //握把下沉(px)
        //AetherRay.png(88x46,+X)相对握把像素坐标
        public const float GripX = 32f;                 //握把原点
        public const float GripY = 36f;
        public const float EmitterX = 52f;              //上下发射口(距18px)
        public const float UpperEmitterY = -21f;
        public const float LowerEmitterY = -3f;
        public const float CoreX = 0f;                  //紫色能量仓
        public const float CoreY = -10f;
        public const float ForegripX = 20f;             //前托
        public const float ForegripY = 0f;
        //肩部相对绘制中心偏移(px)
        public const float BackShoulderX = 6f;
        public const float FrontShoulderX = -4f;
        public const float ShoulderY = -2f;
        public const float OverloadBlendRate = 0.15f;
        public const float EmitterGlowSize = 20f;       //px
        public const float EmitterGlowOpacity = 0.8f;
        public const float CoreGlowSize = 30f;          //px
        public const float CoreGlowIdle = 0.35f;        //常态亮度,过载升至1
        public const float LightStrength = 0.6f;
        public const float MaxTurn = 0.09f;             //瞄准限速(rad/帧)
        //专用以太射线持续嗡鸣(prophetlaserloop,1秒纯正能量束持续声)
        public const int HumInterval = 38;              //帧
        public const float HumVolume = 0.34f;
        public const float HumPitch = -0.08f;
        public const float OverloadPitch = 0.3f;
        public const int HumInstances = 2;
        public const float StartVolume = 0.65f;
        public const float ToggleVolume = 0.55f;
        public const int SoundInstances = 2;
        private static readonly SoundStyle RayLoopSound = new("CalamityEntropy/Assets/Sounds/prophetlaserloop");
        public static readonly Color CoreViolet = new(136, 35, 159);
        #endregion

        private float overloadVisual;   //0-1过载外观
        private bool started;
        private bool seenOverload;
        private int humTimer;
        private float aimAngle;         //限速瞄准角(各端按同步鼠标推进)
        private bool aimReady;

        public bool Overloaded => Projectile.ai[0] > 0f;

        /// <summary>能量仓世界坐标(供能光带终点)</summary>
        public Vector2 CorePoint => PartPoint(Projectile.Center, Projectile.rotation.ToRotationVector2(), CoreX, CoreY);

        /// <summary>未限速鼠标方向</summary>
        public static Vector2 RawAimOf(Player player) {
            return (player.mouseWorld() - player.GetDrawCenter()).SafeNormalize(Vector2.UnitX * player.direction);
        }

        /// <summary>持握在场时返回限速瞄准方向</summary>
        public static Vector2 AimOf(Player player) {
            AetherRayHeld held = Find(player.whoAmI);
            return held != null && held.aimReady ? held.aimAngle.ToRotationVector2() : RawAimOf(player);
        }

        public static Vector2 GripPoint(Player player, Vector2 aim) {
            return player.GetDrawCenter() + new Vector2(0f, HoldDropY * player.gravDir) + aim * HoldForward;
        }

        //局部贴图点转世界坐标(朝左时Y反号)
        public static Vector2 PartPoint(Vector2 grip, Vector2 aim, float x, float y) {
            float flip = aim.X < 0f ? -1f : 1f;
            return grip + aim * x + aim.RotatedBy(MathHelper.PiOver2) * (y * flip);
        }

        public static Vector2 EmitterPoint(Player player, Vector2 aim, int side) {
            return PartPoint(GripPoint(player, aim), aim, EmitterX, side < 0 ? UpperEmitterY : LowerEmitterY);
        }

        public static AetherRayHeld Find(int owner) {
            int type = ModContent.ProjectileType<AetherRayHeld>();
            foreach (Projectile p in Main.ActiveProjectiles) {
                if (p.owner == owner && p.type == type && p.ModProjectile is AetherRayHeld held) {
                    return held;
                }
            }
            return null;
        }

        public static bool IsOverloaded(int owner) => Find(owner)?.Overloaded ?? false;

        public static float OverloadBlend(int owner) => Find(owner)?.overloadVisual ?? 0f;

        public override void SetDefaults() {
            Projectile.HeldProjSetDefaults(DamageClass.Magic);
            Projectile.netImportant = true;
            Projectile.hide = true;
            Projectile.noEnchantmentVisuals = true;
            Projectile.timeLeft = KeepAliveFrames;
        }

        public override void AI() {
            Projectile.timeLeft = KeepAliveFrames;
            //额外更新时仍按帧推进
            if (!Projectile.FinalExtraUpdate()) {
                return;
            }
            Player player = Main.player[Projectile.owner];
            if (!player.active) {
                Projectile.Kill();
                return;
            }
            if (Projectile.owner == Main.myPlayer) {
                if (ShouldDrop(player)) {
                    Projectile.Kill();
                    return;
                }
                float overload = Main.mouseRight && !player.mouseInterface ? 1f : 0f;
                if (overload != Projectile.ai[0]) {
                    Projectile.ai[0] = overload;
                    Projectile.netUpdate = true;
                }
            }
            float rawAngle = RawAimOf(player).ToRotation();
            aimAngle = aimReady ? aimAngle.AngleTowards(rawAngle, MaxTurn) : rawAngle;
            aimReady = true;
            Vector2 aim = aimAngle.ToRotationVector2();
            Vector2 grip = GripPoint(player, aim);
            int dir = aim.X < 0f ? -1 : 1;
            Projectile.Center = grip;
            Projectile.rotation = aim.ToRotation();
            Projectile.velocity = aim;
            Projectile.direction = dir;
            Projectile.spriteDirection = dir;
            player.ChangeDir(dir);
            player.heldProj = Projectile.whoAmI;
            HoldArms(player, grip, aim, dir);

            overloadVisual = MathHelper.Lerp(overloadVisual, Overloaded ? 1f : 0f, OverloadBlendRate);
            Lighting.AddLight(PartPoint(grip, aim, EmitterX, LowerEmitterY), BeamTint().ToVector3() * LightStrength);
            if (!Main.dedServ) {
                Sounds();
            }
        }

        private static bool ShouldDrop(Player player) {
            if (player.dead || player.CCed || player.noItems || player.HeldItem.type != ModContent.ItemType<AetherRay>()) {
                return true;
            }
            return player.itemAnimation <= 0 && !AetherRayBeam.AnyAlive(player.whoAmI);
        }

        //前手握把、后手托前托
        private static void HoldArms(Player player, Vector2 grip, Vector2 aim, int dir) {
            Vector2 center = player.GetDrawCenter();
            float gravDir = player.gravDir;
            Vector2 toGrip = grip - (center + new Vector2(FrontShoulderX * dir, ShoulderY * gravDir));
            player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, ArmRotation(toGrip, gravDir));
            Vector2 toForegrip = PartPoint(grip, aim, ForegripX, ForegripY) - (center + new Vector2(BackShoulderX * dir, ShoulderY * gravDir));
            player.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.Full, ArmRotation(toForegrip, gravDir));
        }

        //反重力时翻转纵轴抵消原版取反
        private static float ArmRotation(Vector2 direction, float gravDir) {
            return new Vector2(direction.X, direction.Y * gravDir).ToRotation() - MathHelper.PiOver2;
        }

        private void Sounds() {
            Vector2 at = Projectile.Center;
            if (!started) {
                started = true;
                seenOverload = Overloaded;
                CEUtils.PlaySound("VividClarityBeamAppear", 1f, at, SoundInstances, StartVolume);
            }
            if (Overloaded != seenOverload) {
                seenOverload = Overloaded;
                CEUtils.PlaySound(Overloaded ? "AscendantActivate" : "AscendantOff", 1f, at, SoundInstances, ToggleVolume);
            }
            bool firing = AetherRayBeam.AnyAlive(Projectile.owner);
            if (firing && --humTimer <= 0) {
                humTimer = HumInterval;
                SoundEngine.PlaySound(RayLoopSound with { Volume = HumVolume, Pitch = MathHelper.Clamp(HumPitch + OverloadPitch * overloadVisual, -1f, 1f), MaxInstances = HumInstances }, at);
            }
        }

        private Color BeamTint() => Color.Lerp(AetherRayBeam.BeamColor, AetherRayBeam.RainbowColor(0f), overloadVisual);

        public override bool? CanDamage() {
            return false;
        }

        public override bool ShouldUpdatePosition() {
            return false;
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D texture = TextureAssets.Projectile[Type].Value;
            bool flip = Projectile.direction < 0;
            Vector2 origin = new Vector2(GripX, flip ? texture.Height - GripY : GripY);
            Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, null, lightColor, Projectile.rotation, origin, Projectile.scale, flip ? SpriteEffects.FlipVertically : SpriteEffects.None);

            //A=0默认批次叠加光晕
            Texture2D glow = CEExtraAssets.Glow;
            Vector2 aim = Projectile.rotation.ToRotationVector2();
            Color beam = BeamTint();
            DrawSoftGlow(glow, PartPoint(Projectile.Center, aim, EmitterX, UpperEmitterY), beam, EmitterGlowSize, EmitterGlowOpacity);
            DrawSoftGlow(glow, PartPoint(Projectile.Center, aim, EmitterX, LowerEmitterY), beam, EmitterGlowSize, EmitterGlowOpacity);
            DrawSoftGlow(glow, CorePoint, Color.Lerp(CoreViolet, beam, overloadVisual), CoreGlowSize, MathHelper.Lerp(CoreGlowIdle, 1f, overloadVisual));
            return false;
        }

        private static void DrawSoftGlow(Texture2D glow, Vector2 position, Color color, float size, float opacity) {
            Main.EntitySpriteDraw(glow, position - Main.screenPosition, null, color with { A = 0 } * opacity, 0f, glow.Size() * 0.5f, size / glow.Width, SpriteEffects.None);
        }
    }
}
