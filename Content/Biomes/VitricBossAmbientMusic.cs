using StarLightRiverZhSand.Content.Waters;
using StarLightRiverZhSand.Core.Systems.LightingSystem;
using System.Linq;
using Terraria.Graphics.Effects;

namespace StarLightRiverZhSand.Content.Biomes
{
	public class VitricBossAmbientMusic : ModSceneEffect
	{
		public override int Music => MusicLoader.GetMusicSlot("StarLightRiverZhSand/Sounds/Music/VitricBossAmbient");

		public override SceneEffectPriority Priority => SceneEffectPriority.Environment;

		public override bool IsSceneEffectActive(Player player)
		{
			return StarlightWorld.HasFlag(WorldFlags.VitricBossOpen) && StarlightWorld.VitricBossArena.Contains((player.Center / 16).ToPoint());
		}
	}
}