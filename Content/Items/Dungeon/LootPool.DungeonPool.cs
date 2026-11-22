using StarLightRiverZhSand.Content.Items.Utility;
using StarLightRiverZhSand.Core.Systems.ChestLootSystem;

namespace StarLightRiverZhSand.Content.Items.Dungeon
{
	public class DungeonPool : LootPool
	{
		public override void AddLoot()
		{
			AddItem(ModContent.ItemType<AquaSapphire>(), ChestRegionFlags.Dungeon, 0.2f, 1, true, 1);
			AddItem(ModContent.ItemType<CurseRemover>(), ChestRegionFlags.Dungeon, 1f, 1, false, -1);
		}
	}
}