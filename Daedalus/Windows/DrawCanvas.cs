using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Common.Component.BGCollision;
using Daedalus.Config;
using Daedalus.Data;
using Daedalus.Rotation;
using Daedalus.Rotation.Common;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Services.Drawing;
using Daedalus.Services.Positional;
using Daedalus.Services.Targeting;

namespace Daedalus.Windows;

/// <summary>Fullscreen transparent overlay for world-space drawing, plus the AoE test mode.</summary>
public sealed class DrawCanvas : Window
{
    private readonly DrawingService _drawing;
    private readonly Configuration _configuration;
    private readonly IObjectTable _objectTable;
    private readonly IClientState _clientState;
    private readonly ITargetManager _targetManager;
    private readonly IGameGui _gameGui;
    private readonly IPositionalService _positionalService;
    private readonly RotationManager _rotationManager;
    private readonly IPartyList _partyList;
    private readonly IDataManager _dataManager;

    // Coffer BaseId → scenery model id, resolved once per coffer type.
    private readonly Dictionary<uint, uint> _sceneryIdByBaseId = [];

    private Vector3 _simPlayerPos;
    private bool _hasSimPos;
    private float _optimalAngle;
    private int _maxHitCount;

    public readonly List<FakeEnemy> FakeEnemies = [];

    public bool TestModeEnabled;
    public bool UseRealPlayer;
    public TestShapeMode ShapeMode = TestShapeMode.Cone;
    public float ConeAngle = 90f;
    public float ConeRange = 8f;
    public float RectWidth = 4f;
    public float RectLength = 25f;
    public float SimHitboxRadius = 0.5f;

    // Melee and tank ClassJob ids, base classes included.
    private static readonly HashSet<uint> MeleeJobs = [1, 2, 3, 4, 19, 20, 21, 22, 29, 30, 32, 34, 37, 39, 41];
    // Ranged and caster ClassJob ids, advanced jobs only.
    private static readonly HashSet<uint> RangedJobs = [23, 24, 25, 27, 28, 31, 33, 35, 38, 40, 42];

    private const uint ColorSimPlayer = 0xC0FFFF00u;
    private const uint ColorFakeHitbox = 0xC000A5FFu;
    private const uint ColorShapeFill = 0x8000FF00u;
    private const uint ColorShapeOutline = 0xC000FF00u;

    // Max-melee debug ring colours (ABGR).
    private const uint ColorRingHitbox = 0xC00000FFu;
    private const uint ColorRingCombined = 0xC000FFFFu;
    private const uint ColorRingMaxMelee = 0xC000FF00u;
    private const uint ColorRingGrace = 0x6000FF00u;

    public DrawCanvas(
        DrawingService drawing,
        Configuration configuration,
        IObjectTable objectTable,
        IClientState clientState,
        ITargetManager targetManager,
        IGameGui gameGui,
        IPositionalService positionalService,
        RotationManager rotationManager,
        IPartyList partyList,
        IDataManager dataManager)
        : base("##DaedalusDrawCanvas",
            ImGuiWindowFlags.NoInputs
            | ImGuiWindowFlags.NoTitleBar
            | ImGuiWindowFlags.NoScrollbar
            | ImGuiWindowFlags.NoBackground
            | ImGuiWindowFlags.AlwaysUseWindowPadding
            | ImGuiWindowFlags.NoSavedSettings
            | ImGuiWindowFlags.NoFocusOnAppearing
            | ImGuiWindowFlags.NoDocking)
    {
        _drawing = drawing;
        _configuration = configuration;
        _objectTable = objectTable;
        _clientState = clientState;
        _targetManager = targetManager;
        _gameGui = gameGui;
        _positionalService = positionalService;
        _rotationManager = rotationManager;
        _partyList = partyList;
        _dataManager = dataManager;

        IsOpen = true;
        RespectCloseHotkey = false;
    }

    private DrawHelperConfig Config => _configuration.DrawHelper;

    public override void PreDraw()
    {
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGuiHelpers.SetNextWindowPosRelativeMainViewport(Vector2.Zero);
        ImGui.SetNextWindowSize(ImGuiHelpers.MainViewport.Size);
    }

