using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.Requiem
{
    /// <summary>安魂曲脉冲弹的治疗冷却,每个玩家各记各的</summary>
    public class RequiemPlayer : ModPlayer
    {
        public const int HealCooldownTime = 30;     //帧(每30帧回复1点)

        public int HealCooldown;

        public override void PostUpdate() {
            if (HealCooldown > 0)
                HealCooldown--;
        }

        public bool TryStartHealCooldown() {
            if (HealCooldown > 0)
                return false;
            HealCooldown = HealCooldownTime;
            return true;
        }
    }
}
