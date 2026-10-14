using System.Collections.Generic;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ExtendedMovset.Common.Movesets
{
	// A weapon whose attacks are chosen by the mouse button and the modifier held with it.
	// The moveset is an array of twelve slots (see MoveSlots); empty ones are left null and
	// simply do nothing. MovesetPlayer reads the input and calls the move.
	public abstract class MovesetItem : ModItem
	{
		private Move[] moves;

		public Move[] Moves => moves ??= Fill(BuildMoves());

		// The one slot the game's own item use still handles, for weapons that want a
		// normal attack underneath their moveset (a bow firing its ammo, say). Every other
		// slot is taken over by this mod, so the weapon never swings by itself. -1 takes
		// the whole weapon over.
		public virtual int VanillaSlot => -1;

		protected abstract Move[] BuildMoves();

		// A moveset may list only the slots it uses; the rest are empty.
		private static Move[] Fill(Move[] built)
		{
			if (built != null && built.Length == MoveSlots.Count)
			{
				return built;
			}

			Move[] full = new Move[MoveSlots.Count];

			for (int i = 0; built != null && i < built.Length && i < full.Length; i++)
			{
				full[i] = built[i];
			}

			return full;
		}

		// Vanilla use is allowed only on the slot the weapon kept for it, so a modifier or
		// another button never sets off the plain swing as well as the move, and never
		// while a move of this mod's own is already playing.
		public override bool CanUseItem(Player player)
		{
			if (VanillaSlot < 0 || player.GetModPlayer<MovesetPlayer>().Occupied)
			{
				return false;
			}

			return MoveSlots.Of(MovesetPlayer.CurrentStance(), MoveSlots.Left) == VanillaSlot;
		}

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			Move[] set = Moves;

			for (int slot = 0; slot < set.Length; slot++)
			{
				Move move = set[slot];

				if (move == null)
				{
					continue;
				}

				string name = Language.GetTextValue("Mods.ExtendedMovset.Moves." + move.Key + ".Name");
				tooltips.Add(new TooltipLine(Mod, "Move" + slot, MoveSlots.Label(slot) + " - " + name));
			}
		}
	}
}
