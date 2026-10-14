using Terraria.ID;
using Terraria.ModLoader;

namespace ExtendedMovset.Common
{
	// Temporary, for while the moves are being tuned: every weapon in the mod also gets a
	// recipe that costs one dirt block and needs no crafting station, so it can be had in
	// any world without hunting down its real ingredients.
	//
	// Turn Enabled off before the mod is played for real, or delete this file along with
	// the DebugRecipes.Add calls in Content/Items.
	public static class DebugRecipes
	{
		// Not a const, so switching it off does not turn the guard below into dead code the
		// compiler warns about.
		public static readonly bool Enabled = true;

		public static void Add(ModItem item)
		{
			if (!Enabled)
			{
				return;
			}

			item.CreateRecipe().AddIngredient(ItemID.DirtBlock).Register();
		}
	}
}
