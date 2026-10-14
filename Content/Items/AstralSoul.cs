using ExtendedMovset.Common;
using ExtendedMovset.Common.Movesets;
using ExtendedMovset.Content.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ExtendedMovset.Content.Items
{
	// The Phantasm strung with the night sky. Its arrows come out as slivers of it, and the
	// bow itself can be drawn on the sky instead: the caster lifts off the ground, tips
	// forward and lets out either a beam or a seed that opens into a hole where it lands.
	public class AstralSoul : MovesetItem
	{
		private const int ArrowsPerShot = 2;
		private const float Spread = 4f;

		// The plain shot is left to the game, so arrows and ammo behave as they should.
		public override int VanillaSlot => MoveSlots.Of(MoveSlots.None, MoveSlots.Left);

		protected override Move[] BuildMoves() => new Move[]
		{
			null,
			new Move("ArrowRain", 330, Rain),
			new Move("AstralBeam", 150, Beam),
			null,
			null,
			new Move("Singularity", 300, Singularity),
			null,
			null,
			null,
			null,
			null,
			null,
		};

		public override void SetDefaults()
		{
			Item.width = 30;
			Item.height = 62;
			Item.damage = 62;
			Item.knockBack = 2.5f;
			Item.crit = 12;
			Item.DamageType = DamageClass.Ranged;
			Item.useTime = 11;
			Item.useAnimation = 11;
			Item.useStyle = ItemUseStyleID.Shoot;
			Item.autoReuse = true;
			Item.noMelee = true;
			Item.useAmmo = AmmoID.Arrow;
			Item.shoot = ProjectileID.WoodenArrowFriendly;
			Item.shootSpeed = 13f;
			Item.value = Item.sellPrice(gold: 25);
			Item.rare = ItemRarityID.Purple;
			Item.UseSound = SoundID.Item5;
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.Phantasm)
				.AddIngredient(ItemID.LunarBar, 18)
				.AddIngredient(ItemID.FragmentNebula, 12)
				.AddIngredient(ItemID.FragmentVortex, 12)
				.AddTile(TileID.LunarCraftingStation)
				.Register();

			DebugRecipes.Add(this);
		}

		// Whatever ammo is loaded, what leaves the bow is the sky.
		public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
		{
			for (int i = 0; i < ArrowsPerShot; i++)
			{
				Vector2 spread = velocity.RotatedByRandom(MathHelper.ToRadians(Spread)) * Main.rand.NextFloat(0.94f, 1.08f);
				Projectile.NewProjectile(source, position, spread, ModContent.ProjectileType<AstralArrow>(), damage, knockback, player.whoAmI);
			}

			return false;
		}

		private static void Beam(MovesetPlayer moves, Player player, Item item, int slot, bool pressed)
		{
			MoveCast.FaceCursor(player);
			moves.Occupy(6);
			MoveCast.Spawn<AstralBeam>(player, item, player.MountedCenter, MoveCast.Aim(player), 0f, slot, 0.5f);
		}

		// The spot under the cursor rides in the velocity, for the rain to fall on when
		// there is no enemy in range to open the second hole over.
		private static void Rain(MovesetPlayer moves, Player player, Item item, int slot, bool pressed)
		{
			MoveCast.FaceCursor(player);
			moves.Occupy(6);
			MoveCast.Spawn<ArrowRain>(player, item, player.MountedCenter, Main.MouseWorld - player.MountedCenter, 0f, slot, 1f);
		}

		private static void Singularity(MovesetPlayer moves, Player player, Item item, int slot, bool pressed)
		{
			MoveCast.FaceCursor(player);
			moves.Occupy(6);
			MoveCast.Spawn<AstralSingularity>(player, item, player.MountedCenter, MoveCast.Aim(player), 0f, slot, 1.1f);
		}
	}
}
