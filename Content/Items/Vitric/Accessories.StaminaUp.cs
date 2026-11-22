using StarLightRiverZhSand.Content.Abilities;
using StarLightRiverZhSand.Content.Items.BaseTypes;
using Terraria.ID;

namespace StarLightRiverZhSand.Content.Items.Vitric
{
	public class StaminaUp : SmartAccessory
	{
		public override string Texture => AssetDirectory.VitricItem + Name;

		public StaminaUp() : base("Glass Starlight Vessel", "Increased maximum {{Starlight}} by 1") { }

		public override void SafeSetDefaults()
		{
			Item.rare = ItemRarityID.Orange;

			Item.value = Item.sellPrice(gold: 1);
		}

		public override void SafeUpdateEquip(Player Player)
		{
			AbilityHandler mp = Player.GetHandler();
			mp.StaminaMaxBonus += 1;
		}

		public override void UpdateAccessory(Player Player, bool hideVisual)
		{
			if (!GUI.StarlightBar.specialVesselTextures.Contains(Texture) && Main.myPlayer == Player.whoAmI)
				GUI.StarlightBar.specialVesselTextures.Add(Texture);
		}
	}
}