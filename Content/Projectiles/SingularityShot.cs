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
	// The seed the Astral Soul throws. It carries its charge in ai[0] and does nothing on
	// its own: the first thing it touches, enemy or wall, is where it opens into a hole.
	public class SingularityShot : ModProjectile
	{
		private const int Life = 300;
		private const float Radius = 13f;

		public override string Texture => "Terraria/Images/Item_0";

		private float Charge => MathHelper.Clamp(Projectile.ai[0], 0f, 1f);

		public override void SetDefaults()
		{
			Projectile.width = 22;
			Projectile.height = 22;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Ranged;
			Projectile.penetrate = 1;
			Projectile.timeLeft = Life;
			Projectile.tileCollide = true;
			Projectile.netImportant = true;
		}

		public override void AI()
		{
			Projectile.rotation += 0.24f;
			Projectile.velocity.Y += 0.06f;

			Lighting.AddLight(Projectile.Center, AstralPalette.Aura.ToVector3() * 0.7f);
			DistortionSystem.Add(Projectile.Center, 70f, 0.6f, DistortionKind.Pinch, 0.35f, AstralPalette.Aura, 0.12f);

			// A tail of sky drawn in after it.
			Vector2 behind = Projectile.Center - Projectile.velocity;
			Dust dust = Dust.NewDustPerfect(behind + Main.rand.NextVector2Circular(8f, 8f), AstralPalette.Dust(Projectile.timeLeft), -Projectile.velocity * 0.12f, 0, Color.White, Main.rand.NextFloat(1.1f, 1.8f));
			dust.noGravity = true;
		}

		public override bool OnTileCollide(Vector2 oldVelocity)
		{
			Projectile.Kill();
			return false;
		}

		public override void OnKill(int timeLeft)
		{
			SoundEngine.PlaySound(SoundID.Item122, Projectile.Center);

			for (int i = 0; i < 14; i++)
			{
				Dust dust = Dust.NewDustPerfect(Projectile.Center, AstralPalette.Dust(i), Main.rand.NextVector2Circular(6f, 6f), 0, Color.White, Main.rand.NextFloat(1.2f, 2f));
				dust.noGravity = true;
			}

			// One hole, opened by the machine that threw the seed.
			if (Projectile.owner != Main.myPlayer)
			{
				return;
			}

			Projectile.NewProjectile(Projectile.GetSource_Death(), Projectile.Center, Vector2.Zero, ModContent.ProjectileType<AstralBlackHole>(), Projectile.damage, 0f, Projectile.owner, Charge);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Vector2 center = Projectile.Center - Main.screenPosition;
			float radius = Radius * (1f + 0.4f * Charge);

			ProceduralFx.DrawOrb(center, radius, AstralPalette.Aura, AstralPalette.Hot, AstralPalette.Void, Projectile.timeLeft, flares: true);

			CosmicFill.Begin();
			CosmicFill.Shape(ProceduralTextures.PhotonRing, center, Color.White, radius * 3.2f, Projectile.rotation);
			CosmicFill.End();

			return false;
		}
	}
}
