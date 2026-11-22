using StarLightRiverZhSand.Content.Items.BaseTypes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StarLightRiverZhSand.Content.Items.Underground
{
	public class GloomGel : BaseMaterial
	{
		public override string Texture => "StarLightRiverZhSand/Assets/Items/Underground/GloomGel";

		public GloomGel() : base("Gloom Gel", "", 20, 1) { }
	}
}