using StarLightRiverZhSand.Content.Tiles.Underground;
using StarLightRiverZhSand.Core.Systems.DummyTileSystem;
using System.Linq;

namespace StarLightRiverZhSand.Content.Biomes
{
	public class HotspringBiome : ModBiome
	{
		public override int Music => MusicLoader.GetMusicSlot("StarLightRiverZhSand/Sounds/Music/HotspringAmbient");

		public override SceneEffectPriority Priority => SceneEffectPriority.BiomeMedium;

		public override void SetStaticDefaults()
		{
			DisplayName.SetDefault("Hotsprings");
		}

		public override bool IsBiomeActive(Player player)
		{
			return DummySystem.dummies.Any(n => n.active && n is HotspringFountainDummy && Vector2.Distance(player.Center, n.Center) < 30 * 16);
		}
	}
}