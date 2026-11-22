using StarLightRiverZhSand.Content.Items.BaseTypes;
using StarLightRiverZhSand.Core.Loaders.TileLoading;
using StarLightRiverZhSand.Core.Systems;

namespace StarLightRiverZhSand.Content.Tiles.Vitric
{
	internal class VitricFountain : QuickFountain
	{
		public VitricFountain() : base("VitricFountainItem", AssetDirectory.VitricTile) { }
	}

	[SLRDebug]
	internal class VitricFountainItem : BaseTileItem
	{
		public VitricFountainItem() : base("VitricFountainItem", "Vitric Fountain", "{{Debug}} Item", "VitricFountain", texturePath: AssetDirectory.VitricTile) { }
	}
}