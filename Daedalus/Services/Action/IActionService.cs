using System;
using System.Numerics;
using Daedalus.Models.Action;

namespace Daedalus.Services.Action;

public interface IActionService
{
    /// <summary>Turns the character to a target before an action at it. Never touches the hard target.</summary>
    void FaceTarget(ulong targetId);

    GcdState CurrentGcdState { get; }

    /// <summary>0 when ready.</summary>
    float GcdRemaining { get; }

    /// <summary>
    /// GCD length in seconds, scaled by speed and haste. Stable while the GCD is ready, when
    /// <see cref="GcdRemaining"/> is 0.
    /// </summary>
    float GcdDuration { get; }

    /// <summary><see cref="double.MaxValue"/> before the first action.</summary>
    double SecondsSinceLastAction { get; }

    /// <summary>
    /// Why the last <c>ExecuteGcd</c> was refused by an internal guard. Null when it succeeded or the game refused
    /// the cast.
    /// </summary>
    string? LastGcdRejectReason { get; }

    float AnimationLockRemaining { get; }

    bool IsCasting { get; }

    bool CanExecuteGcd { get; }

    bool CanExecuteOgcd { get; }

    /// <summary>Returns true to block Kardia (24285). Set by Asclepius each frame.</summary>
    Func<ulong, bool>? KardiaRecastGuard { get; set; }

    /// <summary>
    /// Called with the enemy's GameObjectId when a GCD is refused for facing, at most once per stuck window.
    /// Auto-face turns the character only on a successful cast, so it cannot recover by itself.
    /// </summary>
    Action<ulong>? FaceTargetOnStuck { get; set; }

    /// <summary>
    /// The scheduler saw status 566 (facing) for a candidate on this target; runs face recovery now, throttled to
    /// 0.5s. Otherwise a character left facing away never turns back.
    /// </summary>
    void NotifyFacingRejection(ulong targetId);

    /// <summary>Current hard-target GameObjectId, or 0; used only by the cast-refusal diagnostic.</summary>
    Func<ulong>? HardTargetIdProvider { get; set; }

    bool IsActionReady(uint actionId);

    float GetCooldownRemaining(uint actionId);

    /// <summary>Seconds since the action was last used, or 0 when never or off cooldown.</summary>
    float GetRecastTimeElapsed(uint actionId);

    int GetAvailableWeaveSlots();

    bool ExecuteGcd(ActionDefinition action, ulong targetId);

    bool ExecuteOgcd(ActionDefinition action, ulong targetId);

    bool ExecuteGroundTargetedOgcd(ActionDefinition action, Vector3 targetPosition);

    /// <summary>Resolves <see cref="GetAdjustedActionId"/> before asking the action manager.</summary>
    bool CanExecuteAction(ActionDefinition action);

    /// <summary><c>GetActionStatus == 0</c> for this exact id.</summary>
    bool CanExecuteActionId(uint actionId);

    /// <summary>Raw <c>GetActionStatus</c>: 0 is usable, otherwise a LogMessage id (565 = not unlocked).</summary>
    uint GetActionStatusCode(uint actionId);

    /// <summary>As the other overload, but also reports target-dependent refusals: facing, range, line of sight.</summary>
    uint GetActionStatusCode(uint actionId, ulong targetId);

    /// <summary>Status 565 ("not learned") plus the Lumina unlock link or class quest.</summary>
    bool IsActionLearned(uint actionId);

    /// <summary>For non-charge actions, 1 when ready and 0 on cooldown.</summary>
    uint GetCurrentCharges(uint actionId);

    ushort GetMaxCharges(uint actionId, uint level);

    bool IsSafeToWeave(float oGcdAnimationLock = 0.6f);

    bool WouldClipGcd(float oGcdAnimationLock = 0.6f);

    IWeaveOptimizer WeaveOptimizer { get; }

    /// <summary>The game faces the target, which sets the cone or line direction.</summary>
    bool ExecuteDirectionalGcd(ActionDefinition action, ulong optimalTargetId);

    /// <summary>
    /// GCD for a replacement-chain action: skips the <c>GetActionStatus</c> and <c>IsGCD</c> checks but keeps the
    /// per-cycle accounting. <paramref name="action"/> is what is tracked, e.g. Raiton (2267);
    /// <paramref name="rawDispatchId"/> goes to <c>UseAction</c>, e.g. Ninjutsu (2260).
    /// </summary>
    bool ExecuteGcdRaw(ActionDefinition action, uint rawDispatchId, ulong targetId);

    /// <summary>oGCD counterpart of <see cref="ExecuteGcdRaw(ActionDefinition, uint, ulong)"/>.</summary>
    bool ExecuteOgcdRaw(ActionDefinition action, uint rawDispatchId, ulong targetId);

    /// <summary>The id the game uses for this button right now (combos, procs, level upgrades).</summary>
    uint GetAdjustedActionId(uint baseActionId);

    /// <summary>
    /// The area an enemy-targeted action hits besides its target, from the Action sheet. None for single-target and
    /// non-enemy actions.
    /// </summary>
    Daedalus.Services.Targeting.AreaSplash GetSplashShape(uint actionId) => default;

    /// <summary>Lets the scheduler's proc gate be mocked without a native <c>StatusList</c>.</summary>
    bool PlayerHasStatus(uint statusId);

    /// <summary>Uses an item; the HQ id is the NQ id + 1,000,000. Pass 0 as the target for self.</summary>
    bool ExecuteItem(uint itemId, bool preferHq, ulong targetId);

    /// <summary>0 if none yet.</summary>
    uint LastOgcdId { get; }

    /// <summary>False for 0.</summary>
    bool WasLastGcd(uint actionId);

    /// <summary>False for 0.</summary>
    bool WasLastOgcd(uint actionId);

    bool WasLastAction(uint actionId);

    void RecordActionExecuted(uint actionId);

    /// <summary>Records a raw GCD dispatch, such as TCJ ninjutsu through the mudra buttons.</summary>
    void RecordGcdExecuted(uint actionId);

    /// <summary>
    /// Records a raw dispatch and raises the action feed event, without touching the scheduler's cycle accounting.
    /// A <paramref name="recordActionId"/> of 0 records <paramref name="action"/>.ActionId.
    /// </summary>
    void NotifyActionExecuted(ActionDefinition action, uint recordActionId = 0);
}
