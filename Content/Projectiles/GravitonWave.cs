using System;
using AstralFx.Graphics;
using AstralFx.Systems;
using ExtendedMovset.Common.Effects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ExtendedMovset.Content.Projectiles
{
	// Graviton Pull and Push: the blade is driven down to haul everything in, or thrown up
	// to hurl it away, and the weight of it goes out as a ring. ai[0] is the direction,
	// below zero pulling and above zero pushing.
	public class GravitonWave : HeldMove
	{
		public const float Pull = -1f;
		public const float Push = 1f;

		private const int WindUp = 14;
		private const int Total = 48;

		private const float StartRadius = 40f;
		private const float MaxRadius = 440f;

		private const float PullPerTick = 0.95f;
		private const float PushImpulse = 26f;
		private const float BossShare = 0.3f;

		public override string Texture => "ExtendedMovset/Content/Items/AstralBlade";

		protected override int Duration => Total;

		private bool Pulling => Projectile.ai[0] < 0f;

		private bool Waving => Age >= WindUp;

		private float Spread => MathHelper.Clamp((Age - WindUp) / (float)(Total - WindUp), 0f, 1f);

		private float Radius => MathHelper.Lerp(StartRadius, MaxRadius, Spread);

		// Down to drag everything in, up to throw it off.
		private float BladeRest => Pulling ? MathHelper.PiOver2 : -MathHelper.PiOver2;

		public override void SetDefaults()
		{
			base.SetDefaults();
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.DamageType = DamageClass.Melee;
			Projectile.localNPCHitCooldown = -1;
			Projectile.friendly = false;
		}

		protected override void Step(Player player)
		{
			Projectile.Center = player.MountedCenter;
			player.direction = Main.MouseWorld.X >= player.MountedCenter.X ? 1 : -1;

			if (Projectile.owner == Main.myPlayer)
			{
				Moves.Levitate();
			}

			Projectile.rotation = BladeAngle(player);
			PoseArm(player, Projectile.rotation);

			if (Age == 0)
			{
				SoundEngine.PlaySound(SoundID.Item71 with { Pitch = Pulling ? -0.4f : 0.3f }, player.Center);
			}

			if (Age == WindUp)
			{
				Open(player);
			}

			if (!Waving)
			{
				return;
			}

			Projectile.friendly = true;
			Haul();
			Warp();
			RingDust(player);
		}

		// The blade swings from where it rests into the drive, and holds there.
		private float BladeAngle(Player player)
		{
			float raised = -MathHelper.PiOver2 * 0.4f * player.direction;

			if (Waving)
			{
				return BladeRest;
			}

			float t = Age / (float)WindUp;
			return MathHelper.Lerp(raised, BladeRest, t * t);
		}

		private void Open(Player player)
		{
			SoundEngine.PlaySound(SoundID.Item62 with { Pitch = Pulling ? -0.3f : 0.2f }, player.Center);
			DistortionSystem.AddPulse(player.Center, MaxRadius, Pulling ? -20f : 26f, 26, Pulling ? AstralPalette.Aura : AstralPalette.Hot, 0.25f);
		}

		// The pull is a steady drag on everything inside the ring; the push lands as one
		// shove per enemy, thrown when the ring reaches them (see OnHitNPC).
		private void Haul()
		{
			if (!Pulling)
			{
				return;
			}

			float radius = Radius;

			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC npc = Main.npc[i];

				if (!npc.active || npc.friendly || npc.dontTakeDamage || npc.immortal)
				{
					continue;
				}

				Vector2 toward = Projectile.Center - npc.Center;
				float distance = toward.Length();

				if (distance > radius || distance < 8f)
				{
					continue;
				}

				npc.velocity += toward / distance * PullPerTick * (npc.boss ? BossShare : 1f);
			}
		}

		private void Warp()
		{
			// Swirl is in radians, so it turns space by a fraction of a turn, not by pixels.
			DistortionSystem.Add(Projectile.Center, Radius, (Pulling ? 1.2f : -1.2f) * (1f - Spread), DistortionKind.Swirl, 0f, Pulling ? AstralPalette.Aura : AstralPalette.Hot, 0.15f);
			DistortionSystem.KeepWarm();
		}

		private void RingDust(Player player)
		{
			float radius = Radius;

			for (int i = 0; i < 4; i++)
			{
				float angle = Main.rand.NextFloat(MathHelper.TwoPi);
				Vector2 at = player.MountedCenter + angle.ToRotationVector2() * radius;
				Vector2 along = (Projectile.Center - at).SafeNormalize(Vector2.Zero) * (Pulling ? 6f : -6f);

				Dust dust = Dust.NewDustPerfect(at, AstralPalette.Dust(i), along + at.DirectionTo(Projectile.Center).RotatedBy(MathHelper.PiOver2) * 2f, 0, Color.White, Main.rand.NextFloat(1.2f, 2f));
				dust.noGravity = true;
			}
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			if (!Waving)
			{
				return false;
			}

			float radius = Radius;
			Vector2 closest = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());

			return Vector2.DistanceSquared(closest, Projectile.Center) <= radius * radius;
		}

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			if (Pulling)
			{
				// Knocking them back would undo the haul that dragged them in.
				modifiers.Knockback *= 0f;
				return;
			}

			modifiers.Knockback *= 3f;
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (!Pulling)
			{
				Vector2 away = (target.Center - Projectile.Center).SafeNormalize(Vector2.UnitX);
				target.velocity += away * PushImpulse * (target.boss ? BossShare : 1f);
			}

			DistortionSystem.AddPulse(target.Center, 90f, 8f, 14, AstralPalette.Hot, 0.15f);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Player player = Owner;
			Vector2 center = player.MountedCenter - Main.screenPosition;

			if (Waving)
			{
				DrawRing(center);
			}

			Texture2D blade = TextureAssets.Projectile[Type].Value;
			int direction = player.direction;
			SpriteEffects effects = direction == 1 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
			Vector2 origin = direction == 1 ? new Vector2(0f, blade.Height) : new Vector2(blade.Width, blade.Height);
			float rotation = Projectile.rotation + (direction == 1 ? MathHelper.PiOver4 : MathHelper.PiOver4 * 3f);
			Vector2 hilt = center + Projectile.rotation.ToRotationVector2() * 14f;

			CosmicWeapon.Draw(blade, hilt, rotation, origin, 1.15f, effects);

			return false;
		}

		// The wave: a ring of sky running outward, thinning as it spreads, with a second
		// one chasing it so the front reads as moving rather than merely growing.
		private void DrawRing(Vector2 center)
		{
			float radius = Radius;
			float fade = 1f - Spread;
			Color tint = Pulling ? AstralPalette.Aura : AstralPalette.Hot;

			ProceduralTextures.Draw(ProceduralTextures.Glow, center, ProceduralTextures.Additive(tint) * (0.25f * fade), radius * 2f);

			CosmicFill.Begin();
			CosmicFill.Shape(ProceduralTextures.PhotonRing, center, Color.White * fade, radius * 2f);
			CosmicFill.End();

			ProceduralTextures.Draw(ProceduralTextures.PhotonRing, center, ProceduralTextures.Additive(AstralPalette.Core) * (0.7f * fade), radius * 2.04f);
			ProceduralTextures.Draw(ProceduralTextures.PhotonRing, center, ProceduralTextures.Additive(tint) * (0.4f * fade), radius * 1.7f);

			// Spokes running the way the wave is working, in or out.
			for (int i = 0; i < 6; i++)
			{
				float angle = MathHelper.TwoPi * i / 6f + Age * (Pulling ? -0.03f : 0.03f);
				Vector2 at = center + angle.ToRotationVector2() * radius * 0.8f;
				ProceduralTextures.DrawStretched(ProceduralTextures.Glow, at, ProceduralTextures.Additive(tint) * (0.5f * fade), radius * 0.5f, 14f, angle);
			}
		}
	}
}