    public override bool DrawConditions()
    {
        if (!_clientState.IsLoggedIn) return false;
        if (!Config.DrawingEnabled && !TestModeEnabled && !_configuration.Nav.MaxMeleeDebugRings) return false;
        return _objectTable.LocalPlayer != null;
    }

    public override void Draw()
    {
        _drawing.BeginFrame();
        try
        {
            var player = _objectTable.LocalPlayer;
            if (player == null) return;

            if (Config.DrawingEnabled)
            {
                if (Config.ShowEnemyHitboxes)
                    DrawEnemyHitboxes(player);

                if (Config.ShowAstCardRange && JobRegistry.IsAstrologian(player.ClassJob.RowId))
                    DrawAstCardRange(player);

                var inCombat = (player.StatusFlags & StatusFlags.InCombat) != 0;

                if (Config.ShowTreasureLines && !inCombat)
                    DrawGuideLines(player, WorldLineSelector.IsChestLineCandidate,
                        Config.TreasureLineMaxDistance, ChestLineColor);

                if (Config.ShowCarrotLines && !inCombat)
                    DrawGuideLines(player, WorldLineSelector.IsCarrotLineCandidate,
                        Config.CarrotLineMaxDistance, _ => Config.CarrotLineColor);

                // Marked mobs draw in combat on purpose.
                if (Config.ShowMarkedMobLines)
                    DrawGuideLines(player, IsMarkedMobCandidate,
                        Config.MarkedMobLineMaxDistance, _ => Config.MarkedMobLineColor);

                if (Config.LabelWorldObjects)
                    DrawWorldObjectLabels(player);

                var target = _targetManager.Target;
                if (target != null)
                {
                    var jobId = player.ClassJob.RowId;

                    if (Config.ShowMeleeRange && MeleeJobs.Contains(jobId))
                        DrawMeleeRange(player, target);

                    if (Config.ShowRangedRange && RangedJobs.Contains(jobId))
                        DrawRangedRange(player, target);

                    if (Config.ShowPositionals && MeleeJobs.Contains(jobId) && target is IBattleChara targetBc)
                        DrawPositionals(player, targetBc);
                }
            }

            // Driven by Nav config, independent of the Draw Helper toggle.
            if (_configuration.Nav.MaxMeleeDebugRings)
            {
                var ringTarget = _targetManager.Target;
                if (ringTarget != null)
                    DrawMaxMeleeRings(player, ringTarget);
            }

            if (TestModeEnabled)
                DrawTestMode(player);
        }
        finally
        {
            _drawing.EndFrame();
        }
    }

    public override void PostDraw()
    {
        ImGui.PopStyleVar();
    }

    private void DrawTestMode(Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter player)
    {
        if (UseRealPlayer)
        {
            _simPlayerPos = player.Position;
            _hasSimPos = true;
        }
        else
        {
            var mousePos = ImGui.GetMousePos();
            if (!ImGui.GetIO().WantCaptureMouse && _gameGui.ScreenToWorld(mousePos, out var worldPos))
            {
                _simPlayerPos = worldPos;
                _hasSimPos = true;
            }
        }

        if (!_hasSimPos) return;

        var enemies = CollectTestEnemies(player);
        if (enemies.Count == 0) return;

        foreach (var e in enemies)
        {
            if (e.IsFake)
            {
                _drawing.DrawCircle(e.Position, e.HitboxRadius, ColorFakeHitbox);
            }
            else if (!Config.DrawingEnabled || !Config.ShowEnemyHitboxes)
            {
                _drawing.DrawCircle(e.Position, e.HitboxRadius, Config.EnemyHitboxColor);
            }
        }

        _drawing.DrawCircleFilled(_simPlayerPos, SimHitboxRadius, ColorSimPlayer);

        if (ShapeMode == TestShapeMode.Cone)
        {
            FindOptimalCone(enemies);
            DrawTestCone();
        }
        else
        {
            FindOptimalRect(enemies);
            DrawTestRect();
        }

        var textPos = _simPlayerPos with { Y = _simPlayerPos.Y + 1.5f };
        if (_gameGui.WorldToScreen(textPos, out var screenPos))
        {
            var text = $"Hits: {_maxHitCount}/{enemies.Count}";
            var textSize = ImGui.CalcTextSize(text);
            var dl = ImGui.GetBackgroundDrawList();
            var pos = screenPos - textSize * 0.5f;
            dl.AddText(pos + new Vector2(1, 1), 0xFF000000, text);
            dl.AddText(pos, _maxHitCount > 0 ? 0xFF00FF00u : 0xFF0000FFu, text);
        }
    }

