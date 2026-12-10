using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.Biomes;
using CalamityEntropy.Content.Buffs;
using CalamityEntropy.Core.AI;
using CalamityEntropy.Core.CalamityRef;
using CalamityEntropy.Core.Graphics;
using InnoVault;
using InnoVault.Rigs2D.Data;
using InnoVault.Rigs2D.Runtime;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.NihilityTwin
{
    [AutoloadBossHead]
    public class ChaoticCell : ModNPC
    {
        public override void OnHitPlayer(Player target, Player.HurtInfo info) {
            target.AddDebuffFixed(ModContent.BuffType<VoidVirus>(), 270);
        }
        public override void SetStaticDefaults() {
            Main.npcFrameCount[NPC.type] = 1;
            NPCID.Sets.MustAlwaysDraw[NPC.type] = true;
            NPCID.Sets.BossBestiaryPriority.Add(Type);
            NPCID.Sets.ImmuneToRegularBuffs[NPC.type] = true;
            NPCID.Sets.NPCBestiaryDrawModifiers value = new NPCID.Sets.NPCBestiaryDrawModifiers() {
                Scale = 0.48f,
                PortraitScale = 0.56f,
                CustomTexturePath = null,
                PortraitPositionXOverride = 0,
                PortraitPositionYOverride = 0
            };
            NPCID.Sets.NPCBestiaryDrawOffset[Type] = value;
            NPCID.Sets.MPAllowedEnemies[Type] = true;
            //高速抛出时禁用原版联机平滑,改由纠偏器接管
            NPCID.Sets.NoMultiplayerSmoothingByType[Type] = true;
        }
        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry) {
            bestiaryEntry.Info.AddRange(new IBestiaryInfoElement[]
            {
                new FlavorTextBestiaryInfoElement("Mods.CalamityEntropy.NihilityTwinBestiary")
            });
        }
        public override void SetDefaults() {
            NPC.boss = true;
            NPC.width = 110;
            NPC.height = 110;
            NPC.damage = 100;
            if (Main.expertMode) {
                NPC.damage += 2;
            }
            if (Main.masterMode) {
                NPC.damage += 2;
            }
            NPC.defense = 50;
            NPC.lifeMax = 360000;
            //装灾厄读死亡/复仇,缺席仍走大师/专家兜底
            if (CECal.IsDeathMode) {
                NPC.damage += 8;
            }
            else if (CECal.IsRevengeance) {
                NPC.damage += 4;
            }
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = SoundID.NPCHit1;
            NPC.value = Item.buyPrice(1, 2, 60, 0);
            NPC.knockBackResist = 0f;
            NPC.noTileCollide = true;
            NPC.noGravity = true;
            NPC.Entropy().VoidTouchDR = 0.5f;
            NPC.dontCountMe = true;
            NPC.netAlways = true;
            SpawnModBiomes = new int[] { ModContent.GetInstance<VoidDummyBoime>().Type };
        }
        public float DamageReduction = 0.20f;
        public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers) {
            modifiers.FinalDamage *= 1f - DamageReduction;
        }
        public bool init = true;

        private readonly CEBossNetMotion netMotion = new();

        public void ForgetPrediction() {
            netMotion.ForgetPrediction();
        }

        //定长同步宿主索引与朝向(rotation 按 velocity.X 积分)
        public override void SendExtraAI(BinaryWriter writer) {
            writer.Write(NPC.realLife);
            writer.Write(NPC.rotation);
        }
        public override void ReceiveExtraAI(BinaryReader reader) {
            NPC.realLife = reader.ReadInt32();
            NPC.rotation = reader.ReadSingle();
            netMotion.OnSnapshot(NPC, 0);
        }

        //触须骨架(8 条 11 节 ChainFollow 带)
        private Rig2DInstance rig;
        [Rig2DBone("tRoot{0}", Count = TentacleCount)]
        private readonly int[] tentacleRoots = new int[TentacleCount];
        [Rig2DRibbon("tent{0}", Count = TentacleCount)]
        private readonly int[] tentacleRibbons = new int[TentacleCount];
        [Rig2DRibbon("glow{0}", Count = TentacleCount)]
        private readonly int[] glowRibbons = new int[TentacleCount];
        [Rig2DPiece("body")]
        private int bodyPiece;

        private const int TentacleCount = 8;
        private const float TentacleWobbleSpeed = 0.008f * TentacleCount;
        private const float TentacleWobbleAmp = 0.6f;

        private bool TentacleRigReady => rig != null && rig.Bound && rig.Built;

        private void EnsureTentacleRig() {
            if (rig != null) {
                return;
            }
            Vault2DRig asset = CERigAssets.ChaoticCell;
            if (asset == null || !asset.IsValid) {
                return;
            }
            rig = asset.CreateInstance(NPC.whoAmI);
            rig.Bind(this, null);
            rig.DebugVisible = !NPC.IsABestiaryIconDummy;
        }

        //根点取本帧积分后的 Center + velocity,图鉴假体缩放 0.5
        private void UpdateTentacleRig() {
            EnsureTentacleRig();
            if (rig == null || !rig.Bound) {
                return;
            }
            bool dummy = NPC.IsABestiaryIconDummy;
            rig.Scale = dummy ? 0.5f : NPC.scale;
            rig.SetRoot(NPC.Center + NPC.velocity, NPC.rotation);
            for (int k = 0; k < tentacleRoots.Length; k++) {
                float wobble = (float)Math.Cos(rig.Time * TentacleWobbleSpeed + k * 0.008f) * TentacleWobbleAmp;
                rig.SetBoneLocalRotation(tentacleRoots[k], MathHelper.Pi + wobble);
            }
            rig.Step();
        }

        //细胞仅推进触须骨架与阻尼,运动与攻击由宿主状态机写入 velocity
        public override void AI() {
            bool client = VaultUtils.isClient;
            if (client) {
                netMotion.BeginFrame(NPC);
            }
            UpdateTentacleRig();
            if (NPC.ai[2] > 0) {
                if (al < 1) {
                    al += 0.02f;
                }
                NPC.ai[2]--;
            }
            else {
                if (al > 0) {
                    al -= 0.02f;
                }
            }
            NPC.velocity *= 0.965f;
            if (NPC.realLife < 0) {
                EndNetFrame(client);
                return;
            }
            NPC.rotation += NPC.velocity.X * 0.006f;
            if (init) {
                init = false;
            }
            if (Main.GameUpdateCount % 5 == 0) {
                frame++;
                if (frame > 4) {
                    frame = 1;
                }
            }
            if (owner != null && (!owner.active || owner.life <= 0)) {
                NPC.realLife = -1;
                if (!VaultUtils.isClient) {
                    NPC.StrikeInstantKill();
                }
            }
            EndNetFrame(client);
        }

        private void EndNetFrame(bool client) {
            if (client) {
                netMotion.EndFrame(NPC);
            }
            else {
                CEBossHost.Heartbeat(NPC);
            }
        }
        public NPC owner { get { return NPC.realLife.ToNPC(); } }

        public override bool CheckActive() {
            if (NPC.realLife < 0) {
                return true;
            }
            return !owner.active;
        }
        public int frame = 1;
        public float al = 0;

        private void SetTentacleGlowVisible(bool glow) {
            for (int k = 0; k < tentacleRibbons.Length; k++) {
                rig.Ribbons[tentacleRibbons[k]].Visible = !glow;
                rig.Ribbons[glowRibbons[k]].Visible = glow;
            }
        }

        //图鉴假体不跑 AI,此处就地步进骨架并沿当前批次手铺条带
        private void DrawBestiary(SpriteBatch spriteBatch, Vector2 screenPos, Texture2D tex) {
            UpdateTentacleRig();
            if (TentacleRigReady) {
                GraphicsDevice gd = Main.graphics.GraphicsDevice;
                for (int k = 0; k < tentacleRibbons.Length; k++) {
                    Ribbon2DDef def = rig.Definition.Ribbons[tentacleRibbons[k]];
                    int[] chain = def.BoneIndices;
                    List<ColoredVertex> ve = new List<ColoredVertex>();
                    for (int i = 1; i < chain.Length; i++) {
                        Vector2 prev = rig.Bones[chain[i - 1]].Pos;
                        Vector2 cur = rig.Bones[chain[i]].Pos;
                        float jn = (float)(i - 1) / (chain.Length - 2);
                        Vector2 side = (cur - prev).ToRotation().ToRotationVector2().RotatedBy(MathHelper.PiOver2) * 6;
                        ve.Add(new ColoredVertex(cur - screenPos + side, new Vector3(jn, 1, 1), Color.White));
                        ve.Add(new ColoredVertex(cur - screenPos - side, new Vector3(jn, 0, 1), Color.White));
                    }
                    Texture2D ribbonTex = rig.Asset.RibbonTextures.Length > tentacleRibbons[k] ? rig.Asset.RibbonTextures[tentacleRibbons[k]]?.Value : null;
                    if (ve.Count >= 3 && ribbonTex != null) {
                        gd.Textures[0] = ribbonTex;
                        gd.DrawUserPrimitives(PrimitiveType.TriangleStrip, ve.ToArray(), 0, ve.Count - 2);
                    }
                }
            }
            spriteBatch.Draw(tex, NPC.Center - screenPos, null, Color.White, NPC.rotation, tex.Size() / 2, 0.5f, SpriteEffects.None, 0);
        }

        //绘制顺序:先宿主双子绳,再 8 方向加色发光层,最后正常触须与本体
        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
            Texture2D tex = NPC.getTexture();
            if (NPC.IsABestiaryIconDummy) {
                DrawBestiary(spriteBatch, screenPos, tex);
                return false;
            }
            if (NPC.realLife >= 0) {
                if (owner.ModNPC is NihilityActeriophage na) {
                    if (na.spawnAnm > 0) {
                        return false;
                    }
                    na.drawRope();
                }
                if (Main.zenithWorld) {
                    foreach (NPC n in Main.ActiveNPCs) {
                        if (n.type == owner.type && n.whoAmI != owner.whoAmI) {
                            if (n.ModNPC is NihilityActeriophage na2) {
                                if (na2.spawnAnm > 0) {
                                    return false;
                                }
                                na2.drawRope();
                            }
                        }
                    }
                }
            }
            else {
                return false;
            }
            if (!TentacleRigReady) {
                Main.EntitySpriteDraw(tex, NPC.Center - Main.screenPosition, null, Color.White, NPC.rotation, tex.Size() / 2, NPC.scale, SpriteEffects.None);
                return false;
            }

            if (al > 0) {
                SetTentacleGlowVisible(true);
                Rig2DDrawContext glowCtx = Rig2DDrawContext.World().Flat(Color.White, al);
                for (int i = 0; i < 8; i++) {
                    Vector2 ofs = MathHelper.ToRadians(i * (360f / 8f)).ToRotationVector2() * 4;
                    glowCtx.ViewOffset = Main.screenPosition - ofs;
                    for (int j = 0; j < 3; j++) {
                        Main.spriteBatch.End();
                        Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.Additive, Main.DefaultSamplerState, DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
                        Rig2DRenderer.Draw(spriteBatch, rig, in glowCtx);
                        Rig2DRibbonRenderer.DrawIndices(spriteBatch, rig, rig.Bones, in glowCtx, glowRibbons);
                    }
                }
                SetTentacleGlowVisible(false);
            }

            Main.spriteBatch.End();
            Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
            Rig2DDrawContext ctx = Rig2DDrawContext.World().Flat(Color.White);
            Rig2DRenderer.DrawAll(spriteBatch, rig, in ctx);
            Main.spriteBatch.ExitShaderRegion();
            return false;
        }

    }
}
