using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Interface.GameFonts;
using ECommons.GameFunctions;
using static Avarice.Drawing.DrawFunctions;
using static Avarice.Drawing.Functions;
using static Avarice.Util;

namespace Avarice.Drawing;

internal unsafe class Canvas : Window
{
    public Canvas() : base("Avarice overlay",
      ImGuiWindowFlags.NoInputs
      | ImGuiWindowFlags.NoTitleBar
      | ImGuiWindowFlags.NoScrollbar
      | ImGuiWindowFlags.NoBackground
      | ImGuiWindowFlags.AlwaysUseWindowPadding
      | ImGuiWindowFlags.NoSavedSettings
      | ImGuiWindowFlags.NoFocusOnAppearing
      , true)
    {
        IsOpen = true;
        RespectCloseHotkey = false;
    }

    public override void PreDraw()
    {
        base.PreDraw();
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(0, 0));
        ImGuiHelpers.SetNextWindowPosRelativeMainViewport(Vector2.Zero);
        ImGui.SetNextWindowSize(ImGuiHelpers.MainViewport.Size);
    }

    // 契約：DrawConditions／Draw 不讓受管理例外穿出去。穿出去時 Dalamud 會把本視窗的旗標歸零，
    // 全螢幕疊加層變成帶背景、會吃滑鼠的錯誤面板。第一次失敗記一行 Error、提示一次，之後停畫到重新載入
    // （實例欄位，每次載入新建 Canvas 時重置）。catch 內不做 ImGui 推彈，PostDraw 照常彈出 PreDraw 推的樣式。
    private bool stopped;

    private void Stop(Exception e, string where)
    {
        stopped = true;
        PluginLog.Error($"[Canvas] 疊加層在 {where} 擲例外，本次載入停止繪製疊加層（重新載入插件可恢復）：{e}");
        try
        {
            Svc.Chat.PrintError("[Avarice] 方位疊加層發生錯誤，已停止繪製；重新載入插件可恢復，詳情見 dalamud.log。");
        }
        catch { }
    }

    public override bool DrawConditions()
    {
        if (stopped)
            return false;
        try
        {
            return DrawConditionsCore();
        }
        catch (Exception e)
        {
            Stop(e, nameof(DrawConditions));
            return false;
        }
    }

    public override void Draw()
    {
        try
        {
            DrawCore();
        }
        catch (Exception e)
        {
            Stop(e, nameof(Draw));
        }
        finally
        {
            ImGui.SetWindowFontScale(1f);
        }
    }

    private bool DrawConditionsCore()
    {
        // Basic check - player exists
        if (Svc.Objects.LocalPlayer == null)
            return false;

        // Check if drawing is enabled in profile
        if (!P.currentProfile.DrawingEnabled)
            return false;

        // Check for positional requirements if enabled
        if (P.config.OnlyDrawIfPositional)
        {
            // Make sure we have a valid target with positional requirements
            if (Svc.Targets.Target is IBattleNpc bnpc && bnpc.IsHostile())
                return bnpc.HasPositional();

            // No valid target with positionals
            return false;
        }

        // All conditions passed
        return true;
    }

    private void DrawCore()
    {
        // Drawing is already checked in DrawConditions() so no need for early return here
        // 目標包裝每次存取都會 new 一個；本幀內目標不會變，第一次用到時各取一次重用。
        IGameObject target = null, focus = null;
        var targetsFetched = false;
        void FetchTargets()
        {
            if (targetsFetched)
            {
                return;
            }
            targetsFetched = true;
            target = Svc.Targets.Target;
            focus = Svc.Targets.FocusTarget;
        }

        DrawTankMiddle();
        if (P.currentProfile.CompassEnable && IsConditionMatching(P.currentProfile.CompassCondition))
        {
            static void DrawLetter(string l, Vector2 pos, Vector4? color = null)
            {
                var size = ImGui.CalcTextSize(l);
                ImGui.SetCursorPos(new(pos.X - (size.X / 2), pos.Y - (size.Y / 2)));
                ImGuiEx.Text(color ?? Prof.CompassColor, l);
            }

            if (Prof.CompassFont != GameFontFamilyAndSize.Undefined)
            {
                //ImGui.PushFont(Svc.PluginInterface.UiBuilder.GetGameFontHandle(new(Prof.CompassFont)).ImFont);
            }

            ImGui.SetWindowFontScale(Prof.CompassFontScale);
            {
                if (Svc.GameGui.WorldToScreen(LP.Position with { Z = LP.Position.Z - Prof.CompassDistance }, out var pos))
                {
                    DrawLetter("N", pos, Prof.CompassColorN);
                }
            }
            {
                if (Svc.GameGui.WorldToScreen(LP.Position with { Z = LP.Position.Z + Prof.CompassDistance }, out var pos))
                {
                    DrawLetter("S", pos, Prof.CompassColor);
                }
            }
            {
                if (Svc.GameGui.WorldToScreen(LP.Position with { X = LP.Position.X - Prof.CompassDistance }, out var pos))
                {
                    DrawLetter("W", pos, Prof.CompassColor);
                }
            }
            {
                if (Svc.GameGui.WorldToScreen(LP.Position with { X = LP.Position.X + Prof.CompassDistance }, out var pos))
                {
                    DrawLetter("E", pos, Prof.CompassColor);
                }
            }
            ImGui.SetWindowFontScale(1f);
            if (Prof.CompassFont != GameFontFamilyAndSize.Undefined)
            {
                //ImGui.PopFont();
            }
        }

        if (P.currentProfile.EnableCurrentPie && IsConditionMatching(P.currentProfile.CurrentPieSettings.DisplayCondition))
        {
            FetchTargets();
            {
                if (target is IBattleNpc bnpc && bnpc.IsHostile())
                {
                    DrawCurrentPos(bnpc);
                }
            }
            {
                if (focus is IBattleNpc bnpc && focus.Address != target?.Address && bnpc.IsHostile())
                {
                    DrawCurrentPos(bnpc);
                }
            }
        }

        if (P.currentProfile.EnableMaxMeleeRing && IsConditionMatching(P.currentProfile.MaxMeleeSettingsN.DisplayCondition))
        {
            FetchTargets();
            {
                if (target is IBattleNpc bnpc && bnpc.IsHostile())
                {
                    if (P.currentProfile.Radius3)
                    {
                        DrawSegmentedCircle(bnpc, GetSkillRadius(), P.currentProfile.DrawLines);
                        if (P.currentProfile.Radius2)
                        {
                            DrawSegmentedCircle(bnpc, GetAttackRadius(), false);
                        }
                    }
                    else if (P.currentProfile.Radius2)
                    {
                        DrawSegmentedCircle(bnpc, GetAttackRadius(), P.currentProfile.DrawLines);
                    }
                }
            }
            {
                if (focus is IBattleNpc bnpc
                  && focus.Address != target?.Address && bnpc.IsHostile())
                {
                    if (P.currentProfile.Radius3)
                    {
                        DrawSegmentedCircle(bnpc, GetSkillRadius(), P.currentProfile.DrawLines);
                        if (P.currentProfile.Radius2)
                        {
                            DrawSegmentedCircle(bnpc, GetAttackRadius(), false);
                        }
                    }
                    else if (P.currentProfile.Radius2)
                    {
                        DrawSegmentedCircle(bnpc, GetAttackRadius(), P.currentProfile.DrawLines);
                    }
                }
            }
        }

        if (P.currentProfile.EnablePlayerRing && IsConditionMatching(P.currentProfile.PlayerRingSettings.DisplayCondition))
        {
            CircleXZ(Svc.Objects.LocalPlayer.Position, Svc.Objects.LocalPlayer.HitboxRadius, P.currentProfile.PlayerRingSettings);
        }

        if (P.currentProfile.EnableFrontSegment && IsConditionMatching(P.currentProfile.FrontSegmentIndicator.DisplayCondition))
        {
            FetchTargets();
            DrawFrontalPosition(target);
            if (target?.Address != focus?.Address)
            {
                DrawFrontalPosition(focus);
            }
        }

        if (P.currentProfile.EnableAnticipatedPie && IsConditionMatching(P.currentProfile.AnticipatedPieSettings.DisplayCondition)
           && (!P.currentProfile.AnticipatedDisableTrueNorth || !LocalPlayerHasStatus(1250u)))
        {
            FetchTargets();
            {
                if (target is IBattleNpc bnpc && bnpc.IsHostile() && bnpc.HasPositional())
                {
                    DrawAnticipatedPos(bnpc, true);
                }
            }
            {
                if (focus is IBattleNpc bnpc && focus.Address != target?.Address && bnpc.IsHostile() && bnpc.HasPositional())
                {
                    DrawAnticipatedPos(bnpc, false);
                }
            }
        }

        if (P.currentProfile.EnablePlayerDot && IsConditionMatching(P.currentProfile.PlayerDotSettings.DisplayCondition))
        {
            if (Svc.GameGui.WorldToScreen(Svc.Objects.LocalPlayer.Position, out var pos))
            {
                ImGui.GetWindowDrawList().AddCircleFilled(
                new Vector2(pos.X, pos.Y),
                P.currentProfile.PlayerDotSettings.Thickness,
                ImGui.ColorConvertFloat4ToU32(TabSplatoon.IsUnsafe() ? P.config.SplatoonPixelCol : P.currentProfile.PlayerDotSettings.Color),
                100);
            }
        }

        var partyDotDrawn = P.currentProfile.PartyDot && IsConditionMatching(P.currentProfile.PartyDotSettings.DisplayCondition);
        if (partyDotDrawn)
        {
            foreach (var x in Svc.Party)
            {
                if (x.GameObject is IPlayerCharacter pc && x.GameObject.Address != Svc.Objects.LocalPlayer.Address)
                {
                    if (Svc.GameGui.WorldToScreen(x.GameObject.Position, out var pos))
                    {
                        ImGui.GetWindowDrawList().AddCircleFilled(
                        new Vector2(pos.X, pos.Y),
                        P.currentProfile.PartyDotSettings.Thickness,
                        ImGui.ColorConvertFloat4ToU32(P.currentProfile.PartyDotSettings.Color),
                        100);
                    }
                }
            }
        }

        if (P.currentProfile.AllDot && IsConditionMatching(P.currentProfile.AllDotSettings.DisplayCondition))
        {
            // 隊友圖層這一幀真的有畫時，隊友交給它畫：本幀先取一次隊員物件位址（不跨幀保存）。
            Span<nint> partyAddrs = stackalloc nint[32];
            var partyCount = 0;
            if (partyDotDrawn)
            {
                foreach (var m in Svc.Party)
                {
                    if (partyCount < partyAddrs.Length && m.GameObject is { } go)
                    {
                        partyAddrs[partyCount++] = go.Address;
                    }
                }
            }

            foreach (var x in Svc.Objects)
            {
                if (x is IPlayerCharacter pc && x.Address != Svc.Objects.LocalPlayer.Address
                  && !partyAddrs[..partyCount].Contains(x.Address))
                {
                    if (Svc.GameGui.WorldToScreen(x.Position, out var pos))
                    {
                        ImGui.GetWindowDrawList().AddCircleFilled(
                        new Vector2(pos.X, pos.Y),
                        P.currentProfile.AllDotSettings.Thickness,
                        ImGui.ColorConvertFloat4ToU32(P.currentProfile.AllDotSettings.Color),
                        100);
                    }
                }
            }
        }
    }

    public override void PostDraw()
    {
        base.PostDraw();
        ImGui.PopStyleVar();
    }
}