    private void FindOptimalCone(List<TestEnemy> enemies)
    {
        var halfAngle = ConeAngle * 0.5f * MathF.PI / 180f;
        _maxHitCount = 0;
        _optimalAngle = 0f;

        var enemyAngles = new List<(float angle, float hitboxAngle)>();
        foreach (var e in enemies)
        {
            var dx = e.Position.X - _simPlayerPos.X;
            var dz = e.Position.Z - _simPlayerPos.Z;
            var dist = MathF.Sqrt(dx * dx + dz * dz);
            if (dist < 0.01f) continue;
            var angle = MathF.Atan2(dx, dz);
            var hbAngle = dist > 0.1f ? MathF.Asin(MathF.Min(1f, e.HitboxRadius / dist)) : 0f;
            enemyAngles.Add((angle, hbAngle));
        }

        var candidateAngles = new List<float>();
        foreach (var (angle, _) in enemyAngles)
        {
            candidateAngles.Add(angle);
            candidateAngles.Add(angle - halfAngle);
            candidateAngles.Add(angle + halfAngle);
        }

        for (var i = 0; i < enemyAngles.Count; i++)
        {
            for (var j = i + 1; j < enemyAngles.Count; j++)
            {
                var a = enemyAngles[i];
                var b = enemyAngles[j];
                var mid1 = (a.angle - halfAngle + b.angle + halfAngle) * 0.5f;
                var mid2 = (b.angle - halfAngle + a.angle + halfAngle) * 0.5f;
                candidateAngles.Add(mid1);
                candidateAngles.Add(mid2);
                candidateAngles.Add(a.angle + NormalizeAngle(b.angle - a.angle) * 0.5f);
            }
        }

        // Ties prefer the angle most centred on the enemies.
        var bestCenterScore = float.MaxValue;

        foreach (var testAngle in candidateAngles)
        {
            var count = 0;
            var centerScore = 0f; // lower = more centered on enemies
            foreach (var e in enemies)
            {
                var dx = e.Position.X - _simPlayerPos.X;
                var dz = e.Position.Z - _simPlayerPos.Z;
                var dist = MathF.Sqrt(dx * dx + dz * dz);
                if (dist - e.HitboxRadius > ConeRange) continue;
                if (dist < e.HitboxRadius) { count++; continue; }

                var angleToE = MathF.Atan2(dx, dz);
                var diff = NormalizeAngle(angleToE - testAngle);
                if (MathF.Abs(diff) <= halfAngle)
                {
                    count++;
                    centerScore += MathF.Abs(diff);
                }
            }

            if (count > _maxHitCount || (count == _maxHitCount && centerScore < bestCenterScore))
            {
                _maxHitCount = count;
                _optimalAngle = testAngle;
                bestCenterScore = centerScore;
            }
        }
    }

    private void FindOptimalRect(List<TestEnemy> enemies)
    {
        var halfWidth = RectWidth * 0.5f;
        _maxHitCount = 0;
        _optimalAngle = 0f;

        var candidateAngles = new List<float>();
        foreach (var e in enemies)
        {
            var dx = e.Position.X - _simPlayerPos.X;
            var dz = e.Position.Z - _simPlayerPos.Z;
            var dist = MathF.Sqrt(dx * dx + dz * dz);
            if (dist < 0.01f) continue;

            var angleToCenter = MathF.Atan2(dx, dz);
            candidateAngles.Add(angleToCenter);

            if (dist > 0.1f)
            {
                var edgeAngle = MathF.Asin(MathF.Min(1f, (halfWidth + e.HitboxRadius) / dist));
                candidateAngles.Add(angleToCenter + edgeAngle);
                candidateAngles.Add(angleToCenter - edgeAngle);
            }
        }

        var bestCenterScore = float.MaxValue;

        foreach (var testAngle in candidateAngles)
        {
            var sinH = MathF.Sin(testAngle);
            var cosH = MathF.Cos(testAngle);
            var count = 0;
            var centerScore = 0f;

            foreach (var e in enemies)
            {
                var dx = e.Position.X - _simPlayerPos.X;
                var dz = e.Position.Z - _simPlayerPos.Z;
                var forward = dx * sinH + dz * cosH;
                var lateral = dx * cosH - dz * sinH;

                if (forward >= -e.HitboxRadius
                    && forward <= RectLength + e.HitboxRadius
                    && MathF.Abs(lateral) <= halfWidth + e.HitboxRadius)
                {
                    count++;
                    centerScore += MathF.Abs(lateral);
                }
            }

            if (count > _maxHitCount || (count == _maxHitCount && centerScore < bestCenterScore))
            {
                _maxHitCount = count;
                _optimalAngle = testAngle;
                bestCenterScore = centerScore;
            }
        }
    }

