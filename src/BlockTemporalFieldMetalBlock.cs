using System.Text;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;

namespace TemporalField
{
    /// <summary>
    /// Right-click with an iron+ hammer in one hand and temporal gears in the other to feed it one gear.
    /// When broken it drops itself with its stored gears; placing it again resumes where it left off.
    /// </summary>
    public class BlockTemporalFieldMetalBlock : Block
    {
        public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel)
        {
            var be = world.BlockAccessor.GetBlockEntity(blockSel.Position) as BlockEntityTemporalMetalBlock;
            if (be == null || !BlockEntityTemporalMetalBlock.HasHammerAndGear(byPlayer, out _))
                return base.OnBlockInteractStart(world, byPlayer, blockSel);

            if (world.Side == EnumAppSide.Server) be.TryAddGear(byPlayer);
            return true;
        }

        public override ItemStack[] GetDrops(IWorldAccessor world, BlockPos pos, IPlayer byPlayer, float dropQuantityMultiplier = 1)
        {
            var stack = new ItemStack(this, 1);
            if (world.BlockAccessor.GetBlockEntity(pos) is BlockEntityTemporalMetalBlock be && be.Gears > 0)
            {
                stack.Attributes.SetInt("gears", be.Gears);
            }
            return new[] { stack };
        }

        public override ItemStack OnPickBlock(IWorldAccessor world, BlockPos pos)
        {
            return GetDrops(world, pos, null)[0];
        }

        public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo)
        {
            base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);
            int gears = inSlot?.Itemstack?.Attributes?.GetInt("gears", 0) ?? 0;
            dsc.AppendLine(Lang.Get("temporalfield:info-gears", gears, TemporalFieldModSystem.SharedSettings(world).GearsPerStage * BlockEntityTemporalMetalBlock.MaxStages));
        }

        public override WorldInteraction[] GetPlacedBlockInteractionHelp(IWorldAccessor world, BlockSelection selection, IPlayer forPlayer)
        {
            return new[]
            {
                new WorldInteraction
                {
                    ActionLangCode = "temporalfield:blockhelp-addgear",
                    MouseButton = EnumMouseButton.Right
                }
            };
        }
    }
}
