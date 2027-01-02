using System;
using Daedalus.Config;

namespace Daedalus.Services.Training;

public sealed class DecisionBuilder
{
    private readonly ITrainingService? _service;
    private uint _actionId;
    private string _actionName = string.Empty;
    private string _category = string.Empty;
    private string? _targetName;
    private string _shortReason = string.Empty;
    private string _detailedReason = string.Empty;
    private string[] _factors = Array.Empty<string>();
    private string[] _alternatives = Array.Empty<string>();
    private string _tip = string.Empty;
    private string _conceptId = string.Empty;
    private ExplanationPriority _priority = ExplanationPriority.Normal;
    private DecisionContext? _context;

    public DecisionBuilder(ITrainingService? service)
    {
        _service = service;
    }

    public DecisionBuilder Action(uint id, string name)
    {
        _actionId = id;
        _actionName = name;
        return this;
    }

    /// <summary>Use the <see cref="DecisionCategory"/> constants.</summary>
    public DecisionBuilder Category(string category)
    {
        _category = category;
        return this;
    }

    public DecisionBuilder Target(string? name)
    {
        _targetName = name;
        return this;
    }

    public DecisionBuilder Reason(string shortReason, string detailedReason)
    {
        _shortReason = shortReason;
        _detailedReason = detailedReason;
        return this;
    }

    public DecisionBuilder Factors(params string[] factors)
    {
        _factors = factors;
        return this;
    }

    public DecisionBuilder Alternatives(params string[] alternatives)
    {
        _alternatives = alternatives;
        return this;
    }

    public DecisionBuilder Tip(string tip)
    {
        _tip = tip;
        return this;
    }

    public DecisionBuilder Concept(string conceptId)
    {
        _conceptId = conceptId;
        return this;
    }

    public DecisionBuilder Priority(ExplanationPriority priority)
    {
        _priority = priority;
        return this;
    }

    public DecisionBuilder Context(DecisionContext context)
    {
        _context = context;
        return this;
    }

    internal DecisionBuilder MergeContext(Func<DecisionContext?, DecisionContext> merger)
    {
        _context = merger(_context);
        return this;
    }

    public void Record()
    {
        if (_service?.IsTrainingEnabled != true)
            return;

        _service.RecordDecision(new ActionExplanation
        {
            Timestamp = DateTime.Now,
            ActionId = _actionId,
            ActionName = _actionName,
            Category = _category,
            TargetName = _targetName,
            ShortReason = _shortReason,
            DetailedReason = _detailedReason,
            Factors = _factors,
            Alternatives = _alternatives,
            Tip = _tip,
            ConceptId = _conceptId,
            Priority = _priority,
            Context = _context,
        });
    }
}