    private void DrawTestCone()
    {
        var halfAngle = ConeAngle * 0.5f * MathF.PI / 180f;
        _drawing.DrawFanFilled(_simPlayerPos, 0f, ConeRange,
            _optimalAngle - halfAngle, _optimalAngle + halfAngle, ColorShapeFill);
        _drawing.DrawFan(_simPlayerPos, 0f, ConeRange,
            _optimalAngle - halfAngle, _optimalAngle + halfAngle, ColorShapeOutline);
    }

    private void DrawTestRect()
    {
        _drawing.DrawRect(_simPlayerPos, _optimalAngle, RectWidth * 0.5f, RectLength, ColorShapeFill, filled: true);
        _drawing.DrawRect(_simPlayerPos, _optimalAngle, RectWidth * 0.5f, RectLength, ColorShapeOutline, filled: false);
    }

    private List<TestEnemy> CollectTestEnemies(Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter player)
    {
        var enemies = new List<TestEnemy>();

        foreach (var obj in _objectTable)
        {
            if (obj is not IBattleNpc npc) continue;
            var npcKind = (byte)npc.BattleNpcKind;
            if (npcKind == Daedalus.Compat.BattleNpcKinds.Pet
                || npcKind == Daedalus.Compat.BattleNpcKinds.Chocobo
                || npcKind == Daedalus.Compat.BattleNpcKinds.NpcPartyMember)
                continue;
            if ((npc.StatusFlags & StatusFlags.Hostile) == 0) continue;
            if (!EnemyAttackability.IsPlayerAttackable(npc)) continue;

            var dist = Vector3.Distance(_simPlayerPos, npc.Position);
            if (dist > 50f) continue;

            enemies.Add(new TestEnemy { Position = npc.Position, HitboxRadius = npc.HitboxRadius, IsFake = false });
        }

        foreach (var fake in FakeEnemies)
            enemies.Add(new TestEnemy { Position = fake.Position, HitboxRadius = fake.Radius, IsFake = true });

        return enemies;
    }

    private void DrawEnemyHitboxes(Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter player)
    {
        foreach (var obj in _objectTable)
        {
            if (obj is not IBattleNpc npc) continue;
            var npcKind = (byte)npc.BattleNpcKind;
            if (npcKind == Daedalus.Compat.BattleNpcKinds.Pet
                || npcKind == Daedalus.Compat.BattleNpcKinds.Chocobo
                || npcKind == Daedalus.Compat.BattleNpcKinds.NpcPartyMember)
                continue;
            if ((npc.StatusFlags & StatusFlags.Hostile) == 0) continue;
            if (!EnemyAttackability.IsPlayerAttackable(npc)) continue;

            var dist = Vector3.Distance(player.Position, npc.Position);
            if (dist > 50f) continue;

            _drawing.DrawCircle(npc.Position, npc.HitboxRadius, Config.EnemyHitboxColor);
        }
    }

    private void DrawGuideLines(
        IPlayerCharacter player,
        Func<IGameObject, Vector3, float, bool> filter,
        float maxDistance,
        Func<IGameObject, uint> colorFor)
    {
        var origin = player.Position with { Y = player.Position.Y + 1f };

        foreach (var obj in _objectTable)
        {
            if (!filter(obj, player.Position, maxDistance)) continue;

            var color = colorFor(obj);
            var destination = SnapToFloor(obj.Position);
            _drawing.DrawLine(origin, destination with { Y = destination.Y + 0.5f }, color);
            _drawing.DrawCircle(destination, 1f, color);
        }
    }

