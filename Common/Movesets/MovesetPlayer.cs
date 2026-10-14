using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.ModLoader;

namespace ExtendedMovset.Common.Movesets
{
	// Reads the mouse and the modifier key each tick, picks the slot they name and starts
	// that move. It also carries the state the attacks need from the player: the stance
	// they hold him in, their cooldowns and where the combo stands.
	public class MovesetPlayer : ModPlayer
	{
		// Flags the attacks set again every tick they want them. Two ticks of life means
		// it does not matter whether projectiles are updated before or after players.
		private const int FlagLife = 2;

		private const float LeanEase = 0.25f;
		private const float HoverDrag = 0.85f;

		private readonly int[] cooldowns = new int[MoveSlots.Count];
		private readonly bool[] wasDown = new bool[MoveSlots.Buttons];
		private readonly int[] latched = new int[MoveSlots.Buttons];
		private readonly bool[] down = new bool[MoveSlots.Buttons];

		private int heldType;
		private int hintTimer;

		private int busyTicks;
		private int levitateTicks;
		private float levitateDrift;
		private int hoverTicks;
		private int hoverAge;
		private int hoverRise;
		private float hoverSpeed;
		private float hoverHeight;
		private bool hovering;
		private int leanTicks;
		private float leanTarget;
		private bool leaning;
		private int driveTicks;
		private Vector2 driveVelocity;

		private int comboStep;
		private int comboTimer;

		// Ctrl wins over Alt, and Alt over Shift, when several are held.
		public static int CurrentStance()
		{
			if (Main.keyState.IsKeyDown(Keys.LeftControl) || Main.keyState.IsKeyDown(Keys.RightControl))
			{
				return MoveSlots.Ctrl;
			}

			if (Main.keyState.IsKeyDown(Keys.LeftAlt) || Main.keyState.IsKeyDown(Keys.RightAlt))
			{
				return MoveSlots.Alt;
			}

			if (Main.keyState.IsKeyDown(Keys.LeftShift) || Main.keyState.IsKeyDown(Keys.RightShift))
			{
				return MoveSlots.Shift;
			}

			return MoveSlots.None;
		}

		// True while the button that started this slot is still down, for moves that charge
		// or channel for as long as they are held.
		public bool HoldingSlot(int slot)
		{
			int button = MoveSlots.ButtonOf(slot);
			return down[button] && latched[button] == slot;
		}

		// True while an attack is playing and has the moveset to itself.
		public bool Occupied => busyTicks > 0;

		// An attack holds the moveset while it plays, so nothing else can start over it.
		public void Occupy(int ticks = FlagLife)
		{
			busyTicks = Math.Max(busyTicks, ticks);
		}

		// Held off the ground, drifting at the given speed (negative rises).
		public void Levitate(float drift = 0f)
		{
			levitateTicks = FlagLife;
			levitateDrift = drift;
		}

		// A jump that hangs: the player is thrown upward for riseTicks and then held at the
		// height he reached until the attack lets go. age is the attack's own age, so it
		// knows how far into the leap it is.
		public void Hover(int age, int riseTicks, float riseSpeed)
		{
			hoverTicks = FlagLife;
			hoverAge = age;
			hoverRise = riseTicks;
			hoverSpeed = riseSpeed;
		}

		// Tips the whole body over, in radians; the attacks lean into their own direction.
		public void Lean(float rotation)
		{
			leanTicks = FlagLife;
			leanTarget = rotation;
		}

		// Moves the player under the attack's own control, for dashes.
		public void Drive(Vector2 velocity)
		{
			driveTicks = FlagLife;
			driveVelocity = velocity;
		}

		// The next step of a combo: it climbs while the blows keep coming and falls back to
		// the first one once the window has passed.
		public int AdvanceCombo(int steps, int window)
		{
			comboStep = comboTimer > 0 ? (comboStep + 1) % steps : 0;
			comboTimer = window;
			return comboStep;
		}

		public bool Ready(int slot) => cooldowns[slot] <= 0;

		public override void PreUpdateMovement()
		{
			if (driveTicks > 0)
			{
				Player.velocity = driveVelocity;
				Player.gravity = 0f;
				Player.maxFallSpeed = 30f;
				Player.fallStart = (int)(Player.position.Y / 16f);
				return;
			}

			if (hoverTicks > 0)
			{
				Leap();
				return;
			}

			if (levitateTicks > 0)
			{
				Player.velocity.X *= HoverDrag;
				Player.velocity.Y = levitateDrift;
				Player.gravity = 0f;
				Player.fallStart = (int)(Player.position.Y / 16f);
			}
		}

