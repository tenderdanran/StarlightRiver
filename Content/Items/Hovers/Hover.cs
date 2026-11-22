using System.Collections.Generic;
using Terraria.ID;

namespace StarLightRiverZhSand.Content.Items.Hovers
{
	internal abstract class Hover : ModItem
	{
		readonly string texture;

		public override string Texture => texture;

		public Hover(string texture) : base()
		{
			this.texture = texture;
		}

		public override void SetStaticDefaults()
		{
			//ItemID.Sets.Deprecated[Type] = true;
		}

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			tooltips.Clear();
			tooltips.Add(new(Mod, "SLRHoverInfo", "This should not apper! report to https://github.com/ProjectStarlight/StarlightRiver/issues"));
		}
	}

	internal class StarlightHover : Hover
	{
		public StarlightHover() : base("StarLightRiverZhSand/Assets/GUI/Starlight") { }
	}

	internal class GenericHover : Hover
	{
		public GenericHover() : base("StarLightRiverZhSand/Assets/Misc/Exclaim") { }
	}

	internal class WindsHover : Hover
	{
		public WindsHover() : base("StarLightRiverZhSand/Assets/Abilities/ForbiddenWinds") { }
	}

	internal class FaeHover : Hover
	{
		public FaeHover() : base("StarLightRiverZhSand/Assets/Abilities/Faeflame") { }
	}
}