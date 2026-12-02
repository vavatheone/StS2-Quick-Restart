using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;

namespace QuickRestart.QuickRestartCode;

[ModInitializer(nameof(Initialize))]
public static class MainFile
{
    private const string ModId = "QuickRestart";
    internal static Logger Logger { get; } = new(ModId, LogType.Generic);

    public static void Initialize()
    {
        new Harmony(ModId).PatchAll(typeof(MainFile).Assembly);
    }
}
