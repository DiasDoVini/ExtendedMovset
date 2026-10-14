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
	// One burst of sky, for anything in this mod that needs to go off somewhere: it opens,
	// hits everything in reach once, and fades. Its reach rides in ai[0].
	public class AstralBurst : ModProjectile
	{
		private const int Life = 26;
		private const float DefaultRadius = 90f;

		public override string Texture => "Terraria/Images/Item_0";

		private int Age => Life - Projectile.timeLeft;

		private float Progress => MathHelper.Clamp(Age / (float)Life, 0f, 1f);

		private float Radius => Projectile.ai[0] <= 0f ? DefaultRadius : Projectile.ai[0];

		// The front runs out fast and eases into its full reach.
		private float Front => Radius * (1f - (1f - Progress) * (1f - Progress));

		public override void SetDefaults()
		{
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Melee;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Life;
			Projectile.tileCollide = false;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = -1;
		}

		public override void AI()
		{
			if (Age != 0)
			{
				return;
			}

			SoundEngine.PlaySound(SoundID.Item62 with { Pitch = 0.3f }, Projectile.Center);
			DistortionSystem.AddPulse(Projectile.Center, Radius * 2.2f, Radius * 0.14f, 18, AstralPalette.Hot, 0.25f);

			for (int i = 0; i < 16; i++)
			{
				Vector2 outward = Main.rand.NextVector2CircularEdge(1f, 1f) * Main.rand.NextFloat(3f, 9f);
				Dust dust = Dust.NewDustPerfect(Projectile.Center, AstralPalette.Dust(i), outward, 0, Color.White, Main.rand.NextFloat(1.2f, 2f));
				dust.noGravity = true;
			}
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			Vector2 closest = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());
			return Vector2.DistanceSquared(closest, Projectile.Center) <= Front * Front;
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Vector2 center = Projectile.Center - Main.screenPosition;

			ProceduralFx.DrawBlast(center, Radius, Progress, AstralPalette.Hot, AstralPalette.Aura, AstralPalette.Core, 5);

			CosmicFill.Begin();
			CosmicFill.Shape(ProceduralTextures.Glow, center, Color.White * (1f - Progress), Front * 1.4f);
			CosmicFill.End();

			return false;
		}
	}
}
