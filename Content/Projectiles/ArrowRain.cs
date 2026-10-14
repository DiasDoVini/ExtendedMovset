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
	// Arrow Rain: the caster leaps, looses one shot straight up into a hole he tears in the
	// sky, and it comes back out of a second hole opened over the nearest enemy - as a
	// downpour. ai[0] holds that enemy, one past its index, so both holes follow it if it
	// runs; with nobody to find, the rain falls where the cursor was.
	public class ArrowRain : HeldMove
	{
		private const int Total = 130;

		private const int RiseTicks = 14;
		private const float RiseSpeed = 10f;

		// The shot that opens the way, and the beats the two holes open on.
		private const int LooseAt = 12;
		private const int EntryOpens = 7;
		private const int ExitOpens = 20;
		private const int RainStart = 26;
		private const int RainEnd = 108;
		private const int RainGap = 3;

		private const int FadeTicks = 14;

		private const float EntryHeight = 150f;
		private const float ExitHeight = 260f;
		private const float EntryRadius = 52f;
		private const float ExitRadius = 78f;

		private const float SearchRange = 1600f;
		private const float RainSpeed = 19f;
		private const float RainSpread = 0.22f;
		private const float RainScatter = 130f;
		private const float RainDamage = 0.7f;

		public override string Texture => "ExtendedMovset/Content/Items/AstralSoul";

		protected override int Duration => Total;

		// Where the caster stood when he leapt, so the spot the rain falls on does not
		// climb with him.
		private Vector2 anchor;

		// The enemy the rain is aimed at, or null when it falls on the chosen spot instead.
		private NPC Target
		{
			get
			{
				int stored = (int)Projectile.ai[0] - 1;

				if (stored < 0 || stored >= Main.maxNPCs)
				{
					return null;
				}

				NPC npc = Main.npc[stored];
				return npc.active && !npc.friendly ? npc : null;
			}
		}

		// Where the downpour lands: on the enemy, or on the spot the cursor picked at the
		// cast, which rides in the velocity the move was spawned with.
		private Vector2 RainPoint => Target?.Center ?? anchor + Projectile.velocity;

		private Vector2 Entry => Owner.MountedCenter - new Vector2(0f, EntryHeight);

		private Vector2 Exit => RainPoint - new Vector2(0f, ExitHeight);

		public override void SetDefaults()
		{
			base.SetDefaults();
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.DamageType = DamageClass.Ranged;
			Projectile.friendly = false;
		}

		protected override void Step(Player player)
		{
			Projectile.Center = player.MountedCenter;

			if (Age == 0)
			{
				anchor = player.MountedCenter;
			}

			if (Projectile.owner == Main.myPlayer)
			{
				Moves.Hover(Age, RiseTicks, RiseSpeed);
			}

			// Aiming up at his own hole until the shot is away, then down at the other one.
			PoseArm(player, Age < LooseAt + 6 ? -MathHelper.PiOver2 : (Exit - player.MountedCenter).ToRotation());

			if (Age == 0)
			{
				SoundEngine.PlaySound(SoundID.Item5, player.Center);
			}

			if (Age == EntryOpens)
			{
				SoundEngine.PlaySound(SoundID.Item122 with { Pitch = 0.4f }, Entry);
			}

			if (Age == LooseAt)
			{
				Loose(player);
			}

			if (Age == ExitOpens)
			{
				SoundEngine.PlaySound(SoundID.Item122, Exit);
			}

			Swallow();
			Rain();
		}

		// The one shot that goes up, and the search for whoever it comes down on.
		private void Loose(Player player)
		{
			SoundEngine.PlaySound(SoundID.Item5, player.Center);

			if (Projectile.owner != Main.myPlayer)
			{
				return;
			}

			Projectile.NewProjectile(Projectile.GetSource_FromThis(), player.MountedCenter, new Vector2(0f, -17f), ModContent.ProjectileType<AstralArrow>(), (int)(Projectile.damage * RainDamage), Projectile.knockBack, Projectile.owner);

			Projectile.ai[0] = Nearest(player) + 1;
			Projectile.netUpdate = true;
		}

		// The enemy closest to the caster, or -1 with none in range.
		private static int Nearest(Player player)
		{
			int found = -1;
			float best = SearchRange * SearchRange;

			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC npc = Main.npc[i];

				if (!npc.active || npc.friendly || npc.dontTakeDamage || npc.immortal)
				{
					continue;
				}

				float distance = Vector2.DistanceSquared(npc.Center, player.MountedCenter);

				if (distance >= best)
				{
					continue;
				}

				best = distance;
				found = i;
			}

			return found;
		}

		// The arrow that went up is taken by the hole rather than left to fly off.
		private void Swallow()
		{
			if (Age < EntryOpens || Projectile.owner != Main.myPlayer)
			{
				return;
			}

			int arrow = ModContent.ProjectileType<AstralArrow>();

			for (int i = 0; i < Main.maxProjectiles; i++)
			{
				Projectile other = Main.projectile[i];

				if (!other.active || other.type != arrow || other.owner != Projectile.owner || other.velocity.Y >= 0f)
				{
					continue;
				}

				if (Vector2.DistanceSquared(other.Center, Entry) < EntryRadius * EntryRadius)
				{
					other.Kill();
				}
			}
		}

		private void Rain()
		{
			if (Age < RainStart || Age > RainEnd || Age % RainGap != 0)
			{
				return;
			}

			Vector2 exit = Exit;
			PortalDust(exit);

			if (Projectile.owner != Main.myPlayer)
			{
				return;
			}

			Vector2 from = exit + new Vector2(Main.rand.NextFloat(-RainScatter, RainScatter), 0f);
			Vector2 velocity = (RainPoint - from).SafeNormalize(Vector2.UnitY).RotatedByRandom(RainSpread) * RainSpeed;

			Projectile.NewProjectile(Projectile.GetSource_FromThis(), from, velocity, ModContent.ProjectileType<AstralArrow>(), (int)(Projectile.damage * RainDamage), Projectile.knockBack, Projectile.owner);
		}

		private void PortalDust(Vector2 exit)
		{
			for (int i = 0; i < 2; i++)
			{
				Vector2 at = exit + new Vector2(Main.rand.NextFloat(-ExitRadius, ExitRadius), 0f);
				Dust dust = Dust.NewDustPerfect(at, AstralPalette.Dust(i), new Vector2(0f, Main.rand.NextFloat(2f, 6f)), 0, Color.White, Main.rand.NextFloat(1f, 1.6f));
				dust.noGravity = true;
			}
		}

		// Each hole opens over a few ticks and is pulled shut at the end of the move.
		private float Opening(int opensAt)
		{
			float opening = MathHelper.Clamp((Age - opensAt) / 8f, 0f, 1f);
			float closing = MathHelper.Clamp((Total - Age) / (float)FadeTicks, 0f, 1f);
			return opening * closing;
		}

		public override bool PreDraw(ref Color lightColor)
		{
			float spin = Age * 0.05f;

			PortalArt.Draw(Entry - Main.screenPosition, EntryRadius, spin, Opening(EntryOpens));
			PortalArt.Draw(Exit - Main.screenPosition, ExitRadius, -spin, Opening(ExitOpens));

			DrawBow();

			return false;
		}

		// The move owns the hands, so the bow is drawn here instead of by the game.
		private void DrawBow()
		{
			Player player = Owner;
			Texture2D bow = TextureAssets.Projectile[Type].Value;
			float angle = Age < LooseAt + 6 ? -MathHelper.PiOver2 : (Exit - player.MountedCenter).ToRotation();
			Vector2 grip = player.MountedCenter + angle.ToRotationVector2() * 12f - Main.screenPosition;

			CosmicWeapon.Draw(bow, grip, angle + MathHelper.PiOver2, bow.Size() / 2f, 1.1f, SpriteEffects.None);
		}
	}
}
