using AstralFx.Graphics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ExtendedMovset.Common.Effects
{
	// A hole punched through to the night sky, seen at an angle: a squashed pool of sky
	// with a lit rim and a ring of light turning around it. Positions are in screen space.
	public static class PortalArt
	{
		// How much the pool is squashed, so it reads as lying flat rather than facing us.
		public const float Flatten = 0.42f;

		private const float SkyPixel = 2f;

		public static void Draw(Vector2 center, float radius, float spin, float opacity, float flatten = Flatten)
		{
			if (opacity <= 0f || radius <= 1f)
			{
				return;
			}

			float diameter = radius * 2f;

			// The haze standing off the surface.
			ProceduralTextures.DrawTilted(ProceduralTextures.Glow, center, ProceduralTextures.Additive(AstralPalette.Aura) * (0.45f * opacity), diameter * 2.2f, flatten, 0f);

			Sky(center, diameter, flatten, opacity);

			// The rim, and a band of light turning inside it.
			ProceduralTextures.DrawTilted(ProceduralTextures.PhotonRing, center, ProceduralTextures.Additive(AstralPalette.Edge) * (0.9f * opacity), diameter * 1.06f, flatten, 0f);
			ProceduralTextures.DrawTilted(ProceduralTextures.DiskRing, center, ProceduralTextures.Additive(AstralPalette.Hot) * (0.4f * opacity), diameter * 0.9f, flatten, spin);
			ProceduralTextures.DrawTilted(ProceduralTextures.Glow, center, ProceduralTextures.Additive(AstralPalette.Core) * (0.35f * opacity), diameter * 0.5f, flatten, 0f);
		}

		// The pool itself: the sky shader through a squashed disc, so the stars inside it
		// keep their size however wide the portal is opened.
		private static void Sky(Vector2 center, float diameter, float flatten, float opacity)
		{
			float scale = ProceduralTextures.ScaleFor(diameter);
			Vector2 scales = new Vector2(scale, scale * flatten);

			CosmicFill.Begin();
			CosmicFill.Draw(ProceduralTextures.Disc, center, null, Color.White * opacity, 0f, ProceduralTextures.Origin, scales, SpriteEffects.None, SkyPixel / scales.X, true, SkyPixel / scales.Y);
			CosmicFill.End();
		}
	}
}