    private uint ChestLineColor(IGameObject chest) => ChestTier(chest) switch
    {
        TreasureTier.Bronze => Config.BronzeChestLineColor,
        TreasureTier.Silver => Config.SilverChestLineColor,
        TreasureTier.Gold => Config.GoldChestLineColor,
        _ => Config.UnknownChestLineColor,
    };

    /// <summary>Gold coffers are EventObj with no Treasure-sheet row, so they resolve by BaseId.</summary>
    private TreasureTier ChestTier(IGameObject chest) => chest.ObjectKind == ObjectKind.EventObj
        ? WorldLineSelector.TierFromCofferBaseId(chest.BaseId)
        : WorldLineSelector.TierFromSceneryId(ResolveSceneryId(chest.BaseId));

    /// <summary>Scenery (SGB) model id for a coffer from the Treasure sheet, cached per BaseId.</summary>
    private uint ResolveSceneryId(uint baseId)
    {
        if (_sceneryIdByBaseId.TryGetValue(baseId, out var cached)) return cached;

        var sceneryId = _dataManager.GetExcelSheet<Lumina.Excel.Sheets.Treasure>()?.GetRowOrDefault(baseId)?.SGB.RowId ?? 0u;
        _sceneryIdByBaseId[baseId] = sceneryId;
        return sceneryId;
    }

    /// <summary>Diagnostic: labels nearby objects with ObjectKind, BaseId and name.</summary>
    private void DrawWorldObjectLabels(IPlayerCharacter player)
    {
        const float labelRange = 30f;
        var drawList = ImGui.GetBackgroundDrawList();

        foreach (var obj in _objectTable)
        {
            if (Vector3.DistanceSquared(player.Position, obj.Position) > labelRange * labelRange) continue;

            // Creatures are labelled only when the client gives them a nameplate icon.
            string text;
            if (obj.ObjectKind is ObjectKind.BattleNpc or ObjectKind.EventNpc)
            {
                var iconId = ReadNamePlateIconId(obj);
                if (iconId == 0) continue;
                text = $"Icon#{iconId}: {obj.Name.TextValue}";
            }
            else
            {
                if (!WorldLineSelector.IsLabelCandidate(obj.ObjectKind)) continue;
                var targetable = obj.IsTargetable ? " [T]" : string.Empty;
                text = $"{obj.ObjectKind}#{obj.BaseId}{targetable}: {obj.Name.TextValue}";
            }

            if (!_gameGui.WorldToScreen(obj.Position with { Y = obj.Position.Y + 1f }, out var screenPos)) continue;
            drawList.AddText(screenPos + new Vector2(1, 1), 0xFF000000u, text);
            drawList.AddText(screenPos, 0xFFFFFFFFu, text);
        }
    }

    /// <summary>Rings for enemy hitbox, combined hitbox, max-melee stand distance and the vNav Flex band.</summary>
    private void DrawMaxMeleeRings(Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter player, IGameObject target)
    {
        var center = SnapToFloor(target.Position);
        var combined = target.HitboxRadius + player.HitboxRadius;
        var standDistance = PositionalStandCalculator.MaxMeleeStandDistance(target.HitboxRadius, player.HitboxRadius);
        var flex = MathF.Max(0f, _configuration.Nav.VNavFlex);

        _drawing.DrawCircle(center, MathF.Max(0.05f, standDistance - flex), ColorRingGrace, 1f);
        _drawing.DrawCircle(center, standDistance + flex, ColorRingGrace, 1f);

        _drawing.DrawCircle(center, target.HitboxRadius, ColorRingHitbox, 2f);
        _drawing.DrawCircle(center, combined, ColorRingCombined, 2f);
        _drawing.DrawCircle(center, standDistance, ColorRingMaxMelee, 2.5f);
    }

