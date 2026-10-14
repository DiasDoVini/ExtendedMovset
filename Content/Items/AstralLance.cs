using ExtendedMovset.Common;
using ExtendedMovset.Common.Movesets;
using ExtendedMovset.Content.Projectiles;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ExtendedMovset.Content.Items
{
	// Gungnir recast in the night sky. It keeps the spear's reach up close, and throws
	// itself: a leap, a breath held in mid-air, and the shaft hurled at the cursor trailing
	// a beam of sky, going off against everything it passes.
	public class AstralLance : MovesetItem
	{
		protected override Move[] BuildMoves() => new Move[]
		{
			new Move("LanceThrust", 20, Thrust, repeats: true),
			null,
			new Move("ForcefulThrow", 180, Throw),
			null,
			null,
			null,
			null,
			null,
			null,
			null,
			null,
			null,
		};

		public override void SetDefaults()
		{
			Item.width = 54;
			Item.height = 54;
			Item.damage = 96;
			Item.knockBack = 6.5f;
			Item.crit = 8;
			Item.DamageType = DamageClass.Melee;
			Item.useTime = 20;
			Item.useAnimation = 20;
			Item.useStyle = ItemUseStyleID.Thrust;
			Item.noMelee = true;
			Item.noUseGraphic = true;
			Item.autoReuse = true;
			Item.value = Item.sellPrice(gold: 25);
			Item.rare = ItemRarityID.Purple;
			Item.UseSound = SoundID.Item1;
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.Gungnir)
				.AddIngredient(ItemID.LunarBar, 18)
				.AddIngredient(ItemID.FragmentSolar, 12)
				.AddIngredient(ItemID.FragmentStardust, 12)
				.AddTile(TileID.LunarCraftingStation)
				.Register();

			DebugRecipes.Add(this);
		}

		private static void Thrust(MovesetPlayer moves, Player player, Item item, int slot, bool pressed)
		{
			MoveCast.FaceCursor(player);
			SoundEngine.PlaySound(SoundID.Item1, player.Center);
			MoveCast.Spawn<AstralLanceThrust>(player, item, player.MountedCenter, MoveCast.Aim(player), 0f, slot);
		}

		private static void Throw(MovesetPlayer moves, Player player, Item item, int slot, bool pressed)
		{
			MoveCast.FaceCursor(player);
			moves.Occupy(6);
			MoveCast.Spawn<AstralLanceCharge>(player, item, player.MountedCenter, MoveCast.Aim(player), 0f, slot);
		}
	}
}
