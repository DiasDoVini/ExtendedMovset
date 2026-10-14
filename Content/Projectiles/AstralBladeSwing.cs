using System;
using AstralFx.Graphics;
using AstralFx.Systems;
using ExtendedMovset.Common.Effects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ExtendedMovset.Content.Projectiles
{
	// One blow of the Astral Blade's combo. Which blow it is rides in ai[0]: an overhead
	// cut, the rising cut back through the same line, and a thrust that runs the blade out
	// in front of the caster. Each one throws a cut of its own at the cursor.
	public class AstralBladeSwing : HeldMove
	{
		public const int Steps = 3;

		private const int SlashTicks = 20;
		private const int ThrustTicks = 24;

		// Where the hilt sits from the shoulder, and how far out the swing's hitbox rides.
		private const float HiltOffset = 14f;
		private const float SwingReach = 48f;

		// The tick the swing throws its cut, a third of the way into the arc.
		private const int ReleaseFrame = 7;

		private const float SlashDamage = 0.55f;
		private const float ThrustDamage = 1.5f;

		// The combo throws wide, keen arcs; the thrust throws a tighter one down its line.
		private const float SlashSize = 1.7f;
		private const float ThrustSize = 1.25f;

		// The arc each blow covers, from where the blade is raised to where it lands. The
		// thrust does not sweep, so its pair is empty.
		private static readonly float[] Raised = { -2.3f, 2.3f, 0f };
		private static readonly float[] Landed = { 0.95f, -0.95f, 0f };

		public override string Texture => "ExtendedMovset/Content/Items/AstralBlade";

		private int Motion => (int)Projectile.ai[0];

		private bool Thrusting => Motion == 2;

		private float Aim => Projectile.velocity.ToRotation();

		protected override int Duration => Thrusting ? ThrustTicks : SlashTicks;

		public override void SetDefaults()
		{
			base.SetDefaults();
			Projectile.width = 54;
			Projectile.height = 54;
			Projectile.DamageType = DamageClass.Melee;
			Projectile.ownerHitCheck = true;
		}

		protected override void Step(Player player)
		{
			player.direction = Math.Cos(Aim) >= 0d ? 1 : -1;

			float angle = BladeAngle(player);
			float reach = Thrusting ? ThrustReach() : SwingReach;

			Projectile.Center = player.MountedCenter + angle.ToRotationVector2() * reach;
			Projectile.rotation = angle;
			PoseArm(player, angle);

			EdgeDust(player, angle, reach);

			if (Age == ReleaseFrame && Projectile.owner == Main.myPlayer)
			{
				ThrowCut(player, angle);
			}
		}

		// Where the blade points now: the sweep runs from raised to landed, eased so the
		// blow starts slowly and whips through the middle of its arc.
		private float BladeAngle(Player player)
		{
			if (Thrusting)
			{
				return Aim;
			}

			float t = Progress;
			float eased = t * t * (3f - 2f * t);

			return Aim + MathHelper.Lerp(Raised[Motion], Landed[Motion], eased) * player.direction;
		}

		// The thrust pulls the blade back to the hip, runs it out, then lets it drop.
		private float ThrustReach()
		{
			float t = Progress;

			if (t < 0.3f)
			{
				return MathHelper.Lerp(22f, 4f, t / 0.3f);
			}

			if (t < 0.52f)
			{
				return MathHelper.Lerp(4f, 96f, (t - 0.3f) / 0.22f);
			}

			return MathHelper.Lerp(96f, 42f, (t - 0.52f) / 0.48f);
		}

		private void ThrowCut(Player player, float angle)
		{
			Vector2 aim = (Main.MouseWorld - player.MountedCenter).SafeNormalize(angle.ToRotationVector2());
			Vector2 from = player.MountedCenter + aim * 32f;
			int damage = (int)(Projectile.damage * (Thrusting ? ThrustDamage : SlashDamage));

			if (Thrusting)
			{
				// The thrust sends one heavy cut straight down the line it opened.
				Projectile.NewProjectile(Projectile.GetSource_FromThis(), from, aim * 17f, ModContent.ProjectileType<AstralSlash>(), damage, Projectile.knockBack, Projectile.owner, ThrustSize);
				return;
			}

			Projectile.NewProjectile(Projectile.GetSource_FromThis(), from, aim * 14f, ModContent.ProjectileType<AstralSlash>(), damage, Projectile.knockBack, Projectile.owner, SlashSize);
		}

		private void EdgeDust(Player player, float angle, float reach)
		{
			if (Main.rand.NextBool(2))
			{
				return;
			}

			Vector2 along = angle.ToRotationVector2();
			Vector2 at = player.MountedCenter + along * Main.rand.NextFloat(HiltOffset, reach + 22f);
			Dust dust = Dust.NewDustPerfect(at, AstralPalette.Dust(Main.rand.Next(3)), along.RotatedBy(MathHelper.PiOver2) * Main.rand.NextFloat(-2f, 2f), 0, Color.White, Main.rand.NextFloat(1.1f, 1.7f));
			dust.noGravity = true;
		}

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			if (Thrusting)
			{
				modifiers.SourceDamage *= 1.35f;
				modifiers.SetCrit();
			}
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			DistortionSystem.AddPulse(target.Center, 80f, 7f, 14, AstralPalette.Hot, 0.15f);

			for (int i = 0; i < 8; i++)
			{
				Dust dust = Dust.NewDustPerfect(target.Center, AstralPalette.Dust(i), Main.rand.NextVector2Circular(5f, 5f), 0, Color.White, Main.rand.NextFloat(1.2f, 2f));
				dust.noGravity = true;
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Player player = Owner;
			float fade = MathHelper.Clamp(Progress * 5f, 0f, 1f) * MathHelper.Clamp(1f - (Progress - 0.5f) * 2f, 0f, 1f);
			Vector2 shoulder = player.MountedCenter - Main.screenPosition;

			DrawTrail(player, shoulder, fade);

			Texture2D blade = TextureAssets.Projectile[Type].Value;
			int direction = player.direction;
			SpriteEffects effects = direction == 1 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
			Vector2 origin = direction == 1 ? new Vector2(0f, blade.Height) : new Vector2(blade.Width, blade.Height);

			// The sprite points up and to the right; flipped it points up and to the left,
			// so the turn that lines it up with the swing changes with it.
			float rotation = Projectile.rotation + (direction == 1 ? MathHelper.PiOver4 : MathHelper.PiOver4 * 3f);
			Vector2 hilt = player.MountedCenter + Projectile.rotation.ToRotationVector2() * HiltOffset - Main.screenPosition;

			CosmicWeapon.Draw(blade, hilt, rotation, origin, 1.15f, effects);
			ProceduralTextures.Draw(ProceduralTextures.Glow, Projectile.Center - Main.screenPosition, ProceduralTextures.Additive(AstralPalette.Edge) * (0.5f * fade), 60f);

			return false;
		}

		// The sky showing through the arc the blade has cut so far.
		private void DrawTrail(Player player, Vector2 shoulder, float fade)
		{
			if (fade <= 0f)
			{
				return;
			}

			if (Thrusting)
			{
				float length = ThrustReach() + 40f;
				SlashArt.DrawCut(shoulder + Aim.ToRotationVector2() * (length / 2f), Aim, length, 10f, fade * 0.9f);
				return;
			}

			float from = Aim + Raised[Motion] * player.direction;
			float to = Projectile.rotation;
			float span = Math.Abs(to - from);

			SlashArt.DrawCrescent(shoulder, SwingReach + 16f, (from + to) / 2f, span, 15f, fade);
		}
	}
}
