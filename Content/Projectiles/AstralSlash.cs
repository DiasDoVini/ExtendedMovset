using AstralFx.Graphics;
using ExtendedMovset.Common.Effects;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ExtendedMovset.Content.Projectiles
{
	// The cut a swing throws at the cursor: a crescent of open sky flying edge first.
	// ai[0] is how wide it is drawn, one being the plain cut.
	public class AstralSlash : ModProjectile
	{
		private const int Life = 48;
		private const int FadeTicks = 6;

		private const float Radius = 34f;
		private const float Span = 1.45f;
		private const float Thickness = 10f;

		public override string Texture => "Terraria/Images/Item_0";

		// A wider cut is not a fatter one: the blade it is drawn with barely thickens, so
		// the big arcs stay as keen as the small ones.
		private float Size => Projectile.ai[0] <= 0f ? 1f : Projectile.ai[0];

		private float Keen => 0.55f + 0.45f * Size;

		private float Fade
		{
			get
			{
				float appearing = MathHelper.Clamp((Life - Projectile.timeLeft) / 3f, 0f, 1f);
				float leaving = MathHelper.Clamp(Projectile.timeLeft / (float)FadeTicks, 0f, 1f);
				return appearing * leaving;
			}
		}

		public override void SetDefaults()
		{
			Projectile.width = 44;
			Projectile.height = 44;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Melee;
			Projectile.penetrate = 3;
			Projectile.timeLeft = Life;
			Projectile.tileCollide = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 12;
			Projectile.extraUpdates = 1;
		}

		public override void AI()
		{
			Projectile.rotation = Projectile.velocity.ToRotation();
			Projectile.velocity *= 1.01f;

			Lighting.AddLight(Projectile.Center, AstralPalette.Edge.ToVector3() * 0.45f);

			if (!Main.rand.NextBool(2))
			{
				Vector2 across = Projectile.rotation.ToRotationVector2().RotatedBy(MathHelper.PiOver2);
				Vector2 at = Projectile.Center + across * Main.rand.NextFloat(-Radius, Radius) * Size;
				Dust dust = Dust.NewDustPerfect(at, AstralPalette.Dust(Main.rand.Next(3)), -Projectile.velocity * 0.15f, 0, Color.White, Main.rand.NextFloat(1f, 1.6f));
				dust.noGravity = true;
			}
		}

		public override void OnKill(int timeLeft)
		{
			for (int i = 0; i < 10; i++)
			{
				Dust dust = Dust.NewDustPerfect(Projectile.Center, AstralPalette.Dust(i), Main.rand.NextVector2Circular(4f, 4f), 0, Color.White, Main.rand.NextFloat(1.1f, 1.8f));
				dust.noGravity = true;
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			float fade = Fade;

			if (fade <= 0f)
			{
				return false;
			}

			// The arc's circle sits behind the cut, so the crescent bulges the way it flies.
			float radius = Radius * Size;
			Vector2 center = Projectile.Center - Projectile.rotation.ToRotationVector2() * (radius * 0.6f) - Main.screenPosition;

			SlashArt.DrawCrescent(center, radius, Projectile.rotation, Span, Thickness * Keen, fade);
			ProceduralTextures.Draw(ProceduralTextures.Glow, Projectile.Center - Main.screenPosition, ProceduralTextures.Additive(AstralPalette.Aura) * (0.3f * fade), 54f * Size);

			return false;
		}
	}
}
