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
	// Rapid Slash: one hard push along the line to the cursor, untouchable for as long as
	// it lasts, leaving a row of cuts hanging in the air behind him.
	public class RapidSlash : HeldMove
	{
		private const int WindUp = 5;
		private const int DashEnd = 23;
		private const int Total = 32;

		private const float DashSpeed = 30f;
		private const float DashDamage = 0.9f;

		// One cut dropped every few ticks of the dash, each thrown clear of the line so the
		// row reads as a trail rather than a single smear.
		private const int CutGap = 3;
		private const float CutSize = 1.2f;
		private const float CutDamage = 0.6f;
		private const float CutDrift = 2.5f;

		private const int TrailLength = 24;

		private PlayerFx.Trail trail;

		public override string Texture => "ExtendedMovset/Content/Items/AstralBlade";

		protected override int Duration => Total;

		private float Aim => Projectile.velocity.ToRotation();

		private bool Dashing => Age >= WindUp && Age < DashEnd;

		public override void SetDefaults()
		{
			base.SetDefaults();
			Projectile.width = 86;
			Projectile.height = 86;
			Projectile.DamageType = DamageClass.Melee;
			Projectile.localNPCHitCooldown = 10;
		}

		protected override void Step(Player player)
		{
			trail ??= new PlayerFx.Trail(TrailLength);
			trail.Record(player.MountedCenter);

			player.direction = System.Math.Cos(Aim) >= 0d ? 1 : -1;
			Moves.Lean(0.45f * player.direction);

			if (Age == 0)
			{
				SoundEngine.PlaySound(SoundID.Item71, player.Center);
			}

			if (Age < WindUp)
			{
				WindUpStep(player);
				return;
			}

			if (Dashing)
			{
				DashStep(player);
				return;
			}

			RecoverStep(player);
		}

		// A single beat of stillness before the push, blade drawn back.
		private void WindUpStep(Player player)
		{
			if (Projectile.owner == Main.myPlayer)
			{
				Moves.Levitate();
			}

			Projectile.Center = player.MountedCenter;
			Projectile.friendly = false;
			PoseArm(player, Aim + MathHelper.Pi * player.direction);

			DistortionSystem.Add(player.Center, 130f, 1.1f, DistortionKind.Pinch, 0.25f, AstralPalette.Aura, 0.15f);
		}

		private void DashStep(Player player)
		{
			Projectile.friendly = true;
			Projectile.Center = player.MountedCenter;
			PoseArm(player, Aim);

			if (Projectile.owner == Main.myPlayer)
			{
				Moves.Drive(Aim.ToRotationVector2() * DashSpeed);
			}

			// The window of immunity is exactly the dash: it opens with it and shuts with it.
			player.immune = true;
			player.immuneTime = System.Math.Max(player.immuneTime, 2);

			DistortionSystem.Add(player.Center, 34f, 4f, DistortionKind.Beam, 0f, AstralPalette.Edge, 0.12f, Aim + MathHelper.Pi, 130f);

			DropCut(player);

			for (int i = 0; i < 3; i++)
			{
				Vector2 at = player.MountedCenter + Main.rand.NextVector2Circular(26f, 26f);
				Dust dust = Dust.NewDustPerfect(at, AstralPalette.Dust(i), -Aim.ToRotationVector2() * Main.rand.NextFloat(2f, 6f), 0, Color.White, Main.rand.NextFloat(1.2f, 2f));
				dust.noGravity = true;
			}
		}

		// A cut left hanging where he passed, thrown to alternating sides of the line.
		private void DropCut(Player player)
		{
			int step = Age - WindUp;

			if (step % CutGap != 0 || Projectile.owner != Main.myPlayer)
			{
				return;
			}

			float side = step / CutGap % 2 == 0 ? 1f : -1f;
			Vector2 across = Aim.ToRotationVector2().RotatedBy(MathHelper.PiOver2 * side);

			Projectile.NewProjectile(Projectile.GetSource_FromThis(), player.MountedCenter, across * CutDrift, ModContent.ProjectileType<AstralSlash>(), (int)(Projectile.damage * CutDamage), Projectile.knockBack, Projectile.owner, CutSize);
		}

		// The dash stops dead and the blade comes back around to rest.
		private void RecoverStep(Player player)
		{
			if (Projectile.owner == Main.myPlayer)
			{
				Moves.Levitate();
			}

			float t = (Age - DashEnd) / (float)(Total - DashEnd);
			float angle = Aim + MathHelper.Lerp(-1.6f, 1.2f, t) * player.direction;

			Projectile.Center = player.MountedCenter + angle.ToRotationVector2() * 52f;
			Projectile.rotation = angle;
			PoseArm(player, angle);
		}

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			if (Dashing)
			{
				modifiers.SourceDamage *= DashDamage;
			}
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			DistortionSystem.AddPulse(target.Center, 110f, 9f, 16, AstralPalette.Hot, 0.15f);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Player player = Owner;
			Texture2D blade = TextureAssets.Projectile[Type].Value;
			int direction = player.direction;
			SpriteEffects effects = direction == 1 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
			Vector2 origin = direction == 1 ? new Vector2(0f, blade.Height) : new Vector2(blade.Width, blade.Height);
			float held = Age < DashEnd ? Aim : Projectile.rotation;
			float rotation = held + (direction == 1 ? MathHelper.PiOver4 : MathHelper.PiOver4 * 3f);

			if (Dashing)
			{
				PlayerFx.DrawAfterimages(trail, blade, blade.Bounds, Vector2.Zero, AstralPalette.Edge, rotation, origin, 1.1f, effects, 0.45f, 3);
				DrawWake(player);
			}

			Vector2 hilt = player.MountedCenter + held.ToRotationVector2() * 14f - Main.screenPosition;
			CosmicWeapon.Draw(blade, hilt, rotation, origin, 1.15f, effects);

			if (Age >= DashEnd)
			{
				float t = (Age - DashEnd) / (float)(Total - DashEnd);
				float from = Aim - 1.6f * direction;
				SlashArt.DrawCrescent(player.MountedCenter - Main.screenPosition, 62f, (from + Projectile.rotation) / 2f, System.Math.Abs(Projectile.rotation - from), 13f, MathHelper.Clamp(1f - t, 0f, 1f));
			}

			return false;
		}

		// A thin band of open sky down the line the dash has covered so far.
		private void DrawWake(Player player)
		{
			if (trail == null || !trail.Has(TrailLength - 1))
			{
				return;
			}

			Vector2 from = trail[TrailLength - 1];
			Vector2 to = player.MountedCenter;
			Vector2 span = to - from;
			float length = span.Length();

			if (length < 8f)
			{
				return;
			}

			SlashArt.DrawCut((from + to) / 2f - Main.screenPosition, span.ToRotation(), length, 16f, 0.75f);
		}
	}
}
