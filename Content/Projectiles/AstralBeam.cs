using System;
using AstralFx.Graphics;
using AstralFx.Systems;
using ExtendedMovset.Common.Effects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ExtendedMovset.Content.Projectiles
{
	// The Astral Soul's beam: the gathered sky let out as one straight column with a head
	// riding its tip. Held longer it comes out heavier and a little wider; let straight off
	// it is a thread. Nothing bends it - no warp is laid over it, so it stays a line.
	public class AstralBeam : AstralCast
	{
		private const int Fire = 46;
		private const int Open = 5;
		private const int Close = 10;

		// Ticks the head takes to run out to where the beam ends.
		private const int Extend = 5;

		private const float MaxLength = 1700f;
		private const float TraceStep = 10f;

		private const float ThinWidth = 14f;
		private const float FullWidth = 40f;

		private const float ChargedDamage = 2.6f;

		private float length = MaxLength;

		protected override int MaxCharge => 110;

		protected override int AfterTicks => Fire;

		private float Width => MathHelper.Lerp(ThinWidth, FullWidth, Charge) * Opacity;

		// How far out the beam has actually run, which is what it hits along.
		private float Live => length * MathHelper.Clamp(AfterAge / (float)Extend, 0f, 1f);

		// The beam springs open, holds, and thins away at the end.
		private float Opacity
		{
			get
			{
				float opening = MathHelper.Clamp(AfterAge / (float)Open, 0f, 1f);
				float closing = MathHelper.Clamp((Fire - AfterAge) / (float)Close, 0f, 1f);
				return opening * closing;
			}
		}

		protected override void Release(Player player, Vector2 aim, float charge)
		{
			SoundEngine.PlaySound(SoundID.Zombie104 with { Pitch = 0.4f }, player.Center);
		}

		protected override void AfterStep(Player player)
		{
			Projectile.friendly = true;
			length = Trace(Muzzle, Aim);

			Vector2 head = Muzzle + Aim * Live;

			Lighting.AddLight(Muzzle, AstralPalette.Edge.ToVector3() * 1.2f);
			Lighting.AddLight(head, AstralPalette.Hot.ToVector3() * 0.9f);

			BeamDust(head);
		}

		private void BeamDust(Vector2 head)
		{
			float live = Live;

			for (int i = 0; i < 2; i++)
			{
				Vector2 along = Muzzle + Aim * Main.rand.NextFloat(live);
				Vector2 across = Aim.RotatedBy(MathHelper.PiOver2) * Main.rand.NextFloat(-Width, Width) * 0.4f;
				Dust dust = Dust.NewDustPerfect(along + across, AstralPalette.Dust(i), Aim * Main.rand.NextFloat(2f, 8f), 0, Color.White, Main.rand.NextFloat(0.9f, 1.5f));
				dust.noGravity = true;
			}

			// The head throws sky back off whatever it is boring into.
			Dust splash = Dust.NewDustPerfect(head, AstralPalette.Dust(Main.rand.Next(3)), (-Aim).RotatedByRandom(0.9f) * Main.rand.NextFloat(3f, 9f), 0, Color.White, Main.rand.NextFloat(1.2f, 2f));
			splash.noGravity = true;
		}

		// How far the beam runs before solid ground takes it.
		private static float Trace(Vector2 start, Vector2 direction)
		{
			for (float distance = TraceStep; distance < MaxLength; distance += TraceStep)
			{
				Vector2 at = start + direction * distance;

				if (Collision.SolidCollision(at - new Vector2(4f), 8, 8))
				{
					return distance;
				}
			}

			return MaxLength;
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			if (Charging || Opacity <= 0f)
			{
				return false;
			}

			float point = 0f;
			return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Muzzle, Muzzle + Aim * Live, Width * 0.7f, ref point);
		}

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			modifiers.SourceDamage *= MathHelper.Lerp(1f, ChargedDamage, Charge);
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			DistortionSystem.AddPulse(target.Center, 110f, 10f, 16, AstralPalette.Hot, 0.2f);
		}

		protected override void AfterDraw(Player player)
		{
			float opacity = Opacity;

			if (opacity <= 0f)
			{
				return;
			}

			Vector2 start = Muzzle - Main.screenPosition;
			float rotation = Aim.ToRotation();
			float width = Width;
			float live = Live;

			// Three straight bands and nothing travelling down them: a haze, the body, and a
			// white thread through the middle.
			Band(start, rotation, live, width * 2.2f, ProceduralTextures.Additive(AstralPalette.Aura) * (0.3f * opacity));
			Band(start, rotation, live, width, ProceduralTextures.Additive(AstralPalette.Edge) * (0.55f * opacity));

			CosmicFill.Begin();
			CosmicFill.Beam(start, rotation, live, width * 0.72f, Color.White * opacity);
			CosmicFill.End();

			Band(start, rotation, live, width * 0.22f, ProceduralTextures.Additive(AstralPalette.Core) * opacity);

			// The muzzle flare, and the head running along at the beam's tip.
			ProceduralTextures.Draw(ProceduralTextures.Glow, start, ProceduralTextures.Additive(AstralPalette.Core) * (0.9f * opacity), width * 2.4f);
			ProceduralTextures.Draw(ProceduralTextures.PhotonRing, start, ProceduralTextures.Additive(AstralPalette.Edge) * (0.7f * opacity), width * 3f);

			DrawHead(start + rotation.ToRotationVector2() * live, width, opacity);
		}

		// The projectile riding the end of the beam: a bright core in a shell of sky, with
		// a ring that throbs as it bores in.
		private void DrawHead(Vector2 head, float width, float opacity)
		{
			float radius = width * (1.1f + 0.08f * (float)Math.Sin(Age * 0.4f));

			ProceduralFx.DrawOrb(head, radius, AstralPalette.Hot, AstralPalette.Aura, AstralPalette.Core, Age, flares: true, opacity);

			CosmicFill.Begin();
			CosmicFill.Shape(ProceduralTextures.Glow, head, Color.White * opacity, radius * 1.7f);
			CosmicFill.End();
		}

		private static void Band(Vector2 start, float rotation, float length, float width, Color color)
		{
			if (length <= 1f || width < 0.5f)
			{
				return;
			}

			Vector2 origin = new Vector2(0f, ProceduralTextures.BandWidth / 2f);
			Vector2 scale = new Vector2(length / ProceduralTextures.BandLength, width / ProceduralTextures.BandWidth);

			Main.EntitySpriteDraw(ProceduralTextures.Band, start, null, color, rotation, origin, scale, SpriteEffects.None, 0);
		}
	}
}
