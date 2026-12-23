using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace MetaviboraMod
{
    [BepInPlugin(Id, "Metavibora", "1.0.0")]
    [BepInProcess("Among Us.exe")]
    public class MetaviboraPlugin : BasePlugin
    {
        public const string Id = "tutorial.amongus.metavibora";

        public Harmony Harmony { get; } = new Harmony(Id);

        public override void Load()
        {
            Harmony.PatchAll();
            Log.LogInfo("Metavibora carregado!");
        }
    }
}
