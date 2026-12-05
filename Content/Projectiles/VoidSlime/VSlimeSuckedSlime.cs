using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using VSlimeVfx = CalamityEntropy.Content.NPCs.VoidSlime.VSlimeVfx;

namespace CalamityEntropy.Content.Projectiles.VoidSlime
{
    /// <summary>
    /// 归墟里被吸向漩涡的原版史莱姆:ai[0] 外观序号,ai[1] 每帧绕漩涡转的角度(0 为直线吸入),ai[2] 漩涡(本体)的下标
    /// 位置按极坐标推:半径每帧缩 SuckSpeed,角度加 ai[1],各端只靠出生点就算得一致;离漩涡近了沿径向拉长、压暗、融进去
    /// 同屏可能上百只,绘制由 VSlimeRenderer 集中做;伤害 108 / 216 / 324
    /// </summary>
    public class VSlimeSuckedSlime : VSlimeBatchedProjectile
    {
        public override string Texture => "Terraria/Images/NPC_1";
        public override int DefaultTimeLeft => 900;

        /// <summary>外观:原版 NPC 号与染色;NPC_1 是灰白底图,蓝绿紫粉黄红黑丛林都是它染出来的</summary>
        private static readonly (int Npc, Color Tint)[] Looks = {
            (NPCID.BlueSlime, new Color(0, 80, 255)),
            (NPCID.BlueSlime, new Color(0, 220, 40)),
            (NPCID.BlueSlime, new Color(200, 0, 255)),
            (NPCID.BlueSlime, new Color(255, 130, 200)),
            (NPCID.BlueSlime, new Color(255, 255, 0)),
            (NPCID.BlueSlime, new Color(255, 0, 0)),
            (NPCID.BlueSlime, new Color(40, 40, 50)),
            (NPCID.BlueSlime, new Color(143, 215, 29)),
            (NPCID.IceSlime, Color.White),
            (NPCID.SandSlime, Color.White),
            (NPCID.LavaSlime, Color.White),
            (NPCID.DungeonSlime, Color.White),
            (NPCID.CorruptSlime, Color.White),
            (NPCID.Crimslime, Color.White),
            (NPCID.IlluminantSlime, Color.White),
            (NPCID.RainbowSlime, Color.White),
            (NPCID.QueenSlimeMinionBlue, Color.White),
            (NPCID.QueenSlimeMinionPink, Color.White),
            (NPCID.QueenSlimeMinionPurple, Color.White),
            (NPCID.GoldenSlime, Color.White),
        };

        public static int LookCount => Looks.Length;

        private Vector2 origin;
        private float radius;
        private float angle;
        private bool placed;

        public override void SetExtraDefaults() {
            Projectile.width = 34;
            Projectile.height = 26;
        }

        public override void AI() {
            var boss = OwnerBoss(Projectile.ai[2]);
            if (boss == null) {
                Projectile.Kill();
                return;
            }
            if (!placed) {
                placed = true;
                origin = boss.NPC.Center;
                Vector2 rel = Projectile.Center - origin;
                radius = rel.Length();
                angle = rel.ToRotation();
            }
            radius -= VSlimeDirector.SuckSpeed * (1f + Merge * 1.5f);
            angle += Projectile.ai[1];
            Vector2 next = origin + angle.ToRotationVector2() * radius;
            Projectile.velocity = next - Projectile.Center;
            //远处保持直立,开始融进漩涡时才转成头朝漩涡、沿径向拉长
            Projectile.rotation = 0f.AngleLerp((origin - next).ToRotation() + MathHelper.PiOver2, Merge);
            Projectile.frameCounter++;
            if (radius < 60f) {
                if (!Main.dedServ) {
                    VSlimeVfx.Stardust(Projectile.Center, 3, 1f, 3f, 0.8f);
                }
                Projectile.Kill();
            }
        }

        /// <summary>融进漩涡的程度 0..1</summary>
        internal float Merge => placed ? MathHelper.Clamp(1f - (radius - 60f) / (VSlimeDirector.SuckMergeRadius - 60f), 0f, 1f) : 0f;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => Merge < 0.7f && projHitbox.Intersects(targetHitbox);

        /// <summary>原版贴图按帧画,靠近漩涡时沿径向拉长、变暗、变透明</summary>
        internal override void DrawSolid(SpriteBatch sb) {
            (int npc, Color tint) = Looks[Math.Clamp((int)Projectile.ai[0], 0, Looks.Length - 1)];
            //彩虹史莱姆的贴图是白底,原版按时间轮换色相
            if (npc == NPCID.RainbowSlime) {
                tint = Main.hslToRgb((Main.GlobalTimeWrappedHourly * 0.4f + Projectile.identity * 0.13f) % 1f, 1f, 0.6f);
            }
            Main.instance.LoadNPC(npc);
            Texture2D tex = TextureAssets.Npc[npc].Value;
            int frames = Math.Max(1, Main.npcFrameCount[npc]);
            int frame = Projectile.frameCounter / 8 % Math.Min(frames, 2);
            Rectangle source = tex.Frame(1, frames, 0, frame);
            float merge = Merge;
            float appear = MathHelper.Clamp(Projectile.frameCounter / 12f, 0f, 1f);
            Vector2 scale = new Vector2(1.15f * (1f - 0.6f * merge), 1.15f * (1f + 2.2f * merge));
            Color color = Color.Lerp(tint, new Color(40, 10, 70), merge) * (0.85f * appear * (1f - merge * 0.85f));
            sb.Draw(tex, Projectile.Center - Main.screenPosition, source, color, Projectile.rotation, source.Size() / 2f, scale, SpriteEffects.None, 0f);
        }
    }
}