    private void DrawMeleeRange(Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter player, IGameObject target)
    {
        const float meleeRange = 3f;
        var totalRadius = target.HitboxRadius + player.HitboxRadius + meleeRange;
        var ringCenter = SnapToFloor(target.Position);

        var dx = player.Position.X - target.Position.X;
        var dz = player.Position.Z - target.Position.Z;
        var edgeDist = MathF.Sqrt(dx * dx + dz * dz) - player.HitboxRadius - target.HitboxRadius;
        var inRange = edgeDist <= meleeRange;

        if (inRange && Config.MeleeRangeFade)
        {
            var buffer = meleeRange - edgeDist;
            var alpha = MathF.Max(0f, (1f - buffer) / 1f) * 0.75f;
            if (alpha <= 0.01f) return;
            var fadeColor = ((uint)(alpha * 255f) << 24) | (Config.MeleeRangeColor & 0x00FFFFFFu);
            _drawing.DrawCircle(ringCenter, totalRadius, fadeColor);
        }
        else if (inRange)
        {
            _drawing.DrawCircle(ringCenter, totalRadius, Config.MeleeRangeColor);
        }
        else
        {
            _drawing.DrawCircle(ringCenter, totalRadius, Config.MeleeRangeOutOfRangeColor);
        }
    }

    private void DrawRangedRange(Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter player, IGameObject target)
    {
        const float rangedRange = 25f; // All ranged/caster jobs use 25y
        var totalRadius = target.HitboxRadius + player.HitboxRadius + rangedRange;
        var ringCenter = SnapToFloor(target.Position);

        var dx = player.Position.X - target.Position.X;
        var dz = player.Position.Z - target.Position.Z;
        var edgeDist = MathF.Sqrt(dx * dx + dz * dz) - player.HitboxRadius - target.HitboxRadius;
        var inRange = edgeDist <= rangedRange;

        if (inRange)
        {
            var buffer = rangedRange - edgeDist;
            var alpha = MathF.Max(0f, (1.5f - buffer) / 1.5f) * 0.75f;
            if (alpha <= 0.01f) return;
            var fadeColor = ((uint)(alpha * 255f) << 24) | (Config.RangedRangeColor & 0x00FFFFFFu);
            _drawing.DrawCircle(ringCenter, totalRadius, fadeColor);
        }
        else
        {
            _drawing.DrawCircle(ringCenter, totalRadius, Config.RangedRangeOutOfRangeColor);
        }
    }

    private void DrawAstCardRange(IPlayerCharacter player)
    {
        var range = ASTActions.TheBalance.Range;
        var rangeSquared = range * range;
        var center = SnapToFloor(player.Position);

        _drawing.DrawCircleFilled(center, range, Config.AstCardRangeFillColor);
        _drawing.DrawCircle(center, range, Config.AstCardRangeColor);

        foreach (var ally in GetCardRangeAllies(player))
        {
            var distSquared = Vector3.DistanceSquared(player.Position, ally.Position);
            var inRange = distSquared <= rangeSquared;
            var markerColor = inRange ? Config.AstCardAllyInRangeColor : Config.AstCardAllyOutOfRangeColor;
            var markerRadius = MathF.Max(0.4f, ally.HitboxRadius * 0.5f);
            _drawing.DrawCircle(SnapToFloor(ally.Position), markerRadius, markerColor);
        }
    }

    private IEnumerable<IBattleChara> GetCardRangeAllies(IPlayerCharacter player)
    {
        if (_partyList.Length > 0)
        {
            foreach (var member in _partyList)
            {
                if (member.GameObject is not IBattleChara battleChara)
                    continue;
                if (battleChara.EntityId == player.EntityId || battleChara.IsDead)
                    continue;
                yield return battleChara;
            }

            yield break;
        }

        foreach (var obj in _objectTable)
        {
            if (!BasePartyHelper.IsValidTrustNpc(obj, out var npc, includeDead: false))
                continue;
            if (npc!.EntityId == player.EntityId)
                continue;
            yield return npc;
        }
    }

