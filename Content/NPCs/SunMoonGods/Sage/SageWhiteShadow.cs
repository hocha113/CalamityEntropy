using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage
{
    /// <summary>影状态白影先知(ai[0]=本体下标,ai[1]=序号,ai[2]=存活帧,ai[3]=散场帧;第3只下标2共享血量可受击,仅服务端销毁)</summary>
    public class SageWhiteShadow : ModNPC
    {
        public override string Texture => "CalamityEntropy/Assets/BCL/StarmoonSage"; //贴图头朝下

        private const float DrawScale = 0.55f;
        private const float GlowScale = 2.4f;
        private static readonly Color GlowColor = new(190, 210, 255);

        private float Age => NPC.ai[2];
        private float DismissAge => NPC.ai[3];
        private bool Vulnerable => (int)NPC.ai[1] == SageDirector.ShadowVulnerable;
        private bool Formed => Age >= SageDirector.ShadowFormFrames;

        public override void SetStaticDefaults() {
            Main.npcFrameCount[Type] = 1;
            NPCID.Sets.ImmuneToAllBuffs[Type] = true;
            NPCID.Sets.NPCBestiaryDrawOffset[Type] = new NPCID.Sets.NPCBestiaryDrawModifiers() { Hide = true };
        }

        public override void SetDefaults() {
            NPC.aiStyle = -1;
            NPC.width = 80;
            NPC.height = 80;
            NPC.damage = SageDirector.ShadowContactDamage;
            NPC.defense = SageDirector.BaseDefense;
            NPC.lifeMax = SageDirector.BaseLife;
            NPC.knockBackResist = 0f;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.netAlways = true;
            NPC.dontTakeDamage = true;
            NPC.npcSlots = 0f;
            NPC.value = 0f;
            NPC.HitSound = SoundID.NPCHit5;
            NPC.DeathSound = null;
        }

        private StarmoonSage Owner() {
            int index = (int)NPC.ai[0];
            if (index < 0 || index >= Main.maxNPCs) {
                return null;
            }
            NPC owner = Main.npc[index];
            return owner.active && owner.ModNPC is StarmoonSage sage && sage.Context != null ? sage : null;
        }

        public override bool CheckActive() => false;

        /// <summary>隐藏头顶血条(共享本体 Boss 血条)</summary>
        public override bool? DrawHealthBar(byte hbPosition, ref float scale, ref Vector2 position) => false;

        public override void AI() {
            StarmoonSage sage = Owner();
            if (sage == null || sage.Context.Dying || sage.CurrentStateIndex != SageStateIndex.Shadow) {
                if (Main.netMode != NetmodeID.MultiplayerClient) {
                    NPC.active = false;
                    NPC.netUpdate = true;
                }
                return;
            }
            NPC.ai[2]++;
            bool dismiss = sage.Context.ShadowsDismiss;
            if (dismiss) {
                NPC.ai[3]++;
            }
            if (Vulnerable) {
                NPC.realLife = sage.NPC.whoAmI;
            }
            NPC.dontTakeDamage = !Vulnerable || !Formed || dismiss;

            Player target = Main.player[sage.NPC.target];
            if (dismiss) {
                NPC.velocity *= 0.85f;
                if (DismissAge >= SageDirector.ShadowFadeFrames && Main.netMode != NetmodeID.MultiplayerClient) {
                    NPC.active = false;
                    NPC.netUpdate = true;
                }
            }
            else if (Formed && target.active && !target.dead) {
                Vector2 desired = NPC.DirectionTo(target.Center) * SageDirector.ShadowSpeed;
                NPC.velocity = Vector2.Lerp(NPC.velocity, desired, SageDirector.ShadowTurn);
                if (NPC.velocity.Length() > SageDirector.ShadowSpeed) {
                    NPC.velocity = NPC.velocity.SafeNormalize(Vector2.Zero) * SageDirector.ShadowSpeed;
                }
            }
            else {
                NPC.velocity *= 0.9f;
            }
            //贴图头朝下,按航向旋转
            float heading = NPC.velocity.LengthSquared() > 1f ? NPC.velocity.ToRotation() : (target.Center - NPC.Center).ToRotation();
            NPC.rotation = NPC.rotation.AngleLerp(heading - MathHelper.PiOver2, 0.15f);

            if (!Main.dedServ && Alpha > 0.3f && Main.rand.NextBool(2)) {
                Dust d = Dust.NewDustPerfect(NPC.Center + Main.rand.NextVector2Circular(60f, 60f), DustID.MagicMirror, -NPC.velocity * 0.2f, 0, Color.White,
                    Main.rand.NextFloat(0.9f, 1.4f));
                d.noGravity = true;
            }
        }

        /// <summary>浮现与散场透明度</summary>
        private float Alpha {
            get {
                float form = MathHelper.Clamp(Age / SageDirector.ShadowFormFrames, 0f, 1f);
                float fade = 1f - MathHelper.Clamp(DismissAge / SageDirector.ShadowFadeFrames, 0f, 1f);
                return form * fade;
            }
        }

        public override bool CanHitPlayer(Player target, ref int cooldownSlot) {
            cooldownSlot = ImmunityCooldownID.Bosses;
            return Formed && DismissAge <= 0f;
        }

        public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers) {
            StarmoonSage sage = Owner();
            if (sage != null) {
                modifiers.FinalDamage *= 1f - sage.CurrentDamageReduction;
            }
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) => false;

        /// <summary>绘制冷白辉光(需 BeginAdditive)</summary>
        internal void DrawGlow() {
            float a = Alpha;
            if (a <= 0.01f) {
                return;
            }
            float pulse = 0.9f + 0.1f * MathF.Sin(Main.GlobalTimeWrappedHourly * 6f + NPC.whoAmI);
            GodDraw.Centered(GodDraw.Glow, NPC.Center, GodDraw.Add(GlowColor, 0.45f * a * pulse), 0f, GlowScale);
            GodDraw.Centered(GodDraw.Glow, NPC.Center, GodDraw.Add(Color.White, 0.35f * a), 0f, GlowScale * 0.45f);
        }

        /// <summary>绘制纯白剪影与三道尾随残影(需 VDRimHalo Immediate 批次)</summary>
        internal void DrawSilhouette(Effect halo) {
            float a = Alpha;
            if (a <= 0.01f) {
                return;
            }
            Texture2D tex = TextureAssets.Npc[Type].Value;
            Vector2 origin = tex.Size() / 2f;
            Vector2 pos = NPC.Center - Main.screenPosition;
            for (int i = 3; i >= 1; i--) {
                ApplySilhouette(halo, tex, GlowColor, 0.25f * a * (1f - i / 4f));
                Main.spriteBatch.Draw(tex, pos - NPC.velocity * (2.5f * i), null, Color.White, NPC.rotation, origin, DrawScale, SpriteEffects.None, 0f);
            }
            ApplySilhouette(halo, tex, Color.White, a);
            Main.spriteBatch.Draw(tex, pos, null, Color.White, NPC.rotation, origin, DrawScale, SpriteEffects.None, 0f);
        }

        /// <summary>将 VDRimHalo 设为纯色剪影模式</summary>
        private static void ApplySilhouette(Effect halo, Texture2D tex, Color color, float opacity) {
            halo.Parameters["uTime"]?.SetValue(Main.GlobalTimeWrappedHourly);
            halo.Parameters["uOpacity"]?.SetValue(opacity);
            halo.Parameters["uColor"]?.SetValue(color.ToVector3());
            halo.Parameters["uHotColor"]?.SetValue(color.ToVector3());
            halo.Parameters["uHeat"]?.SetValue(0f);
            halo.Parameters["uFlash"]?.SetValue(0f);
            halo.Parameters["uErode"]?.SetValue(0f);
            halo.Parameters["uNoiseScroll"]?.SetValue(Vector2.Zero);
            halo.Parameters["uRadialScroll"]?.SetValue(0f);
            halo.Parameters["uRadialMix"]?.SetValue(0f);
            halo.Parameters["uFrameCenter"]?.SetValue(new Vector2(0.5f));
            halo.Parameters["uImageSize"]?.SetValue(tex.Size());
            halo.CurrentTechnique.Passes[0].Apply();
        }
    }
}
