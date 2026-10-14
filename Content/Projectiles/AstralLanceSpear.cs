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
	// The spear once it leaves the hand: it runs dead straight, goes through everything,
	// and leaves a beam of sky hanging from where it was thrown to where it is. Each enemy
	// it passes and the wall it finally bites into go off in a burst. ai[0] is the charge.
	public class AstralLanceSpear : ModProjectile
	{
		// Moved in several small steps a tick, so nothing is skipped at this speed.
		public const int Updates = 4;

		private const int FlightTime = 45;
		private const int BeamFade = 120;
		private const float BurstDamage = 0.5f;

		private const float ThinBeam = 8f;
		private const float FullBeam = 22f;
		private const float SmallBurst = 70f;
		private const float LargeBurst = 150f;

		// Every machine runs the same clock from the spawn, so none of this needs syncing.
		private Vector2? start;
		private int updates;
		private bool landed;

		public override string Texture => "ExtendedMovset/Content/Items/AstralLance";

		private float Charge => MathHelper.Clamp(Projectile.ai[0], 0f, 1f);

		private int Age => updates / Updates;

		private float BeamOpacity => 1f - MathHelper.Clamp(Age / (float)BeamFade, 0f, 1f);

		private float BeamWidth => MathHelper.Lerp(ThinBeam, FullBeam, Charge);

		private float BurstRadius => MathHelper.Lerp(SmallBurst, LargeBurst, Charge);

		public override void SetDefaults()
		{
			Projectile.width = 18;
			Projectile.height = 18;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Melee;
			Projectile.penetrate = -1;
			Projectile.extraUpdates = Updates - 1;
			Projectile.timeLeft = (BeamFade + 5) * Updates;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = -1;
		}

		public override void AI()
		{
			start ??= Projectile.Center;
			updates++;

			if (updates == 1)
			{
				SoundEngine.PlaySound(SoundID.Item60 with { Pitch = 0.1f + 0.3f * Charge }, Projectile.Center);
			}

			if (Age >= BeamFade)
			{
				Projectile.Kill();
				return;
			}

			if (landed)
			{
				return;
			}

			Projectile.rotation = Projectile.velocity.ToRotation();

			if (Age >= FlightTime)
			{
				Land(false);
				return;
			}

			Lighting.AddLight(Projectile.Center, AstralPalette.Edge.ToVector3() * (0.6f + 0.4f * Charge));

			if (updates % 2 == 0)
			{
				Dust dust = Dust.NewDustPerfect(Projectile.Center, AstralPalette.Dust(updates), Main.rand.NextVector2Circular(1.5f, 1.5f), 0, Color.White, 1f + Charge * 0.6f);
				dust.noGravity = true;
			}
		}

		public override bool OnTileCollide(Vector2 oldVelocity)
		{
			Projectile.position += oldVelocity;
			Land(true);
			return false;
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			Burst(target.Center);
		}

		// The spear stops where it struck; the beam stays behind to fade out on its own.
		private void Land(bool hitWall)
		{
			landed = true;
			Projectile.velocity = Vector2.Zero;
			Projectile.friendly = false;
			Projectile.tileCollide = false;

			if (hitWall)
			{
				Burst(Projectile.Center);
			}
		}

		private void Burst(Vector2 position)
		{
			if (Projectile.owner != Main.myPlayer)
			{
				return;
			}

			Projectile.NewProjectile(Projectile.GetSource_FromThis(), position, Vector2.Zero, ModContent.ProjectileType<AstralBurst>(),
				(int)(Projectile.damage * BurstDamage), Projectile.knockBack, Projectile.owner, BurstRadius);
		}

		public override bool? CanDamage() => landed ? false : null;

		// Hits along the whole shaft, and along the stretch covered since the last step.
		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			Vector2 along = Projectile.rotation.ToRotationVector2();
			float half = AstralLanceCharge.Length * 0.5f;
			float point = 0f;

			return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
				Projectile.Center - along * half - Projectile.velocity, Projectile.Center + along * half, 14f, ref point);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (start == null)
			{
				return false;
			}

			DrawBeam();

			if (landed)
			{
				ProceduralTextures.Draw(ProceduralTextures.Glow, Projectile.Center - Main.screenPosition, ProceduralTextures.Additive(AstralPalette.Hot) * (0.6f * BeamOpacity), BeamWidth * 4f);
				return false;
			}

			DrawSpear();
			return false;
		}

		// A straight band of sky from the throw back to the spear, fading as it hangs.
		private void DrawBeam()
		{
			Vector2 from = start.Value - Main.screenPosition;
			Vector2 span = Projectile.Center - start.Value;
			float length = span.Length();
			float opacity = BeamOpacity;

			if (length <= 1f || opacity <= 0f)
			{
				return;
			}

			float rotation = span.ToRotation();
			float width = BeamWidth;

			Band(from, rotation, length, width * 2.2f, ProceduralTextures.Additive(AstralPalette.Aura) * (0.3f * opacity));

			CosmicFill.Begin();
			CosmicFill.Beam(from, rotation, length, width, Color.White * opacity);
			CosmicFill.End();

			Band(from, rotation, length, width * 0.25f, ProceduralTextures.Additive(AstralPalette.Core) * (0.9f * opacity));
		}

		private void DrawSpear()
		{
			Texture2D spear = TextureAssets.Projectile[Type].Value;
			bool facingLeft = Projectile.velocity.X < 0f;
			SpriteEffects effects = facingLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
			Vector2 origin = facingLeft ? new Vector2(spear.Width, spear.Height) : new Vector2(0f, spear.Height);
			float rotation = Projectile.rotation + (facingLeft ? MathHelper.PiOver4 * 3f : MathHelper.PiOver4);
			Vector2 butt = Projectile.Center - Projectile.rotation.ToRotationVector2() * (AstralLanceCharge.Length * 0.5f) - Main.screenPosition;

			CosmicWeapon.Draw(spear, butt, rotation, origin, 1.15f, effects);
			ProceduralTextures.Draw(ProceduralTextures.Glow, Projectile.Center + Projectile.rotation.ToRotationVector2() * (AstralLanceCharge.Length * 0.5f) - Main.screenPosition, ProceduralTextures.Additive(AstralPalette.Core) * 0.8f, BeamWidth * 3f);
		}

		private static void Band(Vector2 start, float rotation, float length, float width, Color color)
		{
			Vector2 origin = new Vector2(0f, ProceduralTextures.BandWidth / 2f);
			Vector2 scale = new Vector2(length / ProceduralTextures.BandLength, width / ProceduralTextures.BandWidth);

			Main.EntitySpriteDraw(ProceduralTextures.Band, start, null, color, rotation, origin, scale, SpriteEffects.None, 0);
		}
	}
}
