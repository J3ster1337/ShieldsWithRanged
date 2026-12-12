using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ShieldsWithRanged
{
    [HarmonyPatch(typeof(CompShield), nameof(CompShield.CompAllowVerbCast))]
    internal static class AllowSelectedWeaponPatch
    {
        private static void Postfix(CompShield __instance, Verb verb, ref bool __result)
        {
            if (!__result && ShieldRules.IsVanillaBelt(__instance.parent?.def)
                && verb?.verbTracker != null && ShieldRules.AllowsWeapon(verb.EquipmentSource?.def))
                __result = true;
        }
    }

    [HarmonyPatch(typeof(WorkGiver_HunterHunt), nameof(WorkGiver_HunterHunt.HasShieldAndRangedWeapon))]
    internal static class AllowHuntingPatch
    {
        private static void Postfix(Pawn p, ref bool __result)
        {
            if (__result && ShieldRules.BeltAllowsEquippedWeapon(p))
                __result = false;
        }
    }

    [HarmonyPatch(typeof(Alert_ShieldUserHasRangedWeapon), "ShieldUsersWithRangedWeapon", MethodType.Getter)]
    internal static class ShieldWarningPatch
    {
        private static void Postfix(List<Pawn> __result)
        {
            __result.RemoveAll(ShieldRules.BeltAllowsEquippedWeapon);
        }
    }
}
