using HarmonyLib;
using UnityEngine;
using Verse;

namespace ShieldsWithRanged
{
    public sealed class ShieldsWithRangedMod : Mod
    {
        internal static ShieldSettings Settings { get; private set; }
        private WeaponSettingsView view;

        public ShieldsWithRangedMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<ShieldSettings>();
            new Harmony("jester.shieldswithranged").PatchAll(typeof(ShieldsWithRangedMod).Assembly);
            LongEventHandler.ExecuteWhenFinished(() =>
            {
                // Definitions are available only after the game's loading event finishes.
                if (Settings.EnsureDefaults()) WriteSettings();
            });
        }

        public override string SettingsCategory() => "SWR_Name".Translate();

        public override void DoSettingsWindowContents(Rect inRect)
        {
            view ??= new WeaponSettingsView(Settings, WriteSettings);
            view.Draw(inRect);
        }
    }
}
