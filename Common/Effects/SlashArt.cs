using System;
using AstralFx.Graphics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ExtendedMovset.Common.Effects
{
	// The cuts this mod draws: a swing's crescent and the straight tear a spatial cut
	// leaves behind. Both are ribbons - a path with a width that swells in the middle and
	// tapers to nothing at the ends - drawn three times over: a wide haze, the ribbon
	// itself filled with the night sky, and a thin white edge on top.
	//
	// Every position is in screen space, like the rest of the drawing in this mod.
	public static class SlashArt
	{
		private const int Segments = 20;

		// How many screen pixels one pixel of sky covers, matching CosmicFill's own shapes.
		private const float SkyPixel = 2f;

		// A swing's crescent, centred on the swinging shoulder: an arc of the given radius
		// covering span radians, pointing along facing.
		public static void DrawCrescent(Vector2 center, float radius, float facing, float span, float thickness, float opacity = 1f, bool cosmic = true)
		{
			if (opacity <= 0f || radius <= 0f || thickness <= 0f)
			{
				return;
			}

			Vector2 Path(float t)
			{
				float angle = facing + (t - 0.5f) * span;
				return center + angle.ToRotationVector2() * radius;
			}

			Ribbon(Path, thickness, opacity, cosmic);
		}

		// The straight tear of a spatial cut: a line through center along rotation, sharp at
		// both ends.
		public static void DrawCut(Vector2 center, float rotation, float length, float thickness, float opacity = 1f, bool cosmic = true)
		{
			if (opacity <= 0f || length <= 0f || thickness <= 0f)
			{
				return;
			}

			Vector2 along = rotation.ToRotationVector2();
			Vector2 start = center - along * (length / 2f);

			Vector2 Path(float t) => start + along * (length * t);

			Ribbon(Path, thickness, opacity, cosmic);
		}

		// A tapered ribbon along a path, in three passes. The haze and the edge are added
		// onto the scene; the body is a window onto the sky, so a cut reads as space itself
		// opening up.
		private static void Ribbon(Func<float, Vector2> path, float thickness, float opacity, bool cosmic)
		{
			Color haze = ProceduralTextures.Additive(AstralPalette.Aura) * (0.38f * opacity);
			Color edge = ProceduralTextures.Additive(AstralPalette.Core) * (0.95f * opacity);

			// The haze is kept close to the cut so a thin blade does not read as a fat one.
			Pass(path, thickness * 1.9f, haze, false);

			if (cosmic)
			{
				CosmicFill.Begin();
				Pass(path, thickness, Color.White * opacity, true);
				CosmicFill.End();
			}
			else
			{
				Pass(path, thickness, ProceduralTextures.Additive(AstralPalette.Edge) * opacity, false);
			}

			Pass(path, thickness * 0.3f, edge, false);
		}

		private static void Pass(Func<float, Vector2> path, float thickness, Color color, bool cosmic)
		{
			Vector2 previous = path(0f);

			for (int i = 1; i <= Segments; i++)
			{
				float t = i / (float)Segments;
				Vector2 point = path(t);

				// Widest halfway along, nothing at either tip.
				float taper = (float)Math.Sin(MathHelper.Pi * (t - 0.5f / Segments));
				Segment(previous, point, thickness * taper * taper, color, cosmic);
				previous = point;
			}
		}

		private static void Segment(Vector2 from, Vector2 to, float thickness, Color color, bool cosmic)
		{
			Vector2 span = to - from;
			float length = span.Length();

			if (length < 0.5f || thickness < 0.5f)
			{
				return;
			}

			// The segments are stretched a little long so no seam shows between them.
			Vector2 origin = new Vector2(0f, ProceduralTextures.BandWidth / 2f);
			Vector2 scale = new Vector2(length * 1.15f / ProceduralTextures.BandLength, thickness / ProceduralTextures.BandWidth);
			float rotation = span.ToRotation();

			if (cosmic)
			{
				CosmicFill.Draw(ProceduralTextures.Band, from, null, color, rotation, origin, scale, SpriteEffects.None, SkyPixel / scale.X, true, SkyPixel / scale.Y);
				return;
			}

			Main.EntitySpriteDraw(ProceduralTextures.Band, from, null, color, rotation, origin, scale, SpriteEffects.None, 0);
		}
	}
}
