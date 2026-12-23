using HarmonyLib;

namespace MetaviboraMod
{
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static class HudManagerUpdatePatch
    {
        public static void Postfix()
        {
            MetaviboraState.Tick();
        }
    }

    // Quando a Metavibora mata alguem, a morte vira "acido"
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.MurderPlayer))]
    public static class MurderPatch
    {
        // __instance = quem matou | __0 = a vitima
        public static void Postfix(PlayerControl __instance, PlayerControl __0)
        {
            if (!MetaviboraState.Active) return;
            if (__instance == null || __0 == null) return;
            if (!__instance.AmOwner) return;

            MetaviboraState.AddAcid(__0.PlayerId);
        }
    }

    // O dono da sala nao deixa reportar corpo derretido
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.ReportDeadBody))]
    public static class ReportPatch
    {
        public static bool Prefix(NetworkedPlayerInfo __0)
        {
            if (__0 == null) return true; // reuniao de emergencia
            var client = AmongUsClient.Instance;
            if (client == null || !client.AmHost) return true;
            return !MetaviboraState.AcidVictims.Contains(__0.PlayerId);
        }
    }
}
