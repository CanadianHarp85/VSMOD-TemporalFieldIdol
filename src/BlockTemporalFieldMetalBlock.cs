using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace TemporalField
{
    /// <summary>
    /// Right-click with an iron+ hammer in one hand and temporal gears in the other to feed it one gear.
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
