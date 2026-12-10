using CalamityEntropy.Content.Buffs;
using CalamityEntropy.Content.NPCs.Acropolis.Core;
using CalamityEntropy.Core.AI;
using InnoVault;
using Microsoft.Xna.Framework.Graphics;
using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.Acropolis
{
    /// <summary>卫城机器鱼叉实体:挂架期跟随枪口,扎墙由服务端判定并同步状态字段</summary>
    public class Harpoon : ModNPC
    {
        public override void SetStaticDefaults() {
            Main.npcFrameCount[NPC.type] = 1;
            NPCID.Sets.MustAlwaysDraw[NPC.type] = true;
            NPCID.Sets.NPCBestiaryDrawOffset[Type] = new NPCID.Sets.NPCBestiaryDrawModifiers() { Hide = true };
            NPCID.Sets.MPAllowedEnemies[Type] = true;
            NPCID.Sets.NoMultiplayerSmoothingByType[Type] = true;
        }

        public override void SetDefaults() {
            NPC.aiStyle = -1;
            NPC.width = 30;
            NPC.height = 30;
            NPC.damage = 32;
            NPC.dontTakeDamage = true;
            NPC.lifeMax = 1400;
            NPC.HitSound = SoundID.NPCHit4;
            NPC.DeathSound = null;
            NPC.value = 0f;
            NPC.knockBackResist = 0f;
            NPC.noTileCollide = true;
            NPC.noGravity = true;
            NPC.dontCountMe = true;
            NPC.timeLeft *= 5;
        }

        /// <summary>宿主实体。<c>ai[0]</c> 存宿主 whoAmI,其余槽位未用</summary>
        public NPC owner => NPC.ai[0] >= 0 ? ((int)NPC.ai[0]).ToNPC() : null;

        private AcropolisMachine OwnerMachine => owner?.ModNPC as AcropolisMachine;

        /// <summary>挂在发射架上</summary>
        public bool OnLauncher = true;
        /// <summary>出膛后的「不回收」帧数,归负才开始往回收</summary>
        public int Back = 0;
        /// <summary>扎在墙里</summary>
        public bool Stuck = false;
        /// <summary>再次扎墙的冷却</summary>
        public int PullCD = 0;
        /// <summary>出膛时的速度快照,扎墙时顺着它再插进去一段</summary>
        public Vector2 sVel = Vector2.Zero;

        public override bool CanHitPlayer(Player target, ref int cooldownSlot) {
            return owner != null && owner.boss && !OnLauncher;
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo) {
            target.AddBuff(ModContent.BuffType<MechanicalTrauma>(), 180);
        }

        public override void AI() {
            CEBossHost.RunAnchoredPartFrame(NPC);
            PullCD--;
            if (NPC.localAI[1]++ == 0) {
                if (NPC.velocity.X == 0)
                    NPC.velocity.X = 0.02f;
                if (NPC.velocity.Y == 0)
                    NPC.velocity.X = 0.02f;
            }
            AcropolisMachine am = OwnerMachine;
            if (NPC.ai[0] < 0 || owner == null || !owner.active || am == null) {
                NPC.active = false;
                return;
            }
            NPC.scale = owner.scale;
            NPC.damage = owner.damage;

            if (OnLauncher) {
                NPC.Center = am.HarpoonPos;
                //本体骨架首帧之前臂门面还没建好,先按垂下(π/2)处理
                NPC.rotation = am.HarpoonArm?.BarrelDir ?? MathHelper.PiOver2;
                Stuck = false;
                NPC.velocity *= 0;
                sVel *= 0;
                return;
            }

            if (sVel == Vector2.Zero) {
                sVel = NPC.velocity;
            }
            NPC.rotation = (NPC.Center - am.HarpoonChainTail).ToRotation();

            if (!Stuck && Back-- < 0) {
                //回收:朝枪口加速并阻尼,够近就挂回架上
                NPC.noTileCollide = true;
                NPC.velocity += (am.HarpoonPos - NPC.Center).normalize() * AcropolisDirector.HarpoonReturnAccel * NPC.scale;
                NPC.velocity *= AcropolisDirector.HarpoonReturnDrag;
                if (CEUtils.getDistance(NPC.Center, am.HarpoonPos) <= NPC.velocity.Length() + AcropolisDirector.HarpoonReturnCatchPad) {
                    OnLauncher = true;
                    NPC.velocity *= 0;
                    if (!VaultUtils.isClient) {
                        NPC.netUpdate = true;
                        owner.netUpdate = true;
                    }
                }
                return;
            }

            if (!owner.HasValidTarget) {
                return;
            }
            Player target = owner.target.ToPlayer();

            //服务端判定扎墙并顺来速插深 40px 后立即同步
            if (!VaultUtils.isClient
                && NPC.noTileCollide
                && CEUtils.getDistance(owner.Center, target.Center) > AcropolisDirector.StickOwnerToTargetMin
                && CEUtils.getDistance(owner.Center, NPC.Center) > AcropolisDirector.StickOwnerToHarpoonMin
                && CEUtils.getDistance(NPC.Center, target.Center) < AcropolisDirector.StickHarpoonToTargetMax
                && CEUtils.CheckSolidTile(NPC.getRect())
                && !Stuck && !am.Jumping && PullCD <= 0) {
                PullCD = AcropolisDirector.PullCooldownFrames;
                Stuck = true;
                NPC.Center += sVel.normalize() * AcropolisDirector.StickPenetration;
                CEUtils.PlaySound("ExoHit1", 1, NPC.Center);
                NPC.netUpdate = true;
                owner.netUpdate = true;
            }

            if (!Stuck) {
                return;
            }
            NPC.velocity *= 0;
            if (CEUtils.getDistance(owner.Center, NPC.Center) > AcropolisDirector.PullReleaseDistance) {
                am.RequestHarpoonPull();
                Back = 5;
            }
            else {
                Back = -1;
                Stuck = false;
                am.ReleaseHarpoonPull();
                if (!VaultUtils.isClient) {
                    NPC.netUpdate = true;
                    owner.netUpdate = true;
                }
            }
        }

        public override void SendExtraAI(BinaryWriter writer) {
            writer.Write(OnLauncher);
            writer.Write(Stuck);
            writer.Write(Back);
            writer.Write(PullCD);
            writer.WriteVector2(sVel);
        }

        public override void ReceiveExtraAI(BinaryReader reader) {
            OnLauncher = reader.ReadBoolean();
            Stuck = reader.ReadBoolean();
            Back = reader.ReadInt32();
            PullCD = reader.ReadInt32();
            sVel = reader.ReadVector2();
            CEBossNetMotion.ClearSmoothing(NPC);
        }

        public override bool CheckActive() => owner == null || !owner.active;

        public override bool ModifyCollisionData(Rectangle victimHitbox, ref int immunityCooldownSlot, ref MultipliableFloat damageMultiplier, ref Rectangle npcHitbox) {
            npcHitbox = npcHitbox.Center.ToVector2().getRectCentered((npcHitbox.Width * NPC.scale), (npcHitbox.Height * NPC.scale));
            return true;
        }

        /// <summary>飞行中的鱼叉:先画本体骨架里的锁链带(从枪口后方到鱼叉,压在鱼叉之下),再画轮廓与鱼叉本体</summary>
        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
            AcropolisMachine am = OwnerMachine;
            if (OnLauncher || am == null)
                return false;
            //复用 AcropolisMachine 声明的轮廓贴图字段
            Texture2D harpoonOutline = AcropolisMachine.harpoonOutlineTex.Value;
            am.DrawHarpoonChain(spriteBatch);
            Texture2D harpoon3 = NPC.getTexture();
            for (float r = 0; r <= 360; r += 60) {
                Main.EntitySpriteDraw(harpoonOutline, MathHelper.ToRadians(r).ToRotationVector2() * 2 + NPC.Center - Main.screenPosition, null, Color.OrangeRed, NPC.rotation, new Vector2(70, harpoon3.Height / 2f), NPC.scale, am.dir > 0 ? SpriteEffects.None : SpriteEffects.FlipVertically);
            }
            Main.EntitySpriteDraw(harpoon3, NPC.Center - Main.screenPosition, null, drawColor, NPC.rotation, new Vector2(70, harpoon3.Height / 2f), NPC.scale, am.dir > 0 ? SpriteEffects.None : SpriteEffects.FlipVertically);
            return false;
        }
    }
}
