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
	// The hole the seed opens. For three seconds it drags in everything around it, enemies
	// and loose items alike, grinding down whatever reaches the middle; then it caves in on
	// itself and everything it gathered goes up at once. Its charge rides in ai[0].
	public class AstralBlackHole : ModProjectile
	{
		private const int OpenTicks = 180;
		private const int BurstTicks = 45;
		private const int Total = OpenTicks + BurstTicks;

		// Ticks the horizon takes to swell to its full size once it opens.
		private const int Swelling = 22;

		private const float SmallHorizon = 40f;
		private const float LargeHorizon = 74f;

		private const float PullRadius = 520f;
		private const float PullStrength = 1.15f;
		private const float BossPull = 0.22f;
		private const float ItemPull = 0.75f;

		private const float CoreRatio = 1.25f;
		private const float BlastRatio = 5.5f;

		private const float GrindDamage = 0.3f;
		private const float BurstDamage = 3.2f;

		private const float OpenSwirl = 0.55f;
		private const float CollapseSwirl = 2.2f;

		public override string Texture => "Terraria/Images/Item_0";

		private int Age => Total - Projectile.timeLeft;

		private float Charge => MathHelper.Clamp(Projectile.ai[0], 0f, 1f);

		private bool Collapsing => Age >= OpenTicks;

		private float CollapseProgress => MathHelper.Clamp((Age - OpenTicks) / (float)BurstTicks, 0f, 1f);

		// Swells as it opens, and is pulled down to nothing as it caves in.
		private float Horizon
		{
			get
			{
				float full = MathHelper.Lerp(SmallHorizon, LargeHorizon, Charge);
				float swelling = MathHelper.Clamp(Age / (float)Swelling, 0.2f, 1f);
				return Collapsing ? full * (1f - CollapseProgress * 0.85f) : full * swelling;
			}
		}

		private float Reach => PullRadius * MathHelper.Lerp(0.8f, 1.3f, Charge);

		public override void SetDefaults()
		{
			Projectile.width = 32;
			Projectile.height = 32;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Ranged;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Total;
			Projectile.tileCollide = false;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 12;
			Projectile.netImportant = true;
		}

		public override void AI()
		{
			if (Age == 0)
			{
				SoundEngine.PlaySound(SoundID.Item67, Projectile.Center);
			}

			if (Age == OpenTicks)
			{
				Collapse();
			}

			if (!Collapsing)
			{
				PullEnemies();
				PullItems();
			}

			Warp();
			DiskSparks();

			Lighting.AddLight(Projectile.Center, AstralPalette.Aura.ToVector3() * 0.9f);
		}

		private void Collapse()
		{
			// Everything ground down by the core is still on cooldown, so the timers are
			// wiped and the implosion lands on all of it as one blow.
			System.Array.Clear(Projectile.localNPCImmunity);
			Projectile.localNPCHitCooldown = BurstTicks;

			SoundEngine.PlaySound(SoundID.Item62, Projectile.Center);
			DistortionSystem.AddPulse(Projectile.Center, Horizon * 9f, 28f, 26, AstralPalette.Hot, 0.3f);

			// What it gathered is thrown back out as it goes.
			ScatterItems();
		}

		private void PullEnemies()
		{
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC npc = Main.npc[i];

				if (!npc.active || npc.friendly || npc.dontTakeDamage || npc.immortal)
				{
					continue;
				}

				Vector2 toward = Projectile.Center - npc.Center;
				float distance = toward.Length();

				if (distance > Reach || distance < 6f)
				{
					continue;
				}

				float strength = PullStrength * (1f - distance / Reach) * (npc.boss ? BossPull : 1f);
				npc.velocity += toward / distance * strength;
			}
		}

		private void PullItems()
		{
			for (int i = 0; i < Main.maxItems; i++)
			{
				Item drop = Main.item[i];

				if (!drop.active || drop.type <= ItemID.None)
				{
					continue;
				}

				Vector2 toward = Projectile.Center - drop.Center;
				float distance = toward.Length();

				if (distance > Reach || distance < 6f)
				{
					continue;
				}

				drop.velocity += toward / distance * ItemPull * (1f - distance / Reach);
			}
		}

		// Loose items are flung clear rather than destroyed, so nothing gathered is lost.
		private void ScatterItems()
		{
			for (int i = 0; i < Main.maxItems; i++)
			{
				Item drop = Main.item[i];

				if (!drop.active || Vector2.DistanceSquared(drop.Center, Projectile.Center) > Reach * Reach)
				{
					continue;
				}

				drop.velocity = (drop.Center - Projectile.Center).SafeNormalize(Vector2.UnitY) * Main.rand.NextFloat(4f, 9f);
			}
		}

		private void Warp()
		{
			float swirl = Collapsing ? MathHelper.Lerp(OpenSwirl, CollapseSwirl, CollapseProgress) : OpenSwirl;
			LensSystem.Drive(this, Projectile.Center, Horizon, swirl);

			// The lens already bends the light here; this only turns it. Swirl is in radians.
			DistortionSystem.Add(Projectile.Center, Reach * 0.6f, Collapsing ? -1.8f : 1.1f, DistortionKind.Swirl, 0f, AstralPalette.Aura, 0.15f);
			DistortionSystem.KeepWarm();
		}

		private void DiskSparks()
		{
			for (int i = 0; i < 3; i++)
			{
				float angle = Main.rand.NextFloat(MathHelper.TwoPi);
				Vector2 at = Projectile.Center + angle.ToRotationVector2() * Horizon * Main.rand.NextFloat(2f, 3.4f);
				Vector2 tangent = angle.ToRotationVector2().RotatedBy(MathHelper.PiOver2) * Main.rand.NextFloat(3f, 7f);
				Vector2 inward = (Projectile.Center - at).SafeNormalize(Vector2.Zero) * 2.5f;

				Dust dust = Dust.NewDustPerfect(at, AstralPalette.Dust(i), tangent + inward, 0, Color.White, Main.rand.NextFloat(1.1f, 1.9f));
				dust.noGravity = true;
			}
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			float radius = Collapsing ? Horizon * BlastRatio * (0.4f + CollapseProgress) : Horizon * CoreRatio;
			Vector2 closest = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());

			return Vector2.DistanceSquared(closest, Projectile.Center) <= radius * radius;
		}

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			if (Collapsing)
			{
				modifiers.SourceDamage *= BurstDamage;
				return;
			}

			modifiers.SourceDamage *= GrindDamage;

			// Knockback would throw them straight back out of what is dragging them in.
			modifiers.Knockback *= 0f;
		}

		public override void OnKill(int timeLeft)
		{
			LensSystem.Release(this);

			for (int i = 0; i < 24; i++)
			{
				Dust dust = Dust.NewDustPerfect(Projectile.Center, AstralPalette.Dust(i), Main.rand.NextVector2Circular(12f, 12f), 0, Color.White, Main.rand.NextFloat(1.4f, 2.4f));
				dust.noGravity = true;
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Vector2 center = Projectile.Center - Main.screenPosition;
			float horizon = Horizon;
			float opacity = Collapsing ? 1f - CollapseProgress * 0.7f : MathHelper.Clamp(Age / 10f, 0f, 1f);

			BlackHoleRenderer.DrawBehind(center, horizon, Age, AstralPalette.Hot, AstralPalette.Aura, opacity);
			BlackHoleRenderer.DrawCore(center, horizon, Age, AstralPalette.Hot, AstralPalette.Core, opacity);
			BlackHoleRenderer.DrawFront(center, horizon, Age, AstralPalette.Hot, AstralPalette.Aura, opacity);

			if (Collapsing)
			{
				ProceduralFx.DrawBlast(center, horizon * BlastRatio * 1.6f, CollapseProgress, AstralPalette.Hot, AstralPalette.Aura, AstralPalette.Core, 6);
			}

			return false;
		}
	}
}
