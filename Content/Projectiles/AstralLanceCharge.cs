using AstralFx.Graphics;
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
	// The lance's throw, taken from the same stance the bow casts in: a leap, a stop in
	// mid-air, the body tipped forward and the spear drawn back over the shoulder. Held
	// longer it leaves the hand faster and hits far harder.
	public class AstralLanceCharge : AstralCast
	{
		private const int Recover = 14;

		public const float Length = 74f;

		private const float MinSpeed = 21f;
		private const float MaxSpeed = 45f;
		private const float MinDamage = 1.8f;
		private const float MaxDamage = 4.5f;

		// How far behind the hand the butt of the spear sits, as a share of its length.
		private const float DrawnBack = 0.55f;
		private const float DrawnBackPerCharge = 0.2f;

		public override string Texture => "ExtendedMovset/Content/Items/AstralLance";

		protected override int MaxCharge => 90;

		protected override int AfterTicks => Recover;

		// The sky gathers on the spearhead, which sits a little ahead of the hand even
		// while the shaft is pulled back.
		protected override float MuzzleReach => Length * (1f - DrawnBack) + 8f;

		protected override void Release(Player player, Vector2 aim, float charge)
		{
			SoundEngine.PlaySound(SoundID.Item1 with { Pitch = -0.5f }, player.Center);

			float speed = MathHelper.Lerp(MinSpeed, MaxSpeed, charge);
			int damage = (int)(Projectile.damage * MathHelper.Lerp(MinDamage, MaxDamage, charge));

			Projectile.NewProjectile(Projectile.GetSource_FromThis(), player.MountedCenter, aim * (speed / AstralLanceSpear.Updates),
				ModContent.ProjectileType<AstralLanceSpear>(), damage, Projectile.knockBack * 2f, Projectile.owner, charge);
		}

		protected override void AfterStep(Player player)
		{
			// The empty hand follows the throw through.
			if (Main.rand.NextBool(2))
			{
				Dust dust = Dust.NewDustPerfect(Muzzle, AstralPalette.Dust(AfterAge), Aim.RotatedByRandom(0.6f) * Main.rand.NextFloat(1f, 5f), 0, Color.White, Main.rand.NextFloat(1f, 1.6f));
				dust.noGravity = true;
			}
		}

		// Drawn back over the shoulder, further the fuller the charge, and gone once thrown.
		protected override void DrawWeapon(Player player)
		{
			if (!Charging)
			{
				return;
			}

			Texture2D spear = TextureAssets.Projectile[Type].Value;
			int direction = player.direction;
			SpriteEffects effects = direction == 1 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
			Vector2 origin = direction == 1 ? new Vector2(0f, spear.Height) : new Vector2(spear.Width, spear.Height);
			float angle = Aim.ToRotation();
			float rotation = angle + (direction == 1 ? MathHelper.PiOver4 : MathHelper.PiOver4 * 3f);

			float back = Length * (DrawnBack + DrawnBackPerCharge * Charge);
			Vector2 butt = player.MountedCenter - Aim * back - Main.screenPosition;

			CosmicWeapon.Draw(spear, butt, rotation, origin, 1.15f, effects);
		}
	}
}
