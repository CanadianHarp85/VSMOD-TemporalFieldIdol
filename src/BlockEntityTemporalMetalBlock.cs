using System;
using System.Collections.Generic;
using System.Text;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace TemporalField
{
    /// <summary>
    /// Metal Block. Dormant until fed temporal gears.
    ///   Stage 1 (12 gears): 30-block barrier creatures cannot cross into; no spawns in 3x3 chunks.
    ///   Stage 2 (24): no spawns in 5x5 chunks.
    ///   Stage 3 (36, full): no spawns in 7x7 chunks, block lights up (sky blue).
    /// Creatures inside the barrier are thrown out. Gears stay in the block when it is broken.
    /// </summary>
    public class BlockEntityTemporalMetalBlock : BlockEntity, ISpawnBlocker
    {
        public const int MaxStages = 3;
        private const int ChunkSize = 32; // GlobalConstants.ChunkSize

        private int gears;
        private long tickListenerId;
        private Vec3d center;

        // Last known position of each creature seen outside the barrier.
        // If one of them turns up inside, it gets put back there.
        private readonly Dictionary<long, Vec3d> lastOutside = new Dictionary<long, Vec3d>();

        private static TemporalFieldConfig Cfg => TemporalFieldModSystem.Config;

        public int Gears => gears;
        public int MaxGears => Cfg.GearsPerStage * MaxStages;
        public int Stage => Math.Min(gears / Cfg.GearsPerStage, MaxStages);
        public bool Active => Stage >= 1;
        /// <summary>1 at stage 1 (3x3), 2 at stage 2 (5x5), 3 at stage 3 (7x7).</summary>
        public int ChunkRadius => Active ? Cfg.BaseChunkRadius + Stage - 1 : -1;

        public override void Initialize(ICoreAPI api)
        {
            base.Initialize(api);
            if (api.Side != EnumAppSide.Server) return;

            center = new Vec3d(Pos.X + 0.5, Pos.Y + 0.5, Pos.Z + 0.5);
            TemporalFieldModSystem.Register(Pos, this);
            tickListenerId = RegisterGameTickListener(OnServerTick, Math.Max(20, Cfg.TickIntervalMs));
        }

        // ---------------- Charging ----------------

        public static bool HasHammerAndGear(IPlayer player, out ItemSlot gearSlot)
        {
            gearSlot = null;
            var ent = player?.Entity;
            if (ent == null) return false;
            ItemSlot right = ent.RightHandItemSlot, left = ent.LeftHandItemSlot;

            if (IsHammer(right) && IsGear(left)) { gearSlot = left; return true; }
            if (IsHammer(left) && IsGear(right)) { gearSlot = right; return true; }
            return false;
        }

        private static bool IsHammer(ItemSlot slot)
        {
            var code = slot?.Itemstack?.Collectible?.Code;
            return code != null && FieldUtil.MatchesAny(code.ToString(), Cfg.HammerCodes);
        }

        private static bool IsGear(ItemSlot slot)
        {
            var code = slot?.Itemstack?.Collectible?.Code;
            return code != null && code.ToString() == "game:gear-temporal";
        }

        public void TryAddGear(IPlayer player)
        {
            if (!HasHammerAndGear(player, out ItemSlot gearSlot)) return;
            var sp = player as IServerPlayer;

            if (gears >= MaxGears)
            {
                sp?.SendMessage(GlobalConstants.GeneralChatGroup, Lang.Get("temporalfield:msg-full", MaxGears), EnumChatType.Notification);
                return;
            }

            int oldStage = Stage;
            gearSlot.TakeOut(1);
            gearSlot.MarkDirty();
            gears++;

            // Only runs on the server, so no player is excluded: whoever adds the gear hears it too.
            Api.World.PlaySoundAt(new AssetLocation("game:sounds/effect/anvilhit"), Pos.X + 0.5, Pos.Y + 0.5, Pos.Z + 0.5, null, true, 16);

            if (Stage != oldStage)
            {
                sp?.SendMessage(GlobalConstants.GeneralChatGroup,
                    Lang.Get("temporalfield:msg-stage" + Stage), EnumChatType.Notification);
                UpdateLitState();
            }
            MarkDirty(true);
        }

        /// <summary>Swap between the dormant and lit block variants (the block entity is kept).</summary>
        private void UpdateLitState()
        {
            string want = Stage >= MaxStages ? "lit" : "dormant";
            if (Block.Variant?["state"] == want) return;
            Block newBlock = Api.World.GetBlock(Block.CodeWithVariant("state", want));
            if (newBlock != null) Api.World.BlockAccessor.ExchangeBlock(newBlock.Id, Pos);
        }

        // ---------------- Barrier ----------------

        private void OnServerTick(float dt)
        {
            if (!Active)
            {
                lastOutside.Clear();
                return;
            }

            double r = Cfg.BlockBarrierRadius;
            double band = r + 4; // watch a ring just outside the wall
            Entity[] entities = Api.World.GetEntitiesAround(center, (float)band, (float)Cfg.BlockBarrierVerticalRadius, FieldUtil.IsTarget);

            var seen = new HashSet<long>();
            if (entities != null)
            {
                foreach (Entity e in entities)
                {
                    FieldUtil.Outward(e, center, Api.World.Rand, out double nx, out double nz, out double dist);

                    if (FieldUtil.IsProjectile(e))
                    {
                        if (Cfg.BlockDeflectsProjectiles && dist <= r + 1) FieldUtil.Deflect(e, nx, nz);
                        continue;
                    }

                    long id = e.EntityId;
                    if (dist > r)
                    {
                        lastOutside[id] = e.Pos.XYZ.Clone();
                        seen.Add(id);
                    }
                    else if (lastOutside.TryGetValue(id, out Vec3d back))
                    {
                        // Crossed the wall: put it back where it last stood outside.
                        e.Pos.Motion.Set(0, 0, 0);
                        e.TeleportToDouble(back.X, back.Y, back.Z);
                        seen.Add(id);
                    }
                    else
                    {
                        // Caught inside: throw it outward until it's past the wall.
                        var m = e.Pos.Motion;
                        m.X = nx * Cfg.BarrierThrowStrength;
                        m.Z = nz * Cfg.BarrierThrowStrength;
                        if (e.OnGround) m.Y = Math.Max(m.Y, 0.2);
                    }
                }
            }

            // Forget creatures that wandered off or died
            if (lastOutside.Count > seen.Count)
            {
                var stale = new List<long>();
                foreach (var id in lastOutside.Keys) if (!seen.Contains(id)) stale.Add(id);
                foreach (var id in stale) lastOutside.Remove(id);
            }
        }

        // ---------------- Spawn blocking ----------------

        public bool BlocksSpawnAt(Vec3d p)
        {
            int cr = ChunkRadius;
            if (cr < 0) return false;
            int bcx = Pos.X / ChunkSize, bcz = Pos.Z / ChunkSize;
            int scx = (int)Math.Floor(p.X / ChunkSize), scz = (int)Math.Floor(p.Z / ChunkSize);
            return Math.Abs(scx - bcx) <= cr && Math.Abs(scz - bcz) <= cr;
        }

        // ---------------- Save / info / break ----------------

        public override void ToTreeAttributes(ITreeAttribute tree)
        {
            base.ToTreeAttributes(tree);
            tree.SetInt("gears", gears);
        }

        public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor worldAccessForResolve)
        {
            base.FromTreeAttributes(tree, worldAccessForResolve);
            gears = tree.GetInt("gears");
        }

        public override void GetBlockInfo(IPlayer forPlayer, StringBuilder dsc)
        {
            base.GetBlockInfo(forPlayer, dsc);
            // Runs on the client, which has no config file: read the numbers the server shared.
            var s = TemporalFieldModSystem.SharedSettings(Api.World);
            int stage = Math.Min(gears / s.GearsPerStage, MaxStages);
            dsc.AppendLine(Lang.Get("temporalfield:info-gears", gears, s.GearsPerStage * MaxStages));
            if (stage < 1)
            {
                dsc.AppendLine(Lang.Get("temporalfield:info-dormant", s.GearsPerStage - gears));
                return;
            }
            int side = (s.BaseChunkRadius + stage - 1) * 2 + 1;
            dsc.AppendLine(Lang.Get("temporalfield:info-active", s.BarrierRadius, side, side));
            if (stage < MaxStages)
                dsc.AppendLine(Lang.Get("temporalfield:info-next", s.GearsPerStage * (stage + 1) - gears));
        }

        /// <summary>Gears carried on the dropped block item are restored when it is placed again.</summary>
        public override void OnBlockPlaced(ItemStack byItemStack = null)
        {
            base.OnBlockPlaced(byItemStack);
            int stored = byItemStack?.Attributes?.GetInt("gears", 0) ?? 0;
            if (stored > 0)
            {
                gears = Math.Min(stored, MaxGears);
                MarkDirty(true);
            }
        }

        public override void OnBlockRemoved() { base.OnBlockRemoved(); Cleanup(); }
        public override void OnBlockUnloaded() { base.OnBlockUnloaded(); Cleanup(); }

        private void Cleanup()
        {
            if (Api?.Side != EnumAppSide.Server) return;
            if (tickListenerId != 0) { UnregisterGameTickListener(tickListenerId); tickListenerId = 0; }
            TemporalFieldModSystem.Unregister(Pos);
            lastOutside.Clear();
        }
    }
}
