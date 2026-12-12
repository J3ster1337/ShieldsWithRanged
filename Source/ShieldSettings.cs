using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ShieldsWithRanged
{
    public sealed class ShieldSettings : ModSettings
    {
        private HashSet<string> allowedDefNames = new HashSet<string>(StringComparer.Ordinal);
        private bool defaultsInitialized;

        // Used by the settings view to rebuild its lists only when something changes.
        internal int Revision { get; private set; }

        internal bool IsAllowed(ThingDef weapon)
        {
            return weapon != null && weapon.IsRangedWeapon && allowedDefNames.Contains(weapon.defName);
        }

        internal bool SetAllowed(ThingDef weapon, bool value)
        {
            if (weapon == null || !weapon.IsRangedWeapon)
                return false;
            bool changed = value ? allowedDefNames.Add(weapon.defName) : allowedDefNames.Remove(weapon.defName);
            if (changed) Revision++;
            return changed;
        }

        internal bool SetAllowed(IEnumerable<ThingDef> weapons, bool value)
        {
            bool changed = false;
            foreach (ThingDef weapon in weapons)
                changed |= SetAllowed(weapon, value);
            return changed;
        }

        internal bool AddPreset(WeaponPresetDef preset)
        {
            return SetAllowed(preset.LoadedWeapons(), true);
        }

        internal bool EnsureDefaults()
        {
            if (defaultsInitialized) return false;
            AddPreset(WeaponPresetDefOf.SWR_Bows);
            AddPreset(WeaponPresetDefOf.SWR_Grenades);
            defaultsInitialized = true;
            return true;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            // Strings survive temporarily disabled mods. Missing definitions never cause load errors.
            List<string> names = allowedDefNames.OrderBy(name => name, StringComparer.Ordinal).ToList();
            Scribe_Collections.Look(ref names, "allowedWeaponDefNames", LookMode.Value);
            Scribe_Values.Look(ref defaultsInitialized, "defaultsInitialized", false);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                allowedDefNames = new HashSet<string>((names ?? new List<string>())
                    .Where(name => !string.IsNullOrEmpty(name)), StringComparer.Ordinal);
                Revision++;
            }
        }
    }
}
