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
	// The stance the Astral Soul fires from: the caster lifts off the ground, tips forward
	// into the shot and gathers the sky at the bow for as long as the button is held. What
	// leaves the bow when it is let go is up to the move - a beam, or something heavier.
	//
	// ai[0] is the tick the shot was let go, which is what tells the other machines the
	// charge is over; while it is zero the shot is still being gathered.
	public abstract class AstralCast : HeldMove
	{
		// The leap that opens the stance: thrown up hard, slowing as it goes, and then held
		// at that height until the shot is away.
		private const int RiseTicks = 16;
		private const float RiseSpeed = 11f;

		private const float LeanInto = 0.32f;

		// How fast the aim follows the cursor, so the stance has some weight to it.
		private const float AimEase = 0.22f;

		public override string Texture => "ExtendedMovset/Content/Items/AstralSoul";

		protected abstract int MaxCharge { get; }

		// How long the move lasts once the shot is away.
		protected abstract int AfterTicks { get; }

		// How far from the shoulder the shot is gathered and let go.
		protected virtual float MuzzleReach => 34f;

		protected int ReleaseTick => (int)Projectile.ai[0];

		protected bool Charging => ReleaseTick <= 0;

		protected int AfterAge => Charging ? 0 : Math.Max(0, Age - ReleaseTick);

		protected override int Duration => Charging ? int.MaxValue : ReleaseTick + AfterTicks;

		// Zero for a shot let straight off, one for a shot held to the brim.
		protected float Charge => MathHelper.Clamp((Charging ? Age : ReleaseTick) / (float)MaxCharge, 0f, 1f);

		protected Vector2 Aim => Projectile.velocity.SafeNormalize(Vector2.UnitX);

		protected Vector2 Muzzle => Owner.MountedCenter + Aim * MuzzleReach;

		// Set the first tick this machine sees the charge is over. The tick the shot leaves
		// is not the same one everywhere - the others only learn of it when ai[0] reaches
		// them - so the sound hangs off noticing rather than off a tick number.
		private bool announced;

		public override void SetDefaults()
		{
			base.SetDefaults();
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.DamageType = DamageClass.Ranged;
			Projectile.friendly = false;
		}

		protected override void Step(Player player)
		{
			Projectile.Center = player.MountedCenter;
			player.direction = Aim.X >= 0f ? 1 : -1;

			if (Projectile.owner == Main.myPlayer)
			{
				Moves.Hover(Age, RiseTicks, RiseSpeed);
			}

			Moves.Lean(LeanInto * player.direction);
			PoseArm(player, Aim.ToRotation());

			if (Charging)
			{
				ChargeStep(player);
				return;
			}

			if (!announced)
			{
				announced = true;
				SoundEngine.PlaySound(SoundID.Item72, player.Center);
			}

			AfterStep(player);
		}

		private void ChargeStep(Player player)
		{
			GatherDust();
			// Pinch pulls by a fraction of the offset, so its strength is well under one;
			// its progress is the core it leaves alone, which spares the gathered orb.
			DistortionSystem.Add(Muzzle, 70f + 80f * Charge, 0.35f + 0.5f * Charge, DistortionKind.Pinch, 0.25f, AstralPalette.Aura, 0.15f);
			Lighting.AddLight(Muzzle, AstralPalette.Edge.ToVector3() * (0.4f + Charge));

			if (Age % 20 == 0)
			{
				SoundEngine.PlaySound(SoundID.Item15 with { Volume = 0.4f, Pitch = -0.5f + Charge }, player.Center);
			}

			if (Projectile.owner != Main.myPlayer)
			{
				return;
			}

			Vector2 wanted = (Main.MouseWorld - player.MountedCenter).SafeNormalize(Aim);
			Projectile.velocity = Vector2.Lerp(Aim, wanted, AimEase).SafeNormalize(Aim);

			// The other machines need the aim as it drifts, not only where it started.
			if (Age % 6 == 0)
			{
				Projectile.netUpdate = true;
			}

			if (Age < MaxCharge && StillHeld)
			{
				return;
			}

			Projectile.ai[0] = Math.Max(1, Age);
			Projectile.netUpdate = true;
			Release(player, Aim, Charge);
		}

		// The sky pulled in toward the bow, faster the fuller the charge.
		private void GatherDust()
		{
			int count = 1 + (int)(Charge * 3f);

			for (int i = 0; i < count; i++)
			{
				float angle = Main.rand.NextFloat(MathHelper.TwoPi);
				float distance = Main.rand.NextFloat(70f, 150f);
				Vector2 at = Muzzle + angle.ToRotationVector2() * distance;
				Vector2 inward = (Muzzle - at) / distance * Main.rand.NextFloat(4f, 9f);

				Dust dust = Dust.NewDustPerfect(at, AstralPalette.Dust(i), inward, 0, Color.White, Main.rand.NextFloat(1f, 1.7f));
				dust.noGravity = true;
			}
		}

		// What leaves the bow. Only ever called on the machine that cast it.
		protected abstract void Release(Player player, Vector2 aim, float charge);

		// The move once the shot is away; nothing by default.
		protected virtual void AfterStep(Player player)
		{
		}

		protected virtual void AfterDraw(Player player)
		{
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Player player = Owner;

			if (Charging)
			{
				DrawGathering();
			}
			else
			{
				AfterDraw(player);
			}

			DrawWeapon(player);
			return false;
		}

		// The gathered shot: a magic circle stood on its edge at the bow with the sky
		// balling up inside it.
		protected virtual void DrawGathering()
		{
			Vector2 muzzle = Muzzle - Main.screenPosition;
			float radius = MathHelper.Lerp(8f, 46f, Charge);
			float throb = 1f + 0.06f * (float)Math.Sin(Age * 0.3f);

			MagicCircle.Draw(muzzle, radius * 2.4f, AstralPalette.Edge, AstralPalette.Aura, AstralPalette.Trim, Age * 0.06f, 0.35f + 0.5f * Charge, 5);

			CosmicFill.Begin();
			CosmicFill.Shape(ProceduralTextures.Glow, muzzle, Color.White, radius * 2f * throb);
			CosmicFill.End();

			ProceduralTextures.Draw(ProceduralTextures.Glow, muzzle, ProceduralTextures.Additive(AstralPalette.Aura) * 0.5f, radius * 5f);
			ProceduralTextures.Draw(ProceduralTextures.PhotonRing, muzzle, ProceduralTextures.Additive(AstralPalette.Core) * (0.4f + 0.5f * Charge), radius * 2.4f);
		}

		// The weapon in hand through the stance. A bow by default: its sprite stands
		// upright, so it turns a quarter past the aim to face it.
		protected virtual void DrawWeapon(Player player)
		{
			Texture2D bow = TextureAssets.Projectile[Type].Value;
			Vector2 grip = player.MountedCenter + Aim * 12f - Main.screenPosition;

			CosmicWeapon.Draw(bow, grip, Aim.ToRotation() + MathHelper.PiOver2, bow.Size() / 2f, 1.1f, SpriteEffects.None);
		}
	}
}