    private void DrawPositionals(Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter player, IBattleChara target)
    {
        if (_positionalService.HasPositionalImmunity(target)) return;

        // BossMod pattern: hitboxRadius + 3.5y
        var radius = target.HitboxRadius + 3.5f;
        var facing = target.Rotation;
        var pos = SnapToFloor(target.Position);
        var halfAngle = 45f * MathF.PI / 180f;

        PositionalType? required = null;
        var activeRotation = _rotationManager.ActiveRotation;
        if (activeRotation is IHasPositionals posRotation && posRotation.Positionals.HasTarget)
            required = posRotation.Positionals.RequiredPositional;

        var currentPos = _positionalService.GetPositional(player, target);
        var isCorrect = required == null || currentPos == required.Value;

        if (required != null)
        {
            var color = isCorrect ? 0x8000FF00u : 0x800000FFu;
            var outlineColor = isCorrect ? 0xC000FF00u : 0xC00000FFu;

            switch (required.Value)
            {
                case PositionalType.Rear:
                    DrawPositionalCone(pos, radius, facing + MathF.PI, halfAngle, color, outlineColor);
                    break;
                case PositionalType.Flank:
                    DrawPositionalCone(pos, radius, facing + MathF.PI / 2f, halfAngle, color, outlineColor);
                    DrawPositionalCone(pos, radius, facing - MathF.PI / 2f, halfAngle, color, outlineColor);
                    break;
            }
        }
        else
        {
            DrawPositionalCone(pos, radius, facing + MathF.PI, halfAngle, Config.PositionalRearColor, ApplyAlpha(Config.PositionalRearColor, 0xC0));
            DrawPositionalCone(pos, radius, facing + MathF.PI / 2f, halfAngle, Config.PositionalFlankColor, ApplyAlpha(Config.PositionalFlankColor, 0xC0));
            DrawPositionalCone(pos, radius, facing - MathF.PI / 2f, halfAngle, Config.PositionalFlankColor, ApplyAlpha(Config.PositionalFlankColor, 0xC0));
        }
    }

    private void DrawPositionalCone(Vector3 center, float radius, float direction, float halfAngle, uint fillColor, uint outlineColor)
    {
        _drawing.DrawFanFilled(center, 0f, radius, direction - halfAngle, direction + halfAngle, fillColor);
        _drawing.DrawFan(center, 0f, radius, direction - halfAngle, direction + halfAngle, outlineColor);
    }

    private static uint ApplyAlpha(uint color, uint alpha)
    {
        return (alpha << 24) | (color & 0x00FFFFFFu);
    }

    /// <summary>A living, targetable mob the client has marked with a nameplate icon.</summary>
    private bool IsMarkedMobCandidate(IGameObject obj, Vector3 origin, float maxDistance)
    {
        if (obj.ObjectKind != ObjectKind.BattleNpc) return false;
        if (obj.IsDead || !obj.IsTargetable) return false;
        if (ReadNamePlateIconId(obj) == 0) return false;

        return Vector3.DistanceSquared(origin, obj.Position) <= maxDistance * maxDistance;
    }

    /// <summary>Nameplate icon id over a mob (quest gold icon, hunt-bill tag); 0 when unreadable.</summary>
    private static unsafe uint ReadNamePlateIconId(IGameObject obj)
    {
        try
        {
            if (obj.Address == nint.Zero)
                return 0;
            var native = (FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject*)obj.Address;
            return native == null ? 0u : native->NamePlateIconId;
        }
        catch
        {
            return 0;
        }
    }

    /// <summary>Snaps Y to the ground with a BGCollision raycast.</summary>
    private static unsafe Vector3 SnapToFloor(Vector3 position, float maxDistance = 10f)
    {
        try
        {
            var direction = new Vector3(0, -1, 0);
            var origin = position with { Y = position.Y + 1f };
            if (BGCollisionModule.RaycastMaterialFilter(origin, direction, out var hit, maxDistance))
                return position with { Y = hit.Point.Y };
        }
        catch { /* BGCollision unavailable */ }
        return position;
    }

    private static float NormalizeAngle(float angle)
    {
        while (angle > MathF.PI) angle -= 2f * MathF.PI;
        while (angle < -MathF.PI) angle += 2f * MathF.PI;
        return angle;
    }

    public enum TestShapeMode { Cone, Rect }

    private struct TestEnemy
    {
        public Vector3 Position;
        public float HitboxRadius;
        public bool IsFake;
    }

    public struct FakeEnemy
    {
        public Vector3 Position;
        public float Radius;
        public string Name;
    }
}
