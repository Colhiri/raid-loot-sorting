using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;
using TransferController = EFT.UI.ScavengerInventoryScreen.ScavengerInventoryScreenController;

namespace RaidLootSorting;

internal readonly struct SortingContext
{
    private static readonly AccessTools.FieldRef<ItemUiContext, InventoryController> ContextController =
        AccessTools.FieldRefAccess<ItemUiContext, InventoryController>("_inventoryController");

    private static readonly AccessTools.FieldRef<ScavengerInventoryScreen, TransferController> ScreenController =
        AccessTools.FieldRefAccess<ScavengerInventoryScreen, TransferController>("ScreenController");

    internal readonly BackEndInventoryController Player;
    internal readonly Stash Stash;
    internal readonly InventoryEquipment Equipment;
    internal readonly bool IsScav;

    private SortingContext(BackEndInventoryController player, Stash stash, BackEndInventoryController source)
    {
        Player = player;
        Stash = stash;
        Equipment = source.Inventory.Equipment;
        IsScav = source != player;
    }

    internal static bool TryGet(ItemUiContext? context, out SortingContext sorting)
    {
        sorting = default;
        if (context == null || ContextController(context) is not BackEndInventoryController player
            || player.Inventory?.Stash is not { } stash)
        {
            return false;
        }

        if (context.ContextType == EItemUiContextType.InventoryScreen && !RaidLootPlugin.InRaid())
        {
            sorting = new SortingContext(player, stash, player);
            return true;
        }

        if (context.ContextType != EItemUiContextType.ScavengerInventoryScreen)
        {
            return false;
        }

        // The transfer screen configures ItemUiContext with the PMC, but shows the Scav on the left.
        var screen = Singleton<CommonUI>.Instance?.ScavengerInventoryScreen;
        if (screen == null || !screen.isActiveAndEnabled || ScreenController(screen) is not { } transfer
            || transfer.MainController != player || transfer.PlayerStash != stash
            || transfer.ScavController == player || transfer.ScavController?.Side != EPlayerSide.Savage)
        {
            return false;
        }

        sorting = new SortingContext(player, stash, transfer.ScavController);
        return true;
    }

    internal bool IsCurrent() => TryGet(ItemUiContext.Instance, out var current)
        && current.Player == Player && current.Stash == Stash && current.Equipment == Equipment
        && current.IsScav == IsScav;
}
