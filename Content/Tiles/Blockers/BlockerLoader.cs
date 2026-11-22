using StarLightRiverZhSand.Content.Bosses.GlassMiniboss;
using StarLightRiverZhSand.Content.Bosses.VitricBoss;
using StarLightRiverZhSand.Core.Systems.BlockerTileSystem;

namespace StarLightRiverZhSand.Content.Tiles.Blockers
{
	internal class BlockerLoader : IOrderedLoadable
	{
		public static bool ceirosBlockers;
		public static bool glassweaverBlockers;

		public float Priority => 1f;

		public void Load()
		{
			BlockerTileSystem.LoadBarrier("VitricBossBarrier", () => NPC.AnyNPCs(ModContent.NPCType<VitricBoss>()));
			BlockerTileSystem.LoadBarrier("GlassweaverBossBarrier", () => NPC.AnyNPCs(ModContent.NPCType<Glassweaver>()));
		}

		public void Unload() { }
	}
}