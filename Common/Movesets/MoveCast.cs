using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ExtendedMovset.Common.Movesets
{
	// The small jobs every move does: aiming at the cursor and spawning its projectile
	// with the weapon's own damage behind it.
	public static class MoveCast
	{
		// From the player's shoulders to the cursor, always a unit vector.
		public static Vector2 Aim(Player player)
		{
			Vector2 aim = Main.MouseWorld - player.MountedCenter;
			return aim == Vector2.Zero ? new Vector2(player.direction, 0f) : Vector2.Normalize(aim);
		}

		// Turns the player toward the cursor, as swinging at something should.
		public static void FaceCursor(Player player)
		{
			player.direction = Main.MouseWorld.X >= player.MountedCenter.X ? 1 : -1;
		}

		public static int Spawn<T>(Player player, Item item, Vector2 position, Vector2 velocity, float ai0 = 0f, float ai1 = 0f, float damageScale = 1f, float knockbackScale = 1f) where T : ModProjectile
		{
			int damage = (int)(player.GetWeaponDamage(item) * damageScale);
			float knockback = item.knockBack * knockbackScale;

			return Projectile.NewProjectile(player.GetSource_ItemUse(item), position, velocity, ModContent.ProjectileType<T>(), damage, knockback, player.whoAmI, ai0, ai1);
		}
	}
}
