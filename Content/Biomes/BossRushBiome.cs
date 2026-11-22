using StarLightRiverZhSand.Content.Tiles.Underground;
using StarLightRiverZhSand.Core.Systems.BossRushSystem;
using StarLightRiverZhSand.Core.Systems.DummyTileSystem;
using System.Linq;

namespace StarLightRiverZhSand.Content.Biomes
{
	public class BossRushBiome : ModBiome
	{
		public override int Music => MusicLoader.GetMusicSlot("StarLightRiverZhSand/Sounds/Music/StarBird");

		public override SceneEffectPriority Priority => SceneEffectPriority.BiomeHigh;

		public override void SetStaticDefaults()
		{
			DisplayName.SetDefault("Boss rush");
		}

		public override bool IsBiomeActive(Player player)
		{
			return BossRushSystem.isBossRush;
		}
	}
}