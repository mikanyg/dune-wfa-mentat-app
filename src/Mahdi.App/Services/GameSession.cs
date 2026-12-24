using System.Collections.Immutable;
using Mahdi.Engine;
using Mahdi.Engine.Commands;
using Mahdi.Engine.Content;
using Mahdi.Engine.Guidance;
using Mahdi.Engine.Model;
using Mahdi.Engine.Modules;
using Mahdi.Engine.Persistence;
using Microsoft.Extensions.Logging;

namespace Mahdi.App.Services;

/// <summary>
/// The single source of truth for the UI: holds the current game, executes commands, saves after
/// every change and notifies components when the state changes.
/// </summary>
public sealed class GameSession(GameStore store, ILogger<GameSession> logger)
{
    private Task? loading;
    private Task saving = Task.CompletedTask;
    private bool saveFailed;
    private bool saveWarningDismissed;

    public GameContent Content { get; } = ContentLoader.Default;

    public GuidanceBuilder Guidance { get; } = new(ContentLoader.Default);

    public Game? Game { get; private set; }

    public GameState? State => Game?.State;

    public bool IsLoaded { get; private set; }

    /// <summary>The message of the last rejected command, shown until the next successful one.</summary>
    public string? LastError { get; private set; }

    /// <summary>
    /// The latest change is not stored in the browser (storage full or blocked), so closing the app would lose it.
    /// Cleared by the next successful save; once dismissed it only returns if saving fails again after that.
    /// </summary>
    public bool ShowSaveWarning => saveFailed && !saveWarningDismissed;

    /// <summary>
    /// The player chose the regular Action because the Named Leader's special action of the pending Harkonnen turn
    /// is not possible. Not saved: it only decides what the War Table shows and whether a battle is a Surprise Attack.
    /// </summary>
    public bool UseRegularAction { get; private set; }

    public event Action? Changed;

    public void SetUseRegularAction(bool value)
    {
        if (UseRegularAction != value)
        {
            UseRegularAction = value;
            Changed?.Invoke();
        }
    }

    /// <summary>Restores the saved game once per app start.</summary>
    public Task EnsureLoadedAsync() => loading ??= LoadAsync();

    public void StartNew(DiceMode mode, int seed, ImmutableArray<ModuleId> modules)
    {
        Game = new Game(Content, mode, seed, modules);
        LastError = null;
        UseRegularAction = false;
        Persist();
        Changed?.Invoke();
    }

    public bool Execute(GameCommand command)
    {
        if (Game is null)
        {
            return false;
        }

        var ok = Game.TryExecute(command, out var error);
        LastError = error;
        if (ok)
        {
            Persist();
        }

        Changed?.Invoke();
        return ok;
    }

    public void Undo()
    {
        if (Game is { CanUndo: true })
        {
            Game.Undo();
            LastError = null;
            Persist();
            Changed?.Invoke();
        }
    }

    public void DismissError()
    {
        LastError = null;
        Changed?.Invoke();
    }

    public void DismissSaveWarning()
    {
        saveWarningDismissed = true;
        Changed?.Invoke();
    }

    private async Task LoadAsync()
    {
        try
        {
            if (Game is null && await store.LoadAsync() is { } save)
            {
                Game = Game.FromSave(Content, save);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // A save that no longer replays (for example after a rules fix) must not block the app.
            logger.LogWarning(ex, "Could not restore the saved game");
            Game = null;
        }

        IsLoaded = true;
        Changed?.Invoke();
    }

    /// <summary>
    /// Takes a snapshot now and saves it after any earlier save has finished, so saves never complete
    /// out of order. Saving never throws; failures are logged and shown to the player.
    /// </summary>
    private void Persist()
    {
        if (Game is not null)
        {
            saving = SaveAfterAsync(saving, Game.ToSave());
        }
    }

    private async Task SaveAfterAsync(Task previous, SaveData save)
    {
        await previous;
        var saved = false;
        try
        {
            saved = await store.SaveAsync(save);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not save the game");
        }

        SetSaveResult(saved);
    }

    private void SetSaveResult(bool saved)
    {
        if (saveFailed == !saved)
        {
            return;
        }

        saveFailed = !saved;
        saveWarningDismissed = false;
        Changed?.Invoke();
    }
}
