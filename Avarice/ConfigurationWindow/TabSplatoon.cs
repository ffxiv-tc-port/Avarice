using Dalamud.Interface.Components;
using ECommons.EzSharedDataManager;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Avarice.ConfigurationWindow
{
    internal static class TabSplatoon
    {
        internal static void Draw()
        {
            if(ImGui.Checkbox("Enable Splatoon IPC".Loc(), ref P.config.SplatoonUnsafePixel))
            {
                WriteRequest();
            }
            ImGuiComponents.HelpMarker("Enables changing the colour of your Player Damage Pixel based on if your position is determined to be within the bounds of a preset configured as \"dangerous\".".Loc());
            ImGui.ColorEdit4("Danger Pixel Colour".Loc(), ref P.config.SplatoonPixelCol, ImGuiColorEditFlags.NoInputs);
            ImGuiComponents.HelpMarker("The colour your Player Damage Pixel will change to if you are standing in a configured danger zone. You must have the Player Damage Pixel feature enabled for this to do anything.".Loc());
            ImGuiEx.TextWrapped("This feature will probably not function for any pre-6.5 presets as it specifically requires the preset author to apply the \"Dangerous\" attribute to the preset metadata for Avarice to read it. Additionally, you must enable this feature in Splatoon in General settings.".Loc());
        }

        internal static void WriteRequest()
        {
            var array = Svc.PluginInterface.GetOrCreateData<HashSet<string>>("Splatoon.UnsafeElementRequesters", () => []);
            array.Add(Svc.PluginInterface.InternalName);
        }

        // 每幀呼叫：DataShare 每次成功取用都會加一筆使用者登記，所以走 EzSharedData 的快取（卸載時放棄）。
        // 陣列是別的插件給的，長度不保證。
        internal static bool IsUnsafe()
        {
            if(!P.config.SplatoonUnsafePixel) return false;
            return EzSharedData.TryGet<bool[]>(UnsafeZoneTag, out var data) && data.Length > 0 && data[0];
        }

        internal static bool UnsafeZoneShared() => EzSharedData.TryGet<bool[]>(UnsafeZoneTag, out _);

        private const string UnsafeZoneTag = "Splatoon.IsInUnsafeZone";
    }
}
