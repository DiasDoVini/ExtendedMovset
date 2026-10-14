using ExtendedMovset.Common;
using ExtendedMovset.Common.Movesets;
using ExtendedMovset.Content.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ExtendedMovset.Content.Items
{
	// A katana quenched in the night sky. Its moveset is the one its wielder is remembered
	// for: a three-blow combo that throws a cut at the cursor with every blow, a dash that
	// crosses the screen, the rift that opens where the cursor points, and the blow that
	// takes hold of the moment itself.
	public class AstralBlade : MovesetItem
	{
		// How long the combo stays open between blows before it drops back to the first.
		private const int ComboWindow = 45;

		protected override Move[] BuildMoves() => new Move[]
		{
			new Move("AstralCombo", 15, Combo, repeats: true),
			new Move("GravitonPull", 150, Pull),
			new Move("JudgmentCut", 90, Judgment),
			new Move("RapidSlash", 110, Rapid),
			new Move("GravitonPush", 150, PushAway),
			null,
			null,
			null,
			null,
			null,
			new Move("JudgmentCutEnd", 2400, JudgmentEnd),
			null,
		};

		public override void SetDefaults()
		{
			Item.width = 50;
			Item.height = 50;
			Item.damage = 78;
			Item.knockBack = 5.5f;
			Item.crit = 10;
			Item.DamageType = DamageClass.Melee;
			Item.useTime = 15;
			Item.useAnimation = 15;
			Item.useStyle = ItemUseStyleID.Swing;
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
				.AddIngredient(ItemID.Katana)
				.AddIngredient(ItemID.LunarBar, 18)
				.AddIngredient(ItemID.FragmentNebula, 12)
				.AddIngredient(ItemID.FragmentStardust, 12)
				.AddTile(TileID.LunarCraftingStation)
				.Register();

			DebugRecipes.Add(this);
		}

		// The combo: an overhead cut, the rising cut back through it, then a thrust, each
		// throwing its own cut down the line to the cursor.
		private static void Combo(MovesetPlayer moves, Player player, Item item, int slot, bool pressed)
		{
			MoveCast.FaceCursor(player);
			int step = moves.AdvanceCombo(AstralBladeSwing.Steps, ComboWindow);

			SoundEngine.PlaySound(step == 2 ? SoundID.Item71 : SoundID.Item1, player.Center);
			MoveCast.Spawn<AstralBladeSwing>(player, item, player.MountedCenter, MoveCast.Aim(player), step, slot);
		}

		private static void Rapid(MovesetPlayer moves, Player player, Item item, int slot, bool pressed)
		{
			MoveCast.FaceCursor(player);
			moves.Occupy(6);
			MoveCast.Spawn<RapidSlash>(player, item, player.MountedCenter, MoveCast.Aim(player), 0f, slot, 1.6f);
		}

		private static void Judgment(MovesetPlayer moves, Player player, Item item, int slot, bool pressed)
		{
			MoveCast.FaceCursor(player);
			moves.Occupy(14);
			MoveCast.Spawn<JudgmentCut>(player, item, Main.MouseWorld, Vector2.Zero, 1f, slot, 0.8f);
		}

		// The same wave either way round: driven down it hauls everything in, thrown up it
		// hurls it off.
		private static void Pull(MovesetPlayer moves, Player player, Item item, int slot, bool pressed)
		{
			Wave(moves, player, item, slot, GravitonWave.Pull);
		}

		private static void PushAway(MovesetPlayer moves, Player player, Item item, int slot, bool pressed)
		{
			Wave(moves, player, item, slot, GravitonWave.Push);
		}

		private static void Wave(MovesetPlayer moves, Player player, Item item, int slot, float direction)
		{
			MoveCast.FaceCursor(player);
			moves.Occupy(6);
			MoveCast.Spawn<GravitonWave>(player, item, player.MountedCenter, Vector2.Zero, direction, slot, 0.7f);
		}

		private static void JudgmentEnd(MovesetPlayer moves, Player player, Item item, int slot, bool pressed)
		{
			MoveCast.FaceCursor(player);
			moves.Occupy(6);
			MoveCast.Spawn<JudgmentCutEnd>(player, item, player.MountedCenter, Vector2.Zero, 0f, slot, 0.9f);
		}
	}
}
