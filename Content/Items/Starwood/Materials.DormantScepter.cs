using StarLightRiverZhSand.Content.Items.BaseTypes;
using StarLightRiverZhSand.Core.Systems.ChestLootSystem;
using Terraria.ID;

namespace StarLightRiverZhSand.Content.Items.Starwood
{
	public class DormantScepter : BaseMaterial
	{
		public DormantScepter() : base("Dormant Scepter", "The scepter lies dormant, waning for mystical energy", Item.sellPrice(silver: 2), ItemRarityID.Gray, AssetDirectory.StarwoodItem + "StarwoodScepterDormant", true) { }

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.maxStack = 1;
		}
	}

	public class DormantScepterPool : LootPool
	{
		public override void AddLoot()
		{
			AddItem(ModContent.ItemType<DormantScepter>(), ChestRegionFlags.Surface, 0.5f, 1, true, 2);
		}
	}
}