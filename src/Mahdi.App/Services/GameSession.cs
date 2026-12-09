using Mahdi.Engine;
using Mahdi.Engine.Commands;
using Mahdi.Engine.Content;
using Mahdi.Engine.Guidance;
using Mahdi.Engine.Model;
using Mahdi.Engine.Persistence;
using Microsoft.Extensions.Logging;

namespace Mahdi.App.Services;

/// <summary>
/// The single source of truth for the UI: holds the current game, executes commands, saves after
/// every change and notifies components when the state changes.
/// </summary>
public sealed partial class GameSession(GameStore store, ILogger<GameSession> logger)
{
    private Task? loading;
    private Task saving = Task.CompletedTask;

    public GameContent Content { get; } = ContentLoader.Default;

    public GuidanceBuilder Guidance { get; } = new(ContentLoader.Default);

    public Game? Game { get; private set; }

    public GameState? State => Game?.State;

    public bool IsLoaded { get; private set; }

    /// <summary>The message of the last rejected command, shown until the next successful one.</summary>
    public string? LastError { get; private set; }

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

    public void StartNew(DiceMode mode, int seed)
    {
        Game = new Game(Content, mode, seed);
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
            LogRestoreFailed(logger, ex);
            Game = null;
        }

        IsLoaded = true;
        Changed?.Invoke();
    }

    /// <summary>
    /// Takes a snapshot now and saves it after any earlier save has finished, so saves never complete
    /// out of order. Saving never throws; failures are logged.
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
        try
        {
            await store.SaveAsync(save);
        }
        catch (Exception ex)
        {
            LogSaveFailed(logger, ex);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not restore the saved game")]
    private static partial void LogRestoreFailed(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "Could not save the game")]
    private static partial void LogSaveFailed(ILogger logger, Exception exception);
}
