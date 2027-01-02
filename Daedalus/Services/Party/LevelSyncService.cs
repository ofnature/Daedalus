using System;

namespace Daedalus.Services.Party;

/// <summary>
/// Sends <c>/levelsync on</c> for the group's FATE sync. Always "on": the bare command toggles and would un-sync a toon.
/// </summary>
public sealed class LevelSyncService
{
    public const string Command = "/levelsync on";

    private readonly Func<string, bool> _send;
    private readonly Action<string>? _note;
    private bool _pending;

    /// <param name="send">False when the game was not ready and nothing was sent.</param>
    public LevelSyncService(Func<string, bool> send, Action<string>? note = null)
    {
        _send = send;
        _note = note;
    }

    /// <summary>Sent on the next frame.</summary>
    public void Request() => _pending = true;

    /// <summary>Framework thread, every frame.</summary>
    public void Update()
    {
        if (!_pending || !_send(Command))
            return;
        _pending = false;
        _note?.Invoke("Level sync: the group called for it, sent " + Command);
    }
}
