using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.Capstones;
using MegaCrit.Sts2.Core.Nodes.Screens.PauseMenu;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;

namespace QuickRestart.QuickRestartCode;

[HarmonyPatch(typeof(NPauseMenu), nameof(NPauseMenu.OnSubmenuOpened))]
internal static class Restarter
{
    private const string ButtonName = "QuickRestartButton";
    private static bool _isRestarting;

    private static void Postfix(NPauseMenu __instance)
    {
        var container = __instance.GetNodeOrNull<Control>("%ButtonContainer");
        var giveUp = container?.GetNodeOrNull<NPauseMenuButton>("GiveUp");
        var saveAndQuit = container?.GetNodeOrNull<NPauseMenuButton>("SaveAndQuit");
        if (container == null || giveUp == null || saveAndQuit == null)
        {
            return;
        }

        var button = container.GetNodeOrNull<NPauseMenuButton>(ButtonName);
        if (CanRestart() && giveUp.Visible && saveAndQuit.IsEnabled)
        {
            if (button == null)
            {
                // Connect only the restart handler on the duplicate.
                button = (NPauseMenuButton)giveUp.Duplicate(
                    (int)(Node.DuplicateFlags.Scripts | Node.DuplicateFlags.UseInstantiation));
                button.Name = ButtonName;
                var image = button.GetNode<TextureRect>("ButtonImage");
                if (image.Material is { } material)
                {
                    image.Material = (Material)material.Duplicate();
                }

                container.AddChild(button);
                container.MoveChild(button, giveUp.GetIndex());
                button.FocusNeighborLeft = button.GetPath();
                button.FocusNeighborRight = button.GetPath();
                button.Connect(NClickableControl.SignalName.Released,
                    Callable.From<NButton>(_ => TaskHelper.RunSafely(RestartRoomAsync(__instance, saveAndQuit))));
            }

            button.GetNode<MegaLabel>("Label").SetTextAutoSize(
                LocManager.Instance.Language == "zhs" ? "重启房间" : "Restart Room");
            button.Show();
            button.Enable();
        }
        else if (button != null)
        {
            button.Hide();
        }
        else
        {
            return;
        }

        var buttons = container.GetChildren().OfType<NPauseMenuButton>()
            .Where(item => item.Visible && item.IsEnabled).ToArray();
        for (int i = 0; i < buttons.Length; i++)
        {
            buttons[i].FocusNeighborTop = buttons[Math.Max(0, i - 1)].GetPath();
            buttons[i].FocusNeighborBottom = buttons[Math.Min(buttons.Length - 1, i + 1)].GetPath();
        }
    }

    private static bool CanRestart()
    {
        return !_isRestarting && RunManager.Instance is
            { IsInProgress: true, IsGameOver: false, NetService.Type: NetGameType.Singleplayer }
            && SaveManager.Instance.HasRunSave;
    }

    private static async Task RestartRoomAsync(NPauseMenu menu, NPauseMenuButton saveAndQuit)
    {
        if (!CanRestart() || !saveAndQuit.IsEnabled || NGame.Instance is not { } game || NRun.Instance is not { } run)
        {
            return;
        }

        _isRestarting = true;
        bool replacingRun = false;
        try
        {
            var saves = SaveManager.Instance;
            if (saves.CurrentRunSaveTask is { } pendingSave)
            {
                await pendingSave;
            }

            if (NRun.Instance != run || RunManager.Instance.IsGameOver ||
                !GodotObject.IsInstanceValid(menu) || !menu.IsVisibleInTree() || !saveAndQuit.IsEnabled)
            {
                return;
            }

            var result = saves.LoadRunSave();
            if (!result.Success || result.SaveData is not { } save)
            {
                MainFile.Logger.Warn($"Could not load the current room save ({result.Status}).");
                return;
            }

            var state = RunState.FromSerializable(save);
            NCapstoneContainer.Instance?.Close();
            run.GlobalUi.TopBar.Pause.ToggleAnimState();
            replacingRun = true;
            NRunMusicController.Instance?.StopMusic();
            RunManager.Instance.CleanUp();
            await RunManager.Instance.SetUpSavedSingleplayer(state, save);
            game.ReactionContainer.InitializeNetworking(new NetSingleplayerGameService());
            await game.LoadRun(state, save.PreFinishedRoom);
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Could not restart the room: {ex}");
            if (replacingRun)
            {
                await game.ReturnToMainMenuAfterRun();
            }
        }
        finally
        {
            _isRestarting = false;
        }
    }
}
