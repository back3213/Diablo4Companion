using D4Companion.Constants;
using D4Companion.Entities;

namespace D4Companion.Services;

public static class VeyraKeepRecommendation
{
    public static string Evaluate(ItemTooltipDescriptor item, SettingsD4 settings, List<AffixPreset> presets)
    {
        var name = settings.VeyraKeepPreset;
        if (!settings.IsVeyraCaptureEnabled || string.IsNullOrEmpty(name) ||
            name == settings.SelectedAffixPreset || settings.IsMultiBuildModeEnabled ||
            item.ItemType is not (ItemTypeConstants.Helm or ItemTypeConstants.Chest or ItemTypeConstants.Gloves
                or ItemTypeConstants.Pants or ItemTypeConstants.Boots or ItemTypeConstants.Amulet
                or ItemTypeConstants.Ring or ItemTypeConstants.Weapon or ItemTypeConstants.Ranged or ItemTypeConstants.Offhand))
            return string.Empty;

        var target = presets.Find(p => p.Name == name);
        if (target == null) return string.Empty;

        // Unique powers are identified independently of the active preset's marker color.
        // A different unique cannot become the target by rolling three similar stats.
        if (item.IsUniqueItem || item.ItemRarity is "Unique" or "MythicUnique" or "Mythic")
        {
            var power = item.OcrResultAspect;
            return item.IsUniqueItem && settings.IsUniqueDetectionEnabled &&
                   !string.IsNullOrEmpty(power.AffixId) && power.TextClean.Any(char.IsLetter) &&
                   target.ItemUniques.Exists(u => u.Id == power.AffixId) ? name : string.Empty;
        }

        // Count distinct rolled stats for this slot. The OCR work can finish out of order.
        var matches = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in item.OcrResultAffixes)
        {
            if ((uint)row.AreaIndex >= (uint)item.ItemAffixAreas.Count ||
                item.ItemAffixAreas[row.AreaIndex].AffixType is not (AffixTypeConstants.Normal or AffixTypeConstants.Greater))
                continue;
            var id = row.OcrResult.AffixId;
            if (string.IsNullOrEmpty(id) || !row.OcrResult.TextClean.Any(char.IsLetter)) continue;
            if (target.ItemAffixes.Exists(a => a.Id == id && !a.IsImplicit && !a.IsTempered &&
                (a.Type == item.ItemType || a.IsAnyType)) && matches.Add(id) && matches.Count >= 3)
                return name;
        }
        return string.Empty;
    }
}
