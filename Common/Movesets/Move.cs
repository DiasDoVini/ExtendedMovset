using Terraria;

namespace ExtendedMovset.Common.Movesets
{
	// Starts one attack. pressed is false when the move is repeating under a held button,
	// so a move can tell a fresh click from an autoswing.
	public delegate void MoveAction(MovesetPlayer moves, Player player, Item item, int slot, bool pressed);

	// One entry of a weapon's moveset: what it is called, how long before it can be used
	// again, and what it does.
	public sealed class Move
	{
		// Suffix of the localization key under Mods.ExtendedMovset.Moves.
		public readonly string Key;

		public readonly int Cooldown;

		// Holding the button keeps the move going once the cooldown is up, instead of
		// needing a new click. Combos and basic swings want this; ultimates do not.
		public readonly bool Repeats;

		public readonly MoveAction Action;

		public Move(string key, int cooldown, MoveAction action, bool repeats = false)
		{
			Key = key;
			Cooldown = cooldown;
			Action = action;
			Repeats = repeats;
		}
	}
}
