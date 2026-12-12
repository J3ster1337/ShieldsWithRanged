using System.Collections.Generic;
using RimWorld;
using Verse;

namespace ShieldsWithRanged
{
    // A named group of weapons, filled in by Defs/WeaponPresetDefs.xml.
    public sealed class WeaponPresetDef : Def
    {
        // Plain names rather than def references, so weapons from mods that are not loaded cause no errors.
        public List<string> weaponDefNames = new List<string>();

        internal IEnumerable<ThingDef> LoadedWeapons()
        {
            foreach (string name in weaponDefNames)
            {
                ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(name);
                if (def != null && def.IsRangedWeapon)
                    yield return def;
            }
        }
    }

    [DefOf]
    internal static class WeaponPresetDefOf
    {
#pragma warning disable CS0649 // Assigned by the game.
        public static WeaponPresetDef SWR_Bows;
        public static WeaponPresetDef SWR_Grenades;
#pragma warning restore CS0649

        static WeaponPresetDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(WeaponPresetDefOf));
        }
    }
}
