using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using InnoVault;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using VoidSlimeNPC = CalamityEntropy.Content.NPCs.VoidSlime.VoidSlime;

namespace CalamityEntropy.Content.Projectiles.VoidSlime
{
    /// <summary>虚空史莱姆敌对弹幕基类(damage存普通档基值,命中由原版乘2与难度倍率)</summary>
    public abstract class VSlimeHostileProjectile : ModProjectile
    {
        protected const int StateGraceFrames = 20; //依附状态自毁宽限(帧)

        public virtual int DebuffType => -1; //命中减益(-1无)
        public virtual int DebuffTime => 120;
        public virtual int DefaultTimeLeft => 300;

        public override void SetDefaults() {
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.penetrate = -1;
            Projectile.aiStyle = -1;
            Projectile.timeLeft = DefaultTimeLeft;
            CooldownSlot = ImmunityCooldownID.Bosses;
            SetExtraDefaults();
        }

        public virtual void SetExtraDefaults() {
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo info) {
            if (DebuffType >= 0) {
                target.AddDebuffFixed(DebuffType, DebuffTime);
            }
        }

        /// <summary>按ai槽下标取存活本体(无效返回null)</summary>
        protected static VoidSlimeNPC OwnerBoss(float slotValue) {
            int index = (int)slotValue;
            if (index < 0 || index >= Main.maxNPCs) {
                return null;
            }
            NPC npc = Main.npc[index];
            return npc.active ? npc.ModNPC as VoidSlimeNPC : null;
        }

        /// <summary>圆与矩形相交判定</summary>
        protected static bool CircleHits(Vector2 center, float radius, Rectangle target) {
            Vector2 nearest = new Vector2(
                MathHelper.Clamp(center.X, target.Left, target.Right),
                MathHelper.Clamp(center.Y, target.Top, target.Bottom));
            return Vector2.DistanceSquared(center, nearest) <= radius * radius;
        }

        /// <summary>仅服务端清空全部敌对弹幕(由Kill同步)</summary>
        public static void ClearAll() {
            if (VaultUtils.isClient) {
                return;
            }
            foreach (Projectile p in Main.ActiveProjectiles) {
                if (p.ModProjectile is VSlimeHostileProjectile) {
                    p.Kill();
                }
            }
        }

        /// <summary>仅服务端清空指定类型弹幕</summary>
        public static void ClearType<T>() where T : VSlimeHostileProjectile {
            if (VaultUtils.isClient) {
                return;
            }
            foreach (Projectile p in Main.ActiveProjectiles) {
                if (p.ModProjectile is T) {
                    p.Kill();
                }
            }
        }

        /// <summary>统计存活的本Boss敌对弹幕数</summary>
        public static int CountAlive() {
            int count = 0;
            foreach (Projectile p in Main.ActiveProjectiles) {
                if (p.hostile && p.ModProjectile is VSlimeHostileProjectile) {
                    count++;
                }
            }
            return count;
        }

        /// <summary>通用弹体绘制(加法残影+底光+实体贴图)</summary>
        protected void DrawBolt(Texture2D tex, Rectangle frame, Color glow, float opacity, float scale, float glowScale, Vector2? stretch = null) {
            if (opacity <= 0.01f) {
                return;
            }
            Vector2 origin = frame.Size() / 2f;
            Vector2 size = (stretch ?? Vector2.One) * scale;

            GodDraw.BeginAdditive();
            for (int i = Projectile.oldPos.Length - 1; i > 0; i--) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    continue;
                }
                float t = 1f - i / (float)Projectile.oldPos.Length;
                Main.spriteBatch.Draw(tex, Projectile.oldPos[i] + Projectile.Size / 2f - Main.screenPosition, frame, GodDraw.Add(glow, 0.45f * t * opacity),
                    Projectile.rotation, origin, size * (0.55f + 0.4f * t), SpriteEffects.None, 0f);
            }
            GodDraw.Centered(GodDraw.Glow, Projectile.Center, GodDraw.Add(glow, 0.5f * opacity), 0f, glowScale * scale);
            GodDraw.End();

            Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, frame, Color.White * opacity, Projectile.rotation, origin, size, SpriteEffects.None, 0);
        }
    }
}
