using RimWorld;
using Verse;

namespace ShieldsWithRanged
{
    internal static class ShieldRules
    {
        internal static bool IsVanillaBelt(ThingDef def)
        {
            return def != null && def == ThingDefOf.Apparel_ShieldBelt;
        }

        internal static bool AllowsWeapon(ThingDef def)
        {
            return ShieldsWithRangedMod.Settings?.IsAllowed(def) == true;
        }

        internal static bool BeltAllowsEquippedWeapon(Pawn pawn)
        {
            if (!AllowsWeapon(pawn?.equipment?.Primary?.def) || pawn.apparel == null)
                return false;

            bool wearsVanillaBelt = false;
            foreach (Apparel apparel in pawn.apparel.WornApparel)
            {
                if (IsVanillaBelt(apparel.def))
                    wearsVanillaBelt = true;
                else if (apparel.def.IsShieldThatBlocksRanged)
                    return false; // Another shield still blocks firing; retain its warning and hunting restriction.
            }
            return wearsVanillaBelt;
        }
    }
}
