using CalamityEntropy.Content.Buffs.VoidSlime;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using System;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.VoidSlime
{
    /// <summary>
    /// 限制圈:圈心40格/秒追本体,各端同算并同步校正
    /// 圈外吸力/衰变与宇宙空间仅作用本地玩家,近边16格显弧
    /// </summary>
    public partial class VoidSlime
    {
        private const float ArenaDeadzone = 24f; //防抖死区(px)
        private const float RevealHalfArc = 0.42f; //显弧半张角上限(弧度)
        private const float RevealBandWidth = 70f; //px
        private const int RevealSegments = 40;

        private void UpdateArena() {
            if (!Context.ArenaActive) {
                return;
            }
            float step = stateMachine?.CurrentState is States.VSlimeEntranceState ? VSlimeDirector.ArenaEntranceStep : VSlimeDirector.ArenaRadiusStep;
            Context.ArenaRadius = MoveToward(Context.ArenaRadius, Context.ArenaRadiusTarget, step);
            if (Context.ArenaFollow) {
                Vector2 diff = NPC.Center - Context.ArenaCenter;
                float dist = diff.Length();
                if (dist > ArenaDeadzone) {
                    Context.ArenaCenter += diff / dist * Math.Min(VSlimeDirector.ArenaFollowSpeed, dist - ArenaDeadzone);
                }
            }
            if (!Main.dedServ) {
                ApplyLocalPlayerEffects();
            }
        }

        private void ApplyLocalPlayerEffects() {
            Player player = Main.LocalPlayer;
            if (!player.active || player.dead || player.ghost || player.Distance(NPC.Center) > VSlimeDirector.MaxFindDistance) {
                return;
            }
            //二阶段起维持宇宙空间
            if (Phase >= VSlimeForm.Singularity) {
                player.AddBuff(ModContent.BuffType<CosmicSpace>(), VSlimeDirector.CosmicRefreshFrames);
            }

            //黑洞吸力按距衰减至40%
            if (Context.PullStrength > 0f && Context.PullRange > 0f) {
                Vector2 toHole = NPC.Center - player.Center;
                float holeDist = toHole.Length();
                if (holeDist > 40f && holeDist < Context.PullRange) {
                    float falloff = 1f - 0.6f * holeDist / Context.PullRange;
                    PushPlayer(player, toHole / holeDist * (Context.PullStrength * falloff));
                }
            }

            Vector2 toCenter = Context.ArenaCenter - player.Center;
            float dist = toCenter.Length();
            float over = dist - Context.ArenaRadius;
            if (over > 0f && dist > 1f) {
                Vector2 inward = toCenter / dist;
                //仅开场首次扩散期间只吸不附衰变,转阶段与尾杀越界照常施加衰变
                if (!Context.DeathFinished && (Phase >= VSlimeForm.Maelstrom || Context.ArenaRadius >= Context.ArenaRadiusTarget - 1f)) {
                    player.AddBuff(ModContent.BuffType<CosmicDecay>(), VSlimeDirector.DecayRefreshFrames);
                }
                float pull = VSlimeDirector.ArenaPullSpeed * MathHelper.Clamp(over / VSlimeDirector.ArenaPullFullDepth, 0.2f, 1f);
                PushPlayer(player, inward * pull);
                float outward = Vector2.Dot(player.velocity, -inward);
                if (outward > 0f) {
                    player.velocity += inward * (outward * 0.5f);
                }
            }
        }

        /// <summary>直接位移并走物块碰撞防卡墙</summary>
        public static void PushPlayer(Player player, Vector2 delta) {
            Vector2 allowed = Collision.TileCollision(player.position, delta, player.width, player.height, true, true, (int)player.gravDir);
            player.position += allowed;
        }

        /// <summary>本地玩家近边16格内绘制三层半透明弧带</summary>
        private void DrawArenaReveal(VSlimeStateContext c) {
            if (!c.ArenaActive || Main.dedServ) {
                return;
            }
            Player player = Main.LocalPlayer;
            Vector2 rel = player.Center - c.ArenaCenter;
            float dist = rel.Length();
            float gap = c.ArenaRadius - dist;
            float near = 1f - MathHelper.Clamp(gap / VSlimeDirector.ArenaRevealDistance, 0f, 1f);
            if (near <= 0.01f || c.ArenaRadius < 100f) {
                return;
            }
            float facing = rel.ToRotation();
            float half = RevealHalfArc * (0.45f + 0.55f * near);
            float strength = near * near;
            float pulse = 0.85f + 0.15f * MathF.Sin(drawClock * 0.08f);
            GodDraw.BeginAdditive();
            for (int band = 0; band < 3; band++) {
                float radius = c.ArenaRadius + (band == 0 ? 10f : band == 1 ? 0f : -RevealBandWidth * 0.8f);
                float width = band == 0 ? RevealBandWidth * 0.5f : band == 1 ? 3f : RevealBandWidth;
                Color color = band == 1 ? VSlimeVfx.Lavender : VSlimeVfx.VoidBright;
                float alpha = (band == 1 ? 0.55f : band == 0 ? 0.22f : 0.08f) * strength * pulse;
                DrawArc(c.ArenaCenter, radius, width, facing - half, half * 2f, color, alpha);
            }
            GodDraw.End();
        }

        private static readonly Vector2[] arcPoints = new Vector2[RevealSegments + 1];

        /// <summary>两端渐隐的三角条弧带</summary>
        private static void DrawArc(Vector2 center, float radius, float halfWidth, float start, float arc, Color color, float alpha) {
            for (int i = 0; i <= RevealSegments; i++) {
                arcPoints[i] = center + (start + arc * i / RevealSegments).ToRotationVector2() * radius;
            }
            GodDraw.Strip(GodDraw.SoftLine, arcPoints, _ => halfWidth, t => {
                float fade = MathF.Sin(t * MathHelper.Pi);
                return GodDraw.Add(color, alpha * fade * fade);
            });
        }
    }
}
