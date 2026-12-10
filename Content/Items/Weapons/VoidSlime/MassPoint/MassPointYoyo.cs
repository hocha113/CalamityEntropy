using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.MassPoint
{
    //aiStyle 99悠悠球,命中不反弹,持续命中生成单颗跟随黑洞
    public class MassPointYoyo : ModProjectile
    {
        public const float MaxRange = 720f;             //射程(px,45格)
        public const int HitCooldown = 10;              //局部无敌帧
        public const float TopSpeed = 40f;              //最高速度(px/帧)
        public const int StreakFrames = 90;             //持续命中成形(帧,1.5秒)
        public const int StreakGapFrames = 30;          //断连上限(帧,0.5秒)
        public const float SingularityDamageMult = 1.25f;
        private const int TrailLength = 8;              //更新次数

        public static readonly Color TrailColor = new(88, 104, 238);
        public static readonly Color GlowColor = new(164, 92, 240);

        private int clock;                              //按帧时钟(每帧末更新推进)
        //以下仅主人端有效
        private int lastHitFrame = -StreakGapFrames - 1;
        private int streakStartFrame = -1;
        private int singularityIndex = -1;
        private Vector2 velocityBeforeHit;

        //距上次命中帧数(主人端判黑洞塌缩)
        public int FramesSinceHit => clock - lastHitFrame;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.YoyosLifeTimeMultiplier[Type] = -1f;
            ProjectileID.Sets.YoyosMaximumRange[Type] = MaxRange;
            ProjectileID.Sets.YoyosTopSpeed[Type] = TopSpeed;
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetDefaults() {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.aiStyle = ProjAIStyleID.Yoyo;
            Projectile.friendly = true;
            Projectile.penetrate = -1;
            Projectile.DamageType = DamageClass.MeleeNoSpeed;
            Projectile.tileCollide = false;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = HitCooldown;
        }

        public override void PostAI() {
            if (Projectile.FinalExtraUpdate())
                clock++;
            Lighting.AddLight(Projectile.Center, GlowColor.ToVector3() * 0.45f);
            if (Projectile.owner != Main.myPlayer)
                return;
            if (singularityIndex >= 0 && !IsOwnSingularity(Main.projectile[singularityIndex]))
                singularityIndex = -1;
            if (singularityIndex < 0 && streakStartFrame >= 0 && FramesSinceHit <= StreakGapFrames && clock - streakStartFrame >= StreakFrames) {
                singularityIndex = Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero, ModContent.ProjectileType<MassPointSingularity>(), (int)(Projectile.damage * SingularityDamageMult), 0f, Projectile.owner, Projectile.identity);
                streakStartFrame = -1;
            }
        }

        private bool IsOwnSingularity(Projectile p) => p.active && p.owner == Projectile.owner && p.type == ModContent.ProjectileType<MassPointSingularity>() && (int)p.ai[0] == Projectile.identity;

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers) {
            velocityBeforeHit = Projectile.velocity;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            //抵消原版悠悠球命中反弹,贴着目标持续输出
            Projectile.velocity = velocityBeforeHit;
            if (FramesSinceHit > StreakGapFrames)
                streakStartFrame = clock;
            lastHitFrame = clock;
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = Projectile.GetTexture();
            Texture2D glow = CEUtils.getExtraTex("Glow");
            Vector2 origin = tex.Size() / 2f;
            Vector2 half = Projectile.Size / 2f;
            for (int i = Projectile.oldPos.Length - 1; i > 0; i--) {
                if (Projectile.oldPos[i] == Vector2.Zero)
                    continue;
                float t = 1f - i / (float)Projectile.oldPos.Length;
                Main.EntitySpriteDraw(tex, Projectile.oldPos[i] + half - Main.screenPosition, null, (TrailColor with { A = 0 }) * 0.5f * t, Projectile.rotation, origin, Projectile.scale * (0.7f + 0.3f * t), SpriteEffects.None);
            }
            Vector2 pos = Projectile.Center - Main.screenPosition;
            Main.EntitySpriteDraw(glow, pos, null, (GlowColor with { A = 0 }) * 0.4f, 0f, glow.Size() / 2f, 0.2f, SpriteEffects.None);
            Main.EntitySpriteDraw(tex, pos, null, Color.Lerp(lightColor, Color.White, 0.4f), Projectile.rotation, origin, Projectile.scale, SpriteEffects.None);
            return false;
        }
    }
}
