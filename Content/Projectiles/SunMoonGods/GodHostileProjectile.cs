using CalamityEntropy.Content.Items.Armor.Sunblaze;
using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using InnoVault;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Projectiles.SunMoonGods
{
    /// <summary>弹幕归属(转阶段与死亡清场用)</summary>
    public enum GodKind : byte
    {
        Sun,
        Moon,
    }

    /// <summary>日月双神敌对弹幕基类(damage 存普通档基值,难度由原版命中结算)</summary>
    public abstract class GodHostileProjectile : ModProjectile
    {
        public abstract GodKind Kind { get; }
        public virtual int DebuffType => Kind == GodKind.Sun ? ModContent.BuffType<SunblazeBurn>() : -1; //命中减益ID,-1无
        public virtual int DebuffTime => Kind == GodKind.Sun ? SunDirector.SunblazeBurnFrames : 120;
        public virtual int DefaultTimeLeft => 300;
        private int spawnAge; //出生后经过帧数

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

        public override bool PreAI() {
            spawnAge++;
            return true;
        }

        public override bool CanHitPlayer(Player target) {
            if (Kind == GodKind.Sun && spawnAge < SunDirector.SpawnGraceFrames) {
                return false;
            }
            return true;
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo info) {
            if (DebuffType >= 0) {
                target.AddDebuffFixed(DebuffType, DebuffTime);
            }
        }

        /// <summary>按 ai 槽 NPC 下标取有效宿主</summary>
        protected static NPC OwnerNpc<T>(float slotValue) where T : ModNPC {
            int index = (int)slotValue;
            if (index < 0 || index >= Main.maxNPCs) {
                return null;
            }
            NPC npc = Main.npc[index];
            return npc.active && npc.ModNPC is T ? npc : null;
        }

        /// <summary>仅服务端清场(Kill 自带同步)</summary>
        public static void ClearAll(GodKind kind) {
            if (VaultUtils.isClient) {
                return;
            }
            foreach (Projectile p in Main.ActiveProjectiles) {
                if (p.ModProjectile is GodHostileProjectile god && god.Kind == kind) {
                    p.Kill();
                }
            }
        }

        /// <summary>统计存活的本 Boss 敌对弹幕数</summary>
        public static int CountAlive(GodKind kind) {
            int count = 0;
            foreach (Projectile p in Main.ActiveProjectiles) {
                if (p.hostile && p.ModProjectile is GodHostileProjectile god && god.Kind == kind) {
                    count++;
                }
            }
            return count;
        }
    }
}