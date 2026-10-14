using System;
using AstralFx.Graphics;
using AstralFx.Systems;
using ExtendedMovset.Common.Effects;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ExtendedMovset.Content.Projectiles
{
	// Judgment Cut: a pocket of folded space opened where the cursor points. It draws what
	// is caught in it toward its centre, cuts through everything inside over and over, and
	// snaps shut in a burst. ai[0] scales how wide it opens.
	public class JudgmentCut : ModProjectile
	{
		private const int Forming = 14;
		private const int Closing = 40;
		private const int Total = 56;

		private const float BaseRadius = 116f;
		private const int Cuts = 10;
		private const int CutLife = 13;

		private const float PullStrength = 0.7f;
		private const float ImplosionDamage = 2.2f;

		public override string Texture => "Terraria/Images/Item_0";

		private int Age => Total - Projectile.timeLeft;

		private float Size => Projectile.ai[0] <= 0f ? 1f : Projectile.ai[0];

		private float Radius => BaseRadius * Size * MathHelper.Clamp(Age / (float)Forming, 0.25f, 1f);

		private bool Cutting => Age >= Forming && Age < Closing;

		private bool Imploding => Age >= Closing;

		private float ImplosionProgress => MathHelper.Clamp((Age - Closing) / (float)(Total - Closing), 0f, 1f);

		public override void SetDefaults()
		{
			Projectile.width = 8;
			Projectile.height = 8;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Melee;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Total;
			Projectile.tileCollide = false;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 10;
			Projectile.netImportant = true;
		}

		public override void AI()
		{
			if (Age == 0)
			{
				SoundEngine.PlaySound(SoundID.Item122, Projectile.Center);
			}

			if (Age == Closing)
			{
				// The grinding cuts leave everything on cooldown, so the burst that ends the
				// rift would be shrugged off; clearing the timers lets it land once, hard.
				Array.Clear(Projectile.localNPCImmunity);
				Projectile.localNPCHitCooldown = Total - Closing;
				SoundEngine.PlaySound(SoundID.Item62, Projectile.Center);
				DistortionSystem.AddPulse(Projectile.Center, Radius * 3.4f, 22f, 22, AstralPalette.Hot, 0.25f);
			}

			Pull();
			Warp();
			Sparks();

			Lighting.AddLight(Projectile.Center, AstralPalette.Aura.ToVector3() * 0.8f);
		}

		// Everything inside is drawn toward the middle, so the cuts land on a tight knot
		// rather than on whatever wandered through.
		private void Pull()
		{
			if (Imploding)
			{
				return;
			}

			float reach = Radius * 2.2f;

			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC npc = Main.npc[i];

				if (!npc.active || npc.friendly || npc.dontTakeDamage || npc.boss)
				{
					continue;
				}

				Vector2 toCenter = Projectile.Center - npc.Center;
				float distance = toCenter.Length();

				if (distance > reach || distance < 4f)
				{
					continue;
				}

				npc.velocity += toCenter / distance * PullStrength * (1f - distance / reach);
			}
		}

		// The warp sits on the rift that is drawn, not around it: the same centre and a
		// radius just past the ring, so space turns exactly where the hole is. Swirl takes
		// its strength in radians, so it is a fraction of a turn, not a count of pixels.
		private void Warp()
		{
			DistortionSystem.Add(Projectile.Center, Radius * 1.15f, Imploding ? -1.8f : 1.3f, DistortionKind.Swirl, 0f, AstralPalette.Aura, 0.2f);
			DistortionSystem.KeepWarm();
		}

		private void Sparks()
		{
			if (Main.rand.NextBool(2))
			{
				return;
			}

			float angle = Main.rand.NextFloat(MathHelper.TwoPi);
			Vector2 at = Projectile.Center + angle.ToRotationVector2() * Radius * Main.rand.NextFloat(0.4f, 1.1f);
			Vector2 inward = (Projectile.Center - at).SafeNormalize(Vector2.Zero) * Main.rand.NextFloat(2f, 6f);

			Dust dust = Dust.NewDustPerfect(at, AstralPalette.Dust(Main.rand.Next(3)), inward, 0, Color.White, Main.rand.NextFloat(1.2f, 2f));
			dust.noGravity = true;
		}

		// Only what is inside the rift is cut; the projectile itself is a point.
		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			if (!Cutting && !Imploding)
			{
				return false;
			}

			float radius = Imploding ? Radius * (1f + ImplosionProgress * 1.6f) : Radius;
			Vector2 closest = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());

			return Vector2.DistanceSquared(closest, Projectile.Center) <= radius * radius;
		}

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			if (Imploding)
			{
				modifiers.SourceDamage *= ImplosionDamage;
				return;
			}

			// Knocking them out of the rift would undo the pull holding them in it.
			modifiers.Knockback *= 0f;
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Vector2 center = Projectile.Center - Main.screenPosition;
			float radius = Radius;
			float opening = MathHelper.Clamp(Age / (float)Forming, 0f, 1f);
			float fade = Imploding ? 1f - ImplosionProgress : opening;

			// The sky seen through the hole the rift makes, ringed by its own boundary.
			CosmicFill.Begin();
			CosmicFill.Shape(ProceduralTextures.Glow, center, Color.White * (0.85f * fade), radius * 2f);
			CosmicFill.End();

			ProceduralTextures.Draw(ProceduralTextures.PhotonRing, center, ProceduralTextures.Additive(AstralPalette.Edge) * (0.8f * fade), radius * 2.1f);
			MagicCircle.Draw(center, radius * 0.95f, AstralPalette.Edge, AstralPalette.Aura, AstralPalette.Trim, Age * 0.05f, fade * 0.9f, 6);

			DrawCuts(center, radius);

			if (Imploding)
			{
				ProceduralFx.DrawBlast(center, radius * 2.6f, ImplosionProgress, AstralPalette.Hot, AstralPalette.Aura, AstralPalette.Core, 6);
			}

			return false;
		}

		// The cuts themselves: each one appears at its own moment, at an angle and an offset
		// fixed by the rift's identity, so every machine draws the same storm of them.
		private void DrawCuts(Vector2 center, float radius)
		{
			for (int i = 0; i < Cuts; i++)
			{
				int born = Forming + i * 2;
				int age = Age - born;

				if (age < 0 || age >= CutLife)
				{
					continue;
				}

				float angle = Noise(i, 0) * MathHelper.TwoPi;
				float across = (Noise(i, 1) - 0.5f) * radius * 1.4f;
				float length = radius * (1.7f + Noise(i, 2) * 1.2f);
				Vector2 at = center + angle.ToRotationVector2().RotatedBy(MathHelper.PiOver2) * across;

				SlashArt.DrawCut(at, angle, length, 8f + Noise(i, 3) * 6f, 1f - age / (float)CutLife);
			}
		}

		// A fixed number between 0 and 1 for this rift and this cut, in place of a random
		// one, which every machine would roll differently.
		private float Noise(int index, int channel)
		{
			unchecked
			{
				int hash = Projectile.identity * 73856093 ^ index * 19349663 ^ channel * 83492791;
				return ((hash & 0x7fffffff) % 1000) / 999f;
			}
		}
	}
}
