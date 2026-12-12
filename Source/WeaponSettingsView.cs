using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace ShieldsWithRanged
{
    // Settings window: two searchable weapon lists (available and allowed) with buttons to move between them.
    internal sealed class WeaponSettingsView
    {
        private const float RowHeight = 34f;
        private const float ButtonHeight = 34f;
        private const float ArrowColumnWidth = 64f;
        private const float HelpHeight = 48f;

        private readonly ShieldSettings settings;
        private readonly Action save;
        private readonly List<WeaponEntry> catalog;
        private readonly string bowsTip;
        private readonly string grenadesTip;
        private readonly List<WeaponEntry> available = new List<WeaponEntry>();
        private readonly List<WeaponEntry> allowed = new List<WeaponEntry>();
        private string search = "";
        private string cachedSearch;
        private int cachedRevision = -1;
        private int availableTotal;
        private int allowedTotal;
        private ThingDef availableSelection;
        private ThingDef allowedSelection;
        private Vector2 availableScroll;
        private Vector2 allowedScroll;

        private string Query => search.Trim();

        internal WeaponSettingsView(ShieldSettings settings, Action save)
        {
            this.settings = settings;
            this.save = save;
            bowsTip = BuildPresetTip(WeaponPresetDefOf.SWR_Bows);
            grenadesTip = BuildPresetTip(WeaponPresetDefOf.SWR_Grenades);
            catalog = DefDatabase<ThingDef>.AllDefsListForReading
                .Where(def => def.IsRangedWeapon)
                .Select(def => new WeaponEntry(def))
                .OrderBy(entry => entry.Label, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(entry => entry.Def.defName, StringComparer.Ordinal)
                .ToList();
        }

        internal void Draw(Rect rect)
        {
            GameFont oldFont = Text.Font;
            TextAnchor oldAnchor = Text.Anchor;
            bool oldWrap = Text.WordWrap;
            Color oldColor = GUI.color;
            bool oldEnabled = GUI.enabled;
            try
            {
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;
                Text.WordWrap = false;

                DrawPresetButtons(rect);
                DrawSearchBar(rect);
                RefreshLists();
                DrawLists(rect, oldEnabled);

                Text.WordWrap = true;
                Widgets.Label(new Rect(rect.x, rect.yMax - HelpHeight, rect.width, HelpHeight), "SWR_Help".Translate());
            }
            finally
            {
                Text.Font = oldFont;
                Text.Anchor = oldAnchor;
                Text.WordWrap = oldWrap;
                GUI.color = oldColor;
                GUI.enabled = oldEnabled;
            }
        }

        private void DrawPresetButtons(Rect rect)
        {
            const float gap = 12f;
            float width = (rect.width - gap) / 2f;
            DrawPresetButton(new Rect(rect.x, rect.y, width, ButtonHeight),
                "SWR_SelectBows", WeaponPresetDefOf.SWR_Bows, bowsTip);
            DrawPresetButton(new Rect(rect.x + width + gap, rect.y, width, ButtonHeight),
                "SWR_SelectGrenades", WeaponPresetDefOf.SWR_Grenades, grenadesTip);
        }

        private void DrawPresetButton(Rect rect, string labelKey, WeaponPresetDef preset, string tip)
        {
            if (Widgets.ButtonText(rect, labelKey.Translate()))
                SaveIfChanged(settings.AddPreset(preset));
            TooltipHandler.TipRegion(rect, tip);
        }

        private void DrawSearchBar(Rect rect)
        {
            float y = rect.y + 46f;
            Widgets.Label(new Rect(rect.x, y + 3f, 65f, 28f), "SWR_Search".Translate());
            string newSearch = Widgets.TextField(new Rect(rect.x + 68f, y, rect.width - 108f, 30f), search);
            if (Widgets.ButtonText(new Rect(rect.xMax - 32f, y, 32f, 30f), "×")) newSearch = "";
            if (search != newSearch)
            {
                search = newSearch;
                availableScroll = allowedScroll = Vector2.zero;
            }
        }

        private void DrawLists(Rect rect, bool enabled)
        {
            float columnWidth = (rect.width - ArrowColumnWidth) / 2f;
            float allowedX = rect.xMax - columnWidth;
            float headingY = rect.y + 88f;
            Widgets.Label(new Rect(rect.x, headingY, columnWidth, 26f),
                "SWR_AvailableHeading".Translate(CountText(available.Count, availableTotal)));
            Widgets.Label(new Rect(allowedX, headingY, columnWidth, 26f),
                "SWR_AllowedHeading".Translate(CountText(allowed.Count, allowedTotal)));

            float listY = headingY + 30f;
            float listHeight = Mathf.Max(60f, rect.yMax - listY - HelpHeight - 10f);
            DrawList(new Rect(rect.x, listY, columnWidth, listHeight),
                available, ref availableScroll, ref availableSelection);
            DrawList(new Rect(allowedX, listY, columnWidth, listHeight),
                allowed, ref allowedScroll, ref allowedSelection);

            DrawMoveButtons(rect.x + columnWidth + 10f, listY + listHeight / 2f - 92f, enabled);
        }

        // From top to bottom: >>, >, <, <<.
        private void DrawMoveButtons(float x, float y, bool enabled)
        {
            const float spacing = 50f;
            const float width = ArrowColumnWidth - 20f;
            Rect addAllButton = new Rect(x, y, width, ButtonHeight);
            Rect addButton = new Rect(x, y + spacing, width, ButtonHeight);
            Rect removeButton = new Rect(x, y + spacing * 2f, width, ButtonHeight);
            Rect removeAllButton = new Rect(x, y + spacing * 3f, width, ButtonHeight);

            GUI.enabled = enabled && availableSelection != null;
            if (Widgets.ButtonText(addButton, ">"))
                MoveSelection(ref availableSelection, ref allowedSelection, true);
            GUI.enabled = enabled && available.Count > 0;
            if (Widgets.ButtonText(addAllButton, ">>"))
                MoveListed(available, true);
            GUI.enabled = enabled && allowedSelection != null;
            if (Widgets.ButtonText(removeButton, "<"))
                MoveSelection(ref allowedSelection, ref availableSelection, false);
            GUI.enabled = enabled && allowed.Count > 0;
            if (Widgets.ButtonText(removeAllButton, "<<"))
                MoveListed(allowed, false);
            GUI.enabled = enabled;

            TooltipHandler.TipRegion(addAllButton, "SWR_AddAllTip".Translate());
            TooltipHandler.TipRegion(removeAllButton, "SWR_RemoveAllTip".Translate());
        }

        private void MoveSelection(ref ThingDef source, ref ThingDef destination, bool allow)
        {
            ThingDef moved = source;
            SaveIfChanged(settings.SetAllowed(moved, allow));
            source = null;
            destination = moved;
        }

        // Takes the visible list, so an active search limits what is moved.
        private void MoveListed(List<WeaponEntry> entries, bool allow)
        {
            SaveIfChanged(settings.SetAllowed(entries.Select(entry => entry.Def), allow));
        }

        private void SaveIfChanged(bool changed)
        {
            if (changed) save(); // One disk write per actual change, never per GUI frame.
        }

        // "matches/total" only while searching; otherwise the two numbers are always equal.
        private string CountText(int shown, int total)
        {
            return Query.Length == 0 ? total.ToString() : shown + "/" + total;
        }

        private void RefreshLists()
        {
            if (cachedRevision == settings.Revision && cachedSearch == search) return;
            available.Clear();
            allowed.Clear();
            availableTotal = allowedTotal = 0;
            string query = Query;
            foreach (WeaponEntry entry in catalog)
            {
                bool isAllowed = settings.IsAllowed(entry.Def);
                if (isAllowed) allowedTotal++; else availableTotal++;
                if (query.Length == 0 || entry.Description.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                    (isAllowed ? allowed : available).Add(entry);
            }
            availableSelection = KeepOrFirst(available, availableSelection);
            allowedSelection = KeepOrFirst(allowed, allowedSelection);
            cachedSearch = search;
            cachedRevision = settings.Revision;
        }

        // A non-empty list always has a selection; fall back to its first item.
        private static ThingDef KeepOrFirst(List<WeaponEntry> entries, ThingDef selection)
        {
            return entries.Any(entry => entry.Def == selection) ? selection : entries.FirstOrDefault()?.Def;
        }

        private static void DrawList(Rect rect, List<WeaponEntry> entries, ref Vector2 scroll, ref ThingDef selection)
        {
            Widgets.DrawMenuSection(rect);
            Rect viewport = rect.ContractedBy(4f);
            float contentHeight = Mathf.Max(viewport.height, entries.Count * RowHeight);
            scroll.y = Mathf.Clamp(scroll.y, 0f, Mathf.Max(0f, contentHeight - viewport.height));
            Rect content = new Rect(0f, 0f, viewport.width - 18f, contentHeight);
            Widgets.BeginScrollView(viewport, ref scroll, content);
            try
            {
                // Only draw visible rows, even when thousands of modded weapons are loaded.
                int first = Mathf.Max(0, Mathf.FloorToInt(scroll.y / RowHeight));
                int last = Mathf.Min(entries.Count, Mathf.CeilToInt((scroll.y + viewport.height) / RowHeight) + 1);
                for (int i = first; i < last; i++)
                    DrawRow(new Rect(0f, i * RowHeight, content.width, RowHeight - 2f), entries[i], ref selection);
                if (entries.Count == 0)
                    Widgets.Label(new Rect(8f, 8f, content.width - 16f, 30f), "SWR_NoMatches".Translate());
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }

        private static void DrawRow(Rect row, WeaponEntry entry, ref ThingDef selection)
        {
            if (selection == entry.Def) Widgets.DrawHighlightSelected(row);
            Widgets.DrawHighlightIfMouseover(row);
            Widgets.DefIcon(new Rect(3f, row.y + 2f, 28f, 28f), entry.Def);
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.LabelEllipses(new Rect(37f, row.y, row.width - 42f, row.height), entry.Label);
            Text.Anchor = TextAnchor.UpperLeft;
            TooltipHandler.TipRegion(row, entry.Description);
            if (Widgets.ButtonInvisible(row)) selection = entry.Def;
        }

        private static string BuildPresetTip(WeaponPresetDef preset)
        {
            return "SWR_PresetTip".Translate() + "\n" +
                string.Join("\n", preset.LoadedWeapons().Select(def => "• " + def.LabelCap));
        }

        private sealed class WeaponEntry
        {
            internal readonly ThingDef Def;
            internal readonly string Label;
            internal readonly string Description; // Label, defName and source mod: the tooltip and the search text.

            internal WeaponEntry(ThingDef def)
            {
                Def = def;
                Label = def.LabelCap.ToString();
                Description = Label + "\n" + def.defName + "\n" + (def.modContentPack?.Name ?? "");
            }
        }
    }
}
