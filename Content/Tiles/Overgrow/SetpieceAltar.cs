using Terraria.ID;

namespace StarLightRiverZhSand.Content.Tiles.Overgrow
{
	internal class SetpieceAltar : ModTile
	{
		public override string Texture => AssetDirectory.OvergrowTile + "SetpieceAltar";

		public override void SetStaticDefaults()
		{
			QuickBlock.QuickSetFurniture(this, 10, 7, DustID.Stone, SoundID.Tink, true, new Color(100, 100, 80));
		}
	}
}