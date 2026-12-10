using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess
{
    /// <summary>烈日裁决期间本地镜头朝太阳女神平滑偏移(保证玩家在屏内,仅本地计算)</summary>
    public sealed class SunGoddessCamera : ModSystem
    {
        private const float EdgeMargin = 160f;
        private const float Bias = 0.12f; //屏内额外偏向比例
        private const float Ease = 0.06f;

        private static Vector2 shift;

        public override void ModifyScreenPosition() {
            if (Main.dedServ || Main.gameMenu) {
                return;
            }
            Vector2 desired = Vector2.Zero;
            int index = NPC.FindFirstNPC(ModContent.NPCType<SunGoddess>());
            if (index >= 0 && Main.npc[index].ModNPC is SunGoddess god && god.Context != null && god.Context.CameraPull > 0f) {
                Vector2 screen = new Vector2(Main.screenWidth, Main.screenHeight);
                Vector2 center = Main.screenPosition + screen * 0.5f;
                Vector2 limit = screen * 0.5f / Main.GameViewMatrix.Zoom - new Vector2(EdgeMargin);
                Vector2 need = Main.npc[index].Center - center;
                desired = need - Vector2.Clamp(need, -limit, limit) + need * Bias;
                Vector2 self = Main.LocalPlayer.Center - center;
                desired = Vector2.Clamp(desired, self - limit, self + limit) * god.Context.CameraPull;
            }
            shift = Vector2.Lerp(shift, desired, Ease);
            if (shift.LengthSquared() < 0.25f && desired == Vector2.Zero) {
                shift = Vector2.Zero;
                return;
            }
            Main.screenPosition += shift;
        }

        public override void OnWorldUnload() {
            shift = Vector2.Zero;
        }
    }
}
