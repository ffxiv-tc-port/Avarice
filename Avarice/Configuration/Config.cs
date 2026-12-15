using Dalamud.Configuration;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace Avarice.Configuration;

[Serializable]
internal class Config : IPluginConfiguration
{
    public int Version { get; set; } = 1;

    public List<Profile> Profiles = new();
    public Dictionary<uint, string> JobProfiles = new();

    public Vector4 DutyMidPixelCol = EColor.YellowBright;
    public float DutyMidRadius = 1f;
    public Vector4 CenteredPixelColor = EColor.GreenBright;
    public Vector4 UncenteredPixelColor = EColor.RedBright;
    public float CenterPixelThickness = 2f;

    public Dictionary<uint, Vector3?> DutyMiddleOverrides = new();

    public List<ExtraPoint> DutyMiddleExtras = new();
    public bool SplatoonUnsafePixel = false;
    public Vector4 SplatoonPixelCol = EColor.RedBright;

    /// <summary>
    /// When true, overlays are only drawn if the current target has positional vulnerabilities.
    /// </summary>
    public bool OnlyDrawIfPositional = false;

    /// <summary>讀檔後呼叫一次：明寫 null 的清單、設定檔組、統計補成空的；之後繪製與統計都不判 null。</summary>
    public void FillMissing()
    {
        Profiles ??= new();
        JobProfiles ??= new();
        DutyMiddleOverrides ??= new();
        DutyMiddleExtras ??= new();
        Profiles.RemoveAll(x => x is null);
        DutyMiddleExtras.RemoveAll(x => x is null);

        foreach (var profile in Profiles)
        {
            profile.Name ??= "";
            profile.GUID ??= Guid.NewGuid().ToString();
            profile.CurrentEncounterStats ??= new();
            profile.Stats ??= new();
            foreach (var (job, stats) in profile.Stats)
            {
                if (stats is null) profile.Stats.Remove(job);
            }
        }
    }
}