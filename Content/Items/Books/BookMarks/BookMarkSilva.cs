using CalamityEntropy.Content.Rarities;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
namespace CalamityEntropy.Content.Items.Books.BookMarks
{
    public class BookMarkSilva : BookMark
    {
        public override void SetDefaults() {
            base.SetDefaults();
            Item.rare = ModContent.RarityType<Golden>();
            Item.value = Item.buyPrice(platinum: 2, gold: 40);
        }
        public override Texture2D UITexture => BookMark.GetUITexture("Silva");
        public override Color tooltipColor => Color.Green;
        public override EBookProjectileEffect getEffect() {
            return new SilvaBMEffect();
        }
    }

    /// <summary>苍绿书签,持书每秒回2生命,命中施加3秒酸性毒液并获得3秒树妖祝福</summary>
    public class SilvaBMEffect : EBookProjectileEffect
    {
        public override void BookUpdate(Projectile projectile, bool ownerClient) {
            projectile.GetOwner().Entropy().bmSilvaRegenTime = 2;
        }
        public override void OnHitNPC(Projectile projectile, NPC target, int damageDone) {
            target.AddBuff(BuffID.Venom, 180);
            projectile.GetOwner().AddBuff(BuffID.DryadsWard, 180);
        }
    }
}