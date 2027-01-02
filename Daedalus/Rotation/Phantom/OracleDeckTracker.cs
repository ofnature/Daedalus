using System.Collections.Generic;

namespace Daedalus.Rotation.Phantom;

/// <summary>
/// The Oracle deck over one Predict window. Predict opens 4 cards and the game rotates the offered one; a card
/// that rotates away unplayed is gone.
/// </summary>
public sealed class OracleDeckTracker
{
    private readonly HashSet<uint> _remaining = [];
    private uint _currentCardActionId;

    public int RemainingCount => _remaining.Count;

    public void OnPredictDispatched()
    {
        _remaining.Clear();
        _remaining.Add(41637); // Phantom Judgment
        _remaining.Add(41638); // Cleansing
        _remaining.Add(41639); // Blessing
        _remaining.Add(41640); // Starfall
        _currentCardActionId = 0;
    }

    /// <summary>Call each frame with the offered card's action id, 0 for none.</summary>
    public void Update(uint activeCardActionId)
    {
        if (_currentCardActionId != 0 && activeCardActionId != _currentCardActionId)
            _remaining.Remove(_currentCardActionId);

        _currentCardActionId = activeCardActionId;
    }

    public bool IsLastCard(uint cardActionId)
        => _remaining.Count <= 1 && (_remaining.Count == 0 || _remaining.Contains(cardActionId));
}
