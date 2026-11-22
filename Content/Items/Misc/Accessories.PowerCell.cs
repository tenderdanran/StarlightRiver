using StarLightRiverZhSand.Content.Items.BaseTypes;

namespace StarLightRiverZhSand.Content.Items.Misc
{
	public class PowerCell : SmartAccessory
	{
		public override string Texture => AssetDirectory.MiscItem + Name;
		public PowerCell() : base("Power Cell", "NaN") { }
	}
}