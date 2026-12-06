using Dalamud.Game.ClientState.Conditions;
using Dalamud.Hooking;
using ECommons.Hooks;
using ECommons.Hooks.ActionEffectTypes;
using FFXIVClientStructs.FFXIV.Client.Game.Character;

namespace Avarice.Data
{
	public unsafe static class ActionWatching
	{
		// ECommons 內建的 ActionEffect.Sig 比台服客戶端新、掃不到，所以用這條自己掛鉤（Memory.cs 與本類別的靜態建構子）。
		// 對不上時兩處各自記一行、各自停用：Memory 的方位命中回饋不動作；本類別不追蹤最後使用的技能。
		internal const string ActionEffectSig = "40 55 56 57 41 54 41 55 41 56 41 57 48 8D AC 24";

		private static readonly Hook<ActionEffect.ProcessActionEffect> ReceiveActionEffectHook;

		private static void ReceiveActionEffectDetour(uint sourceId, Character* sourceCharacter, Vector3* pos, EffectHeader* effectHeader, EffectEntry* effectArray, ulong* effectTail)
		{
			ReceiveActionEffectHook!.OriginalDisposeSafe(sourceId, sourceCharacter, pos, effectHeader, effectArray, effectTail);

			// 受管理例外穿出 detour＝整個遊戲結束，所以 Original 之後整段攔下；每幀路徑，只記第一次。
			try
			{
				var header = *(ActionEffectHandler.Header*)effectHeader;

				if (ActionType is 13 or 2)
				{
					return;
				}

				if (header.ActionId != 7 &&
					header.ActionId != 8 &&
					Svc.Objects.LocalPlayer is { } lp &&
					sourceId == lp.EntityId)
				{
					// ActionCategory 3＝戰技（Weaponskill）。
					if (Svc.Data.GetExcelSheet<Lumina.Excel.Sheets.Action>().GetRowOrDefault(header.ActionId) is { } action
						&& action.ActionCategory.RowId == 3)
					{
						LastWeaponskill = header.ActionId;
					}
				}
			}
			catch (Exception e)
			{
				if (!receiveActionEffectErrorLogged)
				{
					receiveActionEffectErrorLogged = true;
					PluginLog.Error($"[ActionWatching] 處理技能效果時發生錯誤，之後同類錯誤不再記錄：{e}");
				}
			}
		}

		// 只在遊戲主執行緒（detour 內）讀寫。
		private static bool receiveActionEffectErrorLogged;

		private delegate void SendActionDelegate(ulong targetObjectId, byte actionType, uint actionId, ushort sequence, long a5, long a6, long a7, long a8, long a9);
		private static readonly Hook<SendActionDelegate> SendActionHook;
		private static unsafe void SendActionDetour(ulong targetObjectId, byte actionType, uint actionId, ushort sequence, long a5, long a6, long a7, long a8, long a9)
		{
			// 原函式在 try 外恰好呼叫一次：之後的記錄出錯也不會讓同一招再送一次。
			SendActionHook!.OriginalDisposeSafe(targetObjectId, actionType, actionId, sequence, a5, a6, a7, a8, a9);
			try
			{
				ActionType = actionType;

				//Dalamud.Logging.PluginLog.Debug($"{actionId} {sequence} {a5} {a6} {a7} {a8} {a9}");
			}
			catch (Exception ex)
			{
				Svc.Log.Error(ex, "SendActionDetour");
			}
		}

		public static uint ActionType { get; set; } = 0;
		public static uint LastWeaponskill { get; set; } = 0;

		public static void Dispose()
		{
			Svc.Condition.ConditionChange -= ResetActions;
			ReceiveActionEffectHook?.Dispose();
			SendActionHook?.Dispose();
		}

		static unsafe ActionWatching()
		{
			ReceiveActionEffectHook = TryHook<ActionEffect.ProcessActionEffect>(ActionEffectSig, ReceiveActionEffectDetour,
				"ReceiveActionEffect", "不追蹤最後使用的技能（毒蛇劍士壹之蛇【強碎】之後的方位預判不顯示）");
			SendActionHook = TryHook<SendActionDelegate>("48 89 5C 24 ?? 48 89 6C 24 ?? 48 89 74 24 ?? 57 48 81 EC ?? ?? ?? ?? 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 84 24 ?? ?? ?? ?? 48 8B E9 41 0F B7 D9", SendActionDetour,
				"SendAction", "不記錄送出的技能類型（使用道具、坐騎不再從最後使用的技能裡排除）");
		}

		// 契約：hook 建不起來（特徵碼對不上）時回 null 並記一行 Warning，不讓本類別的型別初始化失敗；
		// 兩個 hook 欄位因此可能是 null，使用端一律 ?. 存取。型別初始化只跑一次，所以每條最多記一次。
		private static Hook<T> TryHook<T>(string sig, T detour, string name, string lost) where T : Delegate
		{
			try
			{
				return Svc.Hook.HookFromSignature<T>(sig, detour);
			}
			catch (Exception e)
			{
				PluginLog.Warning($"[ActionWatching] {name} 的 hook 建不起來，{lost}；其餘功能照常。{e.GetType().Name}: {e.Message}（特徵碼 {sig}）");
				return null;
			}
		}


		public static void Enable()
		{
			ReceiveActionEffectHook?.Enable();
			SendActionHook?.Enable();
			Svc.Condition.ConditionChange += ResetActions;
		}

		private static void ResetActions(ConditionFlag flag, bool value)
		{
			if (flag == ConditionFlag.InCombat && !value)
			{
				LastWeaponskill = 0;
			}
		}
	}
}