		// The leap itself: thrown up hard and slowing as it goes, then pinned to the height
		// it reached so the attack plays out at a standstill in mid-air.
		private void Leap()
		{
			Player.gravity = 0f;
			Player.velocity.X *= HoverDrag;
			Player.fallStart = (int)(Player.position.Y / 16f);

			if (hoverAge < hoverRise)
			{
				Player.velocity.Y = -hoverSpeed * (1f - hoverAge / (float)hoverRise);
				hovering = false;
				return;
			}

			if (!hovering)
			{
				hovering = true;
				hoverHeight = Player.position.Y;
			}

			Player.velocity.Y = 0f;
			Player.position.Y = hoverHeight;
		}

		public override void PostUpdate()
		{
			ApplyLean();
			CountDown();

			if (Player.whoAmI == Main.myPlayer)
			{
				ReadInput();
			}
		}

		// The body tips toward the lean while an attack asks for it and rights itself once
		// the attack lets go, so nothing is left standing crooked.
		private void ApplyLean()
		{
			if (leanTicks > 0)
			{
				Player.fullRotationOrigin = Player.Size / 2f;
				Player.fullRotation = MathHelper.Lerp(Player.fullRotation, leanTarget, LeanEase);
				leaning = true;
				return;
			}

			if (!leaning)
			{
				return;
			}

			Player.fullRotationOrigin = Player.Size / 2f;
			Player.fullRotation = MathHelper.Lerp(Player.fullRotation, 0f, LeanEase);

			if (Math.Abs(Player.fullRotation) < 0.01f)
			{
				Player.fullRotation = 0f;
				leaning = false;
			}
		}

		private void CountDown()
		{
			for (int i = 0; i < cooldowns.Length; i++)
			{
				if (cooldowns[i] > 0)
				{
					cooldowns[i]--;
				}
			}

			if (comboTimer > 0)
			{
				comboTimer--;
			}

			if (hintTimer > 0)
			{
				hintTimer--;
			}

			if (busyTicks > 0)
			{
				busyTicks--;
			}

			if (levitateTicks > 0)
			{
				levitateTicks--;
			}

			if (hoverTicks > 0 && --hoverTicks == 0)
			{
				// Let go of the height, so the next leap starts from wherever he is then.
				hovering = false;
			}

			if (leanTicks > 0)
			{
				leanTicks--;
			}

			if (driveTicks > 0)
			{
				driveTicks--;
			}
		}

		private void ReadInput()
		{
			Item held = Player.HeldItem;
			MovesetItem weapon = held?.ModItem as MovesetItem;

			if (weapon == null)
			{
				Forget();
				return;
			}

			// Cooldowns belong to the weapon in hand, not to the player.
			if (held.type != heldType)
			{
				Array.Clear(cooldowns, 0, cooldowns.Length);
				heldType = held.type;
				comboStep = 0;
				comboTimer = 0;
			}

			bool blocked = Player.dead || Main.playerInventory || Player.mouseInterface || Main.blockInput
				|| Main.drawingPlayerChat || Main.editSign || Main.editChest;

			down[MoveSlots.Left] = Player.controlUseItem && !blocked;
			down[MoveSlots.Middle] = Main.mouseMiddle && !blocked;
			down[MoveSlots.Right] = Player.controlUseTile && !blocked;

			int stance = CurrentStance();

			for (int button = 0; button < MoveSlots.Buttons; button++)
			{
				bool isDown = down[button];
				bool pressed = isDown && !wasDown[button];
				wasDown[button] = isDown;

				// The stance is caught on the click, so letting go of Shift halfway through
				// an attack does not turn it into a different one.
				if (pressed)
				{
					latched[button] = MoveSlots.Of(stance, button);
				}

				if (isDown)
				{
					Fire(weapon, held, latched[button], pressed);
				}
			}
		}

		private void Fire(MovesetItem weapon, Item held, int slot, bool pressed)
		{
			if (slot == weapon.VanillaSlot)
			{
				return;
			}

			Move move = weapon.Moves[slot];

			if (move == null || (!pressed && !move.Repeats))
			{
				return;
			}

			if (busyTicks > 0)
			{
				return;
			}

			if (!Ready(slot))
			{
				if (pressed)
				{
					Hint(slot);
				}

				return;
			}

			cooldowns[slot] = move.Cooldown;
			move.Action(this, Player, held, slot, pressed);
		}

		// How long is left, shown at most a few times a second so mashing does not bury the
		// screen in numbers.
		private void Hint(int slot)
		{
			if (hintTimer > 0)
			{
				return;
			}

			hintTimer = 20;
			CombatText.NewText(Player.getRect(), Color.Gray, (cooldowns[slot] / 60f + 0.1f).ToString("0.0") + "s");
		}

		private void Forget()
		{
			heldType = 0;

			for (int i = 0; i < MoveSlots.Buttons; i++)
			{
				down[i] = false;
				wasDown[i] = false;
			}
		}
	}
}
