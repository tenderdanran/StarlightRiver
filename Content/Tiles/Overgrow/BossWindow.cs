using StarLightRiverZhSand.Core.Systems.DummyTileSystem;
using static Terraria.ModLoader.ModContent;

namespace StarLightRiverZhSand.Content.Tiles.Overgrow
{
	internal class BossWindow : DummyTile
	{
		public override int DummyType => DummySystem.DummyType<BossWindowDummy>();

		public override string Texture => AssetDirectory.Invisible;
	}
}