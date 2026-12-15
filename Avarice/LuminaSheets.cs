using Dalamud.Game.ClientState.Objects.Types;
using Lumina.Excel.Sheets;
using System.Collections.Generic;
using System.Linq;
using ECommons.DalamudServices;

namespace Avarice
{
    internal static class LuminaSheets
    {
        internal static HashSet<uint> NonPositionalUnits = new HashSet<uint>();

        internal static void Init()
        {
            try
            {
                var bnpcSheet = Svc.Data.GetExcelSheet<BNpcBase>();
                if (bnpcSheet != null)
                {
                    foreach (var bnpc in bnpcSheet)
                    {
                        if (bnpc.IsOmnidirectional)
                        {
                            NonPositionalUnits.Add(bnpc.RowId);
                        }
                    }
                    Svc.Log.Debug($"Loaded {NonPositionalUnits.Count} non-positional enemy types from BNpcBase");
                }
                else
                {
                    Svc.Log.Error("Failed to load BNpcBase sheet");
                }
            }
            catch (System.Exception ex)
            {
                Svc.Log.Error(ex, "Error initializing LuminaSheets");
                NonPositionalUnits = new HashSet<uint>();
            }
        }

        public static bool HasPositional(this IGameObject obj)
        {
            // 全向敵人(BNpcBase.IsOmnidirectional)沒有方位差別,一律不算「有方位」。
            // 這個判定必須是無條件的:不可綁在 OnlyDrawIfPositional 上(該設定關閉時全向過濾會整個失效)。
            // OnlyDrawIfPositional 的職責是「只在目標需要方位時才繪製整個疊加層」,由 Canvas.DrawConditions() 自己把關。
            // 不以 BaseId 快取結果：BattleNpcKind 是個體的屬性，同一個 BaseId 的個體不保證相同；兩項都只是查表與讀欄位。
            if (obj is not IBattleNpc bnpc)
                return false;

            return !NonPositionalUnits.Contains(bnpc.BaseId)
                && bnpc.BattleNpcKind == Dalamud.Game.ClientState.Objects.Enums.BattleNpcSubKind.Enemy;
        }
    }
}
