using ExtendedMovset.Common.Effects;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ExtendedMovset.Content.Projectiles
{
	// The same stance as the beam, gathered the same way, but what leaves the bow is a
	// seed instead of a column: wherever it lands, it opens.
	public class AstralSingularity : AstralCast
	{
		private const int Recover = 16;

		private const float ThrowSpeed = 13f;
		private const float ChargedSpeed = 7f;
		private const float ChargedDamage = 2.2f;

		protected override int MaxCharge => 110;

		protected override int AfterTicks => Recover;

		protected override void Release(Player player, Vector2 aim, float charge)
		{
			SoundEngine.PlaySound(SoundID.Item92, player.Center);

			Vector2 velocity = aim * (ThrowSpeed + ChargedSpeed * charge);
			int damage = (int)(Projectile.damage * MathHelper.Lerp(1f, ChargedDamage, charge));

			Projectile.NewProjectile(Projectile.GetSource_FromThis(), Muzzle, velocity, ModContent.ProjectileType<SingularityShot>(), damage, Projectile.knockBack, Projectile.owner, charge);
		}

		protected override void AfterStep(Player player)
		{
			// The bow is left smoking where the seed tore out of it.
			if (Main.rand.NextBool(2))
			{
				Dust dust = Dust.NewDustPerfect(Muzzle, AstralPalette.Dust(AfterAge), Aim.RotatedByRandom(0.7f) * Main.rand.NextFloat(1f, 5f), 0, Color.White, Main.rand.NextFloat(1f, 1.6f));
				dust.noGravity = true;
			}
		}
	}
}
