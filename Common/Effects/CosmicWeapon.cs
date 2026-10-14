using AstralFx.Graphics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ExtendedMovset.Common.Effects
{
	// Draws a weapon's sprite as a window onto the night sky, with a haze behind it and a
	// glint along its length, so a blade held in hand shows the same sky its cuts open.
	// Positions are in screen space.
	public static class CosmicWeapon
	{
		public static void Draw(Texture2D texture, Vector2 screenPosition, float rotation, Vector2 origin, float scale, SpriteEffects effects, float opacity = 1f, float haze = 1f)
		{
			if (opacity <= 0f)
			{
				return;
			}

			float reach = System.Math.Max(texture.Width, texture.Height) * scale;

			if (haze > 0f)
			{
				ProceduralTextures.Draw(ProceduralTextures.Glow, screenPosition, ProceduralTextures.Additive(AstralPalette.Aura) * (0.35f * opacity * haze), reach * 1.6f);
			}

			CosmicFill.Begin();
			CosmicFill.Draw(texture, screenPosition, null, Color.White * opacity, rotation, origin, scale, effects);
			CosmicFill.End();
		}

		// A fading copy of the sprite, for the afterimages a swing leaves behind.
		public static void DrawGhost(Texture2D texture, Vector2 screenPosition, float rotation, Vector2 origin, float scale, SpriteEffects effects, float opacity)
		{
			if (opacity <= 0f)
			{
				return;
			}

			Terraria.Main.EntitySpriteDraw(texture, screenPosition, null, ProceduralTextures.Additive(AstralPalette.Edge) * opacity, rotation, origin, scale, effects, 0);
		}
	}
}
