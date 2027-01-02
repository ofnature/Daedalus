namespace Daedalus.Windows.Training;

using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using Daedalus.Config;
using Daedalus.Localization;
using Daedalus.Services.Training;

/// <summary>Floating overlay for real-time coaching hints.</summary>
public sealed class HintOverlay : Window
{
    private readonly RealTimeCoachingService coachingService;
    private readonly TrainingConfig config;

    private static readonly Vector4 CriticalColor = new(0.95f, 0.3f, 0.3f, 1.0f);
    private static readonly Vector4 HighColor = new(0.95f, 0.65f, 0.2f, 1.0f);
    private static readonly Vector4 NormalColor = new(0.4f, 0.7f, 1.0f, 1.0f);
    private static readonly Vector4 LowColor = new(0.6f, 0.6f, 0.6f, 1.0f);
    private static readonly Vector4 TipColor = new(0.9f, 0.9f, 0.9f, 1.0f);
    private static readonly Vector4 ActionColor = new(0.4f, 0.9f, 0.4f, 1.0f);
    private static readonly Vector4 DimColor = new(0.5f, 0.5f, 0.5f, 0.8f);
    private static readonly Vector4 BackgroundColor = new(0.1f, 0.1f, 0.15f, 0.9f);

    public HintOverlay(RealTimeCoachingService coachingService, TrainingConfig config)
        : base(
            "##DaedalusHintOverlay",
            ImGuiWindowFlags.NoTitleBar
            | ImGuiWindowFlags.NoResize
            | ImGuiWindowFlags.NoScrollbar
            | ImGuiWindowFlags.NoScrollWithMouse
            | ImGuiWindowFlags.NoCollapse
            | ImGuiWindowFlags.AlwaysAutoResize
            | ImGuiWindowFlags.NoFocusOnAppearing
            | ImGuiWindowFlags.NoNav
            | ImGuiWindowFlags.NoMove)
    {
        this.coachingService = coachingService;
        this.config = config;

        this.Position = new Vector2(config.HintOverlayX, config.HintOverlayY);
        this.PositionCondition = ImGuiCond.FirstUseEver;

        this.SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(200, 50),
            MaximumSize = new Vector2(350, 150),
        };
    }

    public override void PreDraw()
    {
        this.IsOpen = this.config.HintOverlayVisible
            && this.config.EnableCoachingHints
            && coachingService.CurrentHint != null;
    }

    public override void Draw()
    {
        var hint = coachingService.CurrentHint;
        if (hint == null)
            return;

        DrawHint(hint);
    }

    private void DrawHint(CoachingHint hint)
    {
        var priorityColor = GetPriorityColor(hint.Priority);

        if (hint.AutoDismiss)
        {
            ImGui.PushStyleColor(ImGuiCol.PlotHistogram, priorityColor with { W = 0.6f });
            ImGui.ProgressBar(hint.RemainingFraction, new Vector2(-1, 3), string.Empty);
            ImGui.PopStyleColor();
            ImGui.Spacing();
        }

        ImGui.PushStyleColor(ImGuiCol.Text, priorityColor);
        var priorityIcon = hint.Priority switch
        {
            HintPriority.Critical => "[!]",
            HintPriority.High => "[*]",
            _ => "",
        };
        if (!string.IsNullOrEmpty(priorityIcon))
        {
            ImGui.Text(priorityIcon);
            ImGui.SameLine();
        }
        ImGui.Text(hint.ConceptName);
        ImGui.PopStyleColor();

        ImGui.SameLine();
        ImGui.PushStyleColor(ImGuiCol.Text, DimColor);
        ImGui.Text($"({hint.ConceptSuccessRate:P0})");
        ImGui.PopStyleColor();

        ImGui.Spacing();

        ImGui.PushStyleColor(ImGuiCol.Text, TipColor);
        ImGui.TextWrapped(hint.TipText);
        ImGui.PopStyleColor();

        if (!string.IsNullOrEmpty(hint.RecommendedAction))
        {
            ImGui.Spacing();
            ImGui.PushStyleColor(ImGuiCol.Text, ActionColor);
            ImGui.Text($"> {hint.RecommendedAction}");
            ImGui.PopStyleColor();
        }

        ImGui.Spacing();

        ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.3f, 0.3f, 0.3f, 0.5f));
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.4f, 0.4f, 0.4f, 0.7f));
        if (ImGui.SmallButton(Loc.T(LocalizedStrings.Training.HintDismiss, "Dismiss")))
        {
            coachingService.DismissHint(hint.Id);
        }
        ImGui.PopStyleColor(2);

        ImGui.SameLine();
        ImGui.PushStyleColor(ImGuiCol.Text, DimColor);
        ImGui.Text(Loc.T(LocalizedStrings.Training.HintEscToCloseAll, "ESC to close all"));
        ImGui.PopStyleColor();
    }

    private static Vector4 GetPriorityColor(HintPriority priority) => priority switch
    {
        HintPriority.Critical => CriticalColor,
        HintPriority.High => HighColor,
        HintPriority.Normal => NormalColor,
        HintPriority.Low => LowColor,
        _ => NormalColor,
    };

    public void HandleInput()
    {
        if (ImGui.IsKeyPressed(ImGuiKey.Escape) && coachingService.ActiveHints.Count > 0)
        {
            coachingService.DismissAllHints();
        }
    }

}
