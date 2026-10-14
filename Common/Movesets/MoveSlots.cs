namespace ExtendedMovset.Common.Movesets
{
	// Where a weapon's attacks sit: three mouse buttons under four stances (no modifier,
	// Shift, Ctrl, Alt), so one weapon carries twelve of them. A slot is the pair packed
	// into a single index, and every moveset is an array in that order:
	//   0-2   left, middle, right
	//   3-5   Shift + left, middle, right
	//   6-8   Ctrl  + left, middle, right
	//   9-11  Alt   + left, middle, right
	public static class MoveSlots
	{
		public const int Buttons = 3;
		public const int Stances = 4;
		public const int Count = Buttons * Stances;

		public const int Left = 0;
		public const int Middle = 1;
		public const int Right = 2;

		public const int None = 0;
		public const int Shift = 1;
		public const int Ctrl = 2;
		public const int Alt = 3;

		public static int Of(int stance, int button) => stance * Buttons + button;

		public static int ButtonOf(int slot) => slot % Buttons;

		public static int StanceOf(int slot) => slot / Buttons;

		// "Shift + Right Click", for tooltips.
		public static string Label(int slot)
		{
			string button = ButtonOf(slot) switch
			{
				Left => "Left Click",
				Middle => "Middle Click",
				_ => "Right Click",
			};

			return StanceOf(slot) switch
			{
				Shift => "Shift + " + button,
				Ctrl => "Ctrl + " + button,
				Alt => "Alt + " + button,
				_ => button,
			};
		}
	}
}
