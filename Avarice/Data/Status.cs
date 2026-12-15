using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Statuses;

namespace Avarice.Data
{
	internal abstract partial class CustomComboFunctions
	{
		public static float GetBuffRemainingTime(ushort effectId)
		{
			Status eff = FindEffect(effectId);
			return eff?.RemainingTime ?? 0;
		}

		public static Status FindEffect(ushort effectID)
		{
			return FindEffect(effectID, Svc.Objects.LocalPlayer, Svc.Objects.LocalPlayer?.GameObjectId);
		}

		public static Status FindEffect(ushort effectID, IGameObject obj, ulong? sourceID)
		{
			return ComboCache.ComboCacheInstance.GetStatus(effectID, obj, sourceID);
		}
	}
}