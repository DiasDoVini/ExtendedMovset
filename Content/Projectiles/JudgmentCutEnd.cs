using System;
using AstralFx.Graphics;
using AstralFx.Systems;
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
	// Judgment Cut End: the caster takes hold of the moment itself. The world darkens and
	// everything in reach is held still while a storm of cuts crosses it, and when time is
	// handed back the whole sky comes down in one blow.
	public class JudgmentCutEnd : HeldMove
	{
		private const int StormStart = 52;
		private const int FinishStart = 172;
		private const int Total = 220;

		private const float Reach = 620f;

		// One cut every few ticks through the storm, each lasting a little longer.
		private const int CutGap = 3;
		private const int CutLife = 15;

		private const float StormDamage = 0.55f;
		private const float FinishDamage = 6f;

		// How much of their own motion held enemies keep.
		private const float TimeGrip = 0.05f;
		private const float BossGrip = 0.35f;

		public override string Texture => "ExtendedMovset/Content/Items/AstralBlade";

		protected override int Duration => Total;

		private bool Gathering => Age < StormStart;

		private bool Finishing => Age >= FinishStart;

		private float FinishProgress => MathHelper.Clamp((Age - FinishStart) / (float)(Total - FinishStart), 0f, 1f);

		public override void SetDefaults()
		{
			base.SetDefaults();
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.DamageType = DamageClass.Melee;
			Projectile.localNPCHitCooldown = 12;
			Projectile.friendly = false;
		}

		protected override void Step(Player player)
		{
			Projectile.Center = player.MountedCenter;

			if (Projectile.owner == Main.myPlayer)
			{
				Moves.Levitate(Gathering ? -0.6f : 0f);
			}

			Moves.Lean(0.12f * player.direction);
			PoseArm(player, Finishing ? FinishAngle(player) : MathHelper.PiOver2 * 0.35f * player.direction);

			Hold();
			Grade();

			if (Age == 0)
			{
				SoundEngine.PlaySound(SoundID.Item117, player.Center);
			}

			if (Age == StormStart)
			{
				Projectile.friendly = true;
				SoundEngine.PlaySound(SoundID.Item122, player.Center);
			}

			if (Age == FinishStart)
			{
				Unleash(player);
			}
		}

		// Everything in reach is held where it stands while the cuts go through it.
		private void Hold()
		{
			if (Finishing)
			{
				return;
			}

			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC npc = Main.npc[i];

				if (!npc.active || npc.friendly || npc.dontTakeDamage)
				{
					continue;
				}

				if (Vector2.DistanceSquared(npc.Center, Projectile.Center) > Reach * Reach)
				{
					continue;
				}

				npc.velocity *= npc.boss ? BossGrip : TimeGrip;
			}
		}

		// The screen itself: dimmed and pulled inward while time is held, then washed white
		// as the blow lands.
		private void Grade()
		{
			DistortionSystem.KeepWarm();

			if (Finishing)
			{
				float flash = 1f - FinishProgress;
				DistortionSystem.SetBrightness(flash * flash * 0.85f);
				DistortionSystem.SetInvert(flash > 0.8f ? 0.3f : 0f);
				DistortionSystem.Add(Projectile.Center, Reach, 22f * flash, DistortionKind.Shockwave, FinishProgress, AstralPalette.Core, 0.3f);
				return;
			}

			// Pinch takes its strength as a fraction of the offset, and its progress as the
			// core it leaves alone, which keeps the caster from being squeezed with the rest.
			float gathered = MathHelper.Clamp(Age / (float)StormStart, 0f, 1f);
			DistortionSystem.SetBrightness(-0.35f * gathered);
			DistortionSystem.Add(Projectile.Center, Reach * 0.8f, 0.9f * gathered, DistortionKind.Pinch, 0.12f, AstralPalette.Aura, 0.15f);
		}

		private void Unleash(Player player)
		{
			SoundEngine.PlaySound(SoundID.Item60, player.Center);
			DistortionSystem.AddPulse(player.Center, Reach * 1.2f, 34f, 30, AstralPalette.Core, 0.4f);

			if (Projectile.owner != Main.myPlayer)
			{
				return;
			}

			// Every timer is wiped so the last blow lands on everything the storm ground down.
			Array.Clear(Projectile.localNPCImmunity);
			Projectile.localNPCHitCooldown = Total - FinishStart;

			Vector2 aim = (Main.MouseWorld - player.MountedCenter).SafeNormalize(new Vector2(player.direction, 0f));

			for (int i = 0; i < 6; i++)
			{
				Vector2 velocity = aim.RotatedBy(MathHelper.Lerp(-0.9f, 0.9f, i / 5f)) * 22f;
				Projectile.NewProjectile(Projectile.GetSource_FromThis(), player.MountedCenter + velocity, velocity, ModContent.ProjectileType<AstralSlash>(), (int)(Projectile.damage * 0.8f), Projectile.knockBack, Projectile.owner, 1.9f);
			}
		}

		private float FinishAngle(Player player)
		{
			return MathHelper.Lerp(-2.2f, 1f, FinishProgress) * player.direction;
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			if (Gathering)
			{
				return false;
			}

			float radius = Finishing ? Reach : Reach * 0.85f;
			Vector2 closest = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());

			return Vector2.DistanceSquared(closest, Projectile.Center) <= radius * radius;
		}

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			modifiers.SourceDamage *= Finishing ? FinishDamage : StormDamage;

			if (!Finishing)
			{
				modifiers.Knockback *= 0f;
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Player player = Owner;
			Vector2 center = player.MountedCenter - Main.screenPosition;

			DrawCircle(center);
			DrawStorm(center);

			if (Finishing)
			{
				DrawFinish(center);
			}

			DrawBlade(player, center);

			return false;
		}

		private void DrawCircle(Vector2 center)
		{
			float gathered = MathHelper.Clamp(Age / (float)StormStart, 0f, 1f);
			float fade = Finishing ? 1f - FinishProgress : gathered;
			float radius = MathHelper.Lerp(40f, 190f, gathered);

			MagicCircle.Draw(center, radius, AstralPalette.Edge, AstralPalette.Aura, AstralPalette.Trim, Age * 0.035f, fade * 0.85f, 8);
		}

		// Cuts crossing the whole area, each at a place and an angle fixed by this cast, so
		// every machine sees the same storm.
		private void DrawStorm(Vector2 center)
		{
			if (Gathering)
			{
				return;
			}

			int newest = (Math.Min(Age, FinishStart) - StormStart) / CutGap;

			for (int i = Math.Max(0, newest - CutLife / CutGap); i <= newest; i++)
			{
				int age = Age - StormStart - i * CutGap;

				if (age < 0 || age >= CutLife)
				{
					continue;
				}

				float angle = Noise(i, 0) * MathHelper.TwoPi;
				Vector2 at = center + new Vector2(Noise(i, 1) - 0.5f, Noise(i, 2) - 0.5f) * Reach * 1.5f;
				float length = Reach * (0.5f + Noise(i, 3) * 0.7f);

				SlashArt.DrawCut(at, angle, length, 10f + Noise(i, 4) * 8f, 1f - age / (float)CutLife);
			}
		}

		private void DrawFinish(Vector2 center)
		{
			float fade = 1f - FinishProgress;

			// One cut the size of the whole field, and the burst that follows it.
			SlashArt.DrawCut(center, MathHelper.PiOver4, Reach * 3f, 42f * fade, fade);
			SlashArt.DrawCut(center, -MathHelper.PiOver4, Reach * 3f, 42f * fade, fade);
			ProceduralFx.DrawBlast(center, Reach * 0.9f, FinishProgress, AstralPalette.Hot, AstralPalette.Aura, AstralPalette.Core, 8);
		}

		private void DrawBlade(Player player, Vector2 center)
		{
			Texture2D blade = TextureAssets.Projectile[Type].Value;
			int direction = player.direction;
			SpriteEffects effects = direction == 1 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
			Vector2 origin = direction == 1 ? new Vector2(0f, blade.Height) : new Vector2(blade.Width, blade.Height);
			float held = Finishing ? FinishAngle(player) : MathHelper.PiOver2 * 0.35f * direction;
			float rotation = held + (direction == 1 ? MathHelper.PiOver4 : MathHelper.PiOver4 * 3f);
			Vector2 hilt = center + held.ToRotationVector2() * 14f;

			CosmicWeapon.Draw(blade, hilt, rotation, origin, 1.2f, effects);
		}

		private float Noise(int index, int channel)
		{
			unchecked
			{
				int hash = Projectile.identity * 73856093 ^ index * 19349663 ^ channel * 83492791;
				return ((hash & 0x7fffffff) % 1000) / 999f;
			}
		}
	}
}
