using ExtendedMovset.Common.Movesets;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ExtendedMovset.Content.Projectiles
{
	// An attack that runs on the player: it holds the moveset while it plays, so nothing
	// else can start over it, and it ends by itself once its own time is up. Everything a
	// move needs to know is its age against its duration.
	public abstract class HeldMove : ModProjectile
	{
		protected Player Owner => Main.player[Projectile.owner];

		protected MovesetPlayer Moves => Owner.GetModPlayer<MovesetPlayer>();

		// Ticks since the move began. Kept locally: the spawn is what travels between
		// machines, and every one of them runs the same clock from there.
		protected int Age => (int)Projectile.localAI[0];

		protected abstract int Duration { get; }

		protected float Progress => MathHelper.Clamp(Age / (float)Duration, 0f, 1f);

		// The slot that started the move, so it can ask whether the button is still held.
		protected int Slot => (int)Projectile.ai[1];

		protected bool StillHeld => Owner.whoAmI == Main.myPlayer && Moves.HoldingSlot(Slot);

		public override void SetDefaults()
		{
			Projectile.friendly = true;
			Projectile.penetrate = -1;
			Projectile.tileCollide = false;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = -1;
			Projectile.timeLeft = 3600;
			Projectile.netImportant = true;
		}

		public override void AI()
		{
			Player player = Owner;

			if (!player.active || player.dead)
			{
				Projectile.Kill();
				return;
			}

			Moves.Occupy();
			player.heldProj = Projectile.whoAmI;

			Step(player);

			Projectile.localAI[0]++;

			if (Age >= Duration)
			{
				Projectile.Kill();
			}
		}

		protected abstract void Step(Player player);

		// Points the front arm along an angle in world space.
		protected static void PoseArm(Player player, float angle)
		{
			player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, angle - MathHelper.PiOver2);
		}
	}
}
