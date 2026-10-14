using AstralFx.Graphics;
using Microsoft.Xna.Framework;

namespace ExtendedMovset.Common.Effects
{
	// The weapons' own reading of the cosmic palette, so every blade, cut and beam in the
	// mod agrees on which colour means what.
	public static class AstralPalette
	{
		// The leading edge of a cut and the hottest part of a beam.
		public static Color Edge => CosmicPalette.Teal;

		// The white heart inside both.
		public static Color Core => CosmicPalette.Star;

		// The wide haze around an attack.
		public static Color Aura => CosmicPalette.Violet;

		// Impacts, sparks and the moment a hit lands.
		public static Color Hot => CosmicPalette.Magenta;

		// Runes, circles and the trim on the weapons.
		public static Color Trim => CosmicPalette.Gold;

		public static Color Void => CosmicPalette.Void;

		// A colour drifting through the nebula, for anything that should shimmer.
		public static Color Drift(float offset = 0f) => CosmicPalette.Nebula(offset);

		public static int Dust(int i) => CosmicPalette.Dust(i);
	}
}
