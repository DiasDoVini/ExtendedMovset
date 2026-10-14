using AstralFx.Graphics;
using ExtendedMovset.Common.Effects;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ExtendedMovset.Content.Projectiles
{
	// What the Astral Soul makes of an ordinary arrow: a sliver of night sky that leaves a
	// thread of it behind.
	public class AstralArrow : ModProjectile
	{
		private const float Length = 46f;
		private const float Thickness = 11f;

		public override string Texture => "Terraria/Images/Item_0";

		public override void SetDefaults()
		{
			Projectile.width = 10;
			Projectile.height = 10;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Ranged;
			Projectile.penetrate = 2;
			Projectile.timeLeft = 220;
			Projectile.tileCollide = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 10;
			Projectile.extraUpdates = 1;
			Projectile.arrow = true;
		}

		public override void AI()
		{
			Projectile.rotation = Projectile.velocity.ToRotation();
			Projectile.velocity.Y += 0.018f;

			Lighting.AddLight(Projectile.Center, AstralPalette.Edge.ToVector3() * 0.35f);

			if (Main.rand.NextBool(3))
			{
				Dust dust = Dust.NewDustPerfect(Projectile.Center, AstralPalette.Dust(Projectile.timeLeft), -Projectile.velocity * 0.08f, 0, Color.White, Main.rand.NextFloat(0.9f, 1.4f));
				dust.noGravity = true;
			}
		}

		public override void OnKill(int timeLeft)
		{
			for (int i = 0; i < 6; i++)
			{
				Dust dust = Dust.NewDustPerfect(Projectile.Center, AstralPalette.Dust(i), Main.rand.NextVector2Circular(3f, 3f), 0, Color.White, Main.rand.NextFloat(1f, 1.5f));
				dust.noGravity = true;
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Vector2 center = Projectile.Center - Main.screenPosition;

			ProceduralTextures.DrawStretched(ProceduralTextures.Glow, center, ProceduralTextures.Additive(AstralPalette.Aura) * 0.55f, Length * 1.6f, Thickness * 2.2f, Projectile.rotation);

			CosmicFill.Begin();
			CosmicFill.Stretched(ProceduralTextures.Glow, center, Color.White, Length, Thickness, Projectile.rotation);
			CosmicFill.End();

			ProceduralTextures.DrawStretched(ProceduralTextures.Glow, center, ProceduralTextures.Additive(AstralPalette.Core) * 0.8f, Length * 0.4f, Thickness * 0.4f, Projectile.rotation);

			return false;
		}
	}
}
