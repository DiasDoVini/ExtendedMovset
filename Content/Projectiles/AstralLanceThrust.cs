using System;
using AstralFx.Graphics;
using AstralFx.Systems;
using ExtendedMovset.Common.Effects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ExtendedMovset.Content.Projectiles
{
	// The lance's plain attack: the shaft is pulled back to the hip and run out at the
	// cursor, leaving a thin tear of sky down the line it opened.
	public class AstralLanceThrust : HeldMove
	{
		private const int Ticks = 22;

		private const float Rest = 20f;
		private const float Coiled = 2f;
		private const float Extended = 112f;
		private const float Recovered = 48f;

		public override string Texture => "ExtendedMovset/Content/Items/AstralLance";

		protected override int Duration => Ticks;

		private float Aim => Projectile.velocity.ToRotation();

		public override void SetDefaults()
		{
			base.SetDefaults();
			Projectile.width = 48;
			Projectile.height = 48;
			Projectile.DamageType = DamageClass.Melee;
			Projectile.ownerHitCheck = true;
		}

		protected override void Step(Player player)
		{
			player.direction = Math.Cos(Aim) >= 0d ? 1 : -1;

			float reach = Reach();
			Projectile.Center = player.MountedCenter + Aim.ToRotationVector2() * (reach * 0.8f);
			Projectile.rotation = Aim;
			PoseArm(player, Aim);

			if (Main.rand.NextBool(2))
			{
				Vector2 tip = player.MountedCenter + Aim.ToRotationVector2() * reach;
				Dust dust = Dust.NewDustPerfect(tip, AstralPalette.Dust(Main.rand.Next(3)), Aim.ToRotationVector2().RotatedByRandom(0.5f) * Main.rand.NextFloat(1f, 4f), 0, Color.White, Main.rand.NextFloat(1f, 1.6f));
				dust.noGravity = true;
			}
		}

		// Coiled at the hip, run out hard, then let back down.
		private float Reach()
		{
			float t = Progress;

			if (t < 0.28f)
			{
				return MathHelper.Lerp(Rest, Coiled, t / 0.28f);
			}

			if (t < 0.48f)
			{
				return MathHelper.Lerp(Coiled, Extended, (t - 0.28f) / 0.2f);
			}

			return MathHelper.Lerp(Extended, Recovered, (t - 0.48f) / 0.52f);
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			DistortionSystem.AddPulse(target.Center, 80f, 7f, 14, AstralPalette.Hot, 0.15f);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Player player = Owner;
			float reach = Reach();
			float fade = MathHelper.Clamp(Progress * 5f, 0f, 1f) * MathHelper.Clamp(1f - (Progress - 0.5f) * 2f, 0f, 1f);
			Vector2 shoulder = player.MountedCenter - Main.screenPosition;

			SlashArt.DrawCut(shoulder + Aim.ToRotationVector2() * (reach / 2f), Aim, reach + 30f, 9f, fade);

			Texture2D spear = TextureAssets.Projectile[Type].Value;
			int direction = player.direction;
			SpriteEffects effects = direction == 1 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
			Vector2 origin = direction == 1 ? new Vector2(0f, spear.Height) : new Vector2(spear.Width, spear.Height);
			float rotation = Aim + (direction == 1 ? MathHelper.PiOver4 : MathHelper.PiOver4 * 3f);
			Vector2 butt = player.MountedCenter + Aim.ToRotationVector2() * (reach - AstralLanceCharge.Length) - Main.screenPosition;

			CosmicWeapon.Draw(spear, butt, rotation, origin, 1.15f, effects);

			return false;
		}
	}
}
