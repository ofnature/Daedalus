namespace Daedalus.Rotation.PrometheusCore.Helpers;

/// <summary>RSR's 14-step Automaton Queen battery sequence (last summon battery, battery to summon at), for trial/raid.</summary>
public sealed class PrometheusQueenTracker
{
    private static readonly (byte From, byte To)[] StepPairs =
    [
        (0, 60),
        (60, 90),
        (90, 100),
        (100, 50),
        (50, 60),
        (60, 100),
        (100, 50),
        (50, 70),
        (70, 100),
        (100, 50),
        (50, 80),
        (80, 100),
        (100, 50),
        (50, 60),
    ];

    private int _currentStep;
    private bool _wasQueenActive;

    public int CurrentStep => _currentStep;

    public void Reset(bool isQueenActive = false)
    {
        _currentStep = 0;
        _wasQueenActive = isQueenActive;
    }

    /// <summary>
    /// Advances once per summon, on the frame the Queen appears. LastQueenBattery keeps its value between pulls and
    /// can repeat, so a change in it is not a summon.
    /// </summary>
    public void OnFrame(bool isQueenActive)
    {
        if (isQueenActive && !_wasQueenActive && _currentStep < StepPairs.Length)
            _currentStep++;
        _wasQueenActive = isQueenActive;
    }

    public bool MatchesCurrentStep(int lastQueenBattery, int battery)
    {
        if (_currentStep >= StepPairs.Length)
            return false;

        var (from, to) = StepPairs[_currentStep];
        return lastQueenBattery == from && battery == to;
    }
}
