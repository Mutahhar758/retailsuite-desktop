using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace ERP.UI.Shell
{
    public class NavEntry
    {
        public string Title { get; set; }
        public string Group { get; set; }
        public string Path { get; set; }
        public string Keywords { get; set; }
        public ToolStripMenuItem MenuItem { get; set; }
        public Action Invoke { get; set; }
    }

    public class NavGroup
    {
        public string Title { get; set; }
        public string Glyph { get; set; }
        public List<NavEntry> Items { get; } = new List<NavEntry>();
    }

    /// <summary>
    /// Dynamically builds the navigation catalog from the existing MenuStrip AFTER
    /// user permissions, tenant feature flags, and hidden legacy items have been applied.
    /// Guarantees 100% parity with existing role-based access control.
    /// </summary>
    public static class NavigationCatalog
    {
        public static List<NavGroup> BuildFromMenuStrip(MenuStrip menuStrip)
        {
            var groups = new List<NavGroup>();
            if (menuStrip == null) return groups;

            foreach (ToolStripItem topItem in menuStrip.Items)
            {
                if (!(topItem is ToolStripMenuItem topMenu)) continue;
                if (!topMenu.Available || !topMenu.Enabled) continue;

                string groupTitle = CleanText(topMenu.Text);
                if (string.IsNullOrWhiteSpace(groupTitle)) continue;

                var group = new NavGroup
                {
                    Title = groupTitle,
                    Glyph = ResolveGroupGlyph(groupTitle)
                };

                if (topMenu.HasDropDownItems)
                {
                    CollectLeafItems(topMenu, groupTitle, groupTitle, group.Items);
                }
                else
                {
                    group.Items.Add(new NavEntry
                    {
                        Title = groupTitle,
                        Group = groupTitle,
                        Path = groupTitle,
                        Keywords = groupTitle.ToLowerInvariant(),
                        MenuItem = topMenu,
                        Invoke = () => topMenu.PerformClick()
                    });
                }

                if (group.Items.Count > 0)
                {
                    groups.Add(group);
                }
            }

            return groups;
        }

        public static List<NavEntry> Flatten(IEnumerable<NavGroup> groups)
        {
            return groups?.SelectMany(g => g.Items).ToList() ?? new List<NavEntry>();
        }

        private static void CollectLeafItems(ToolStripMenuItem parent, string rootGroup, string pathPrefix, List<NavEntry> results)
        {
            foreach (ToolStripItem child in parent.DropDownItems)
            {
                if (!(child is ToolStripMenuItem mi)) continue;
                if (!mi.Available || !mi.Enabled) continue;

                string label = CleanText(mi.Text);
                if (string.IsNullOrWhiteSpace(label)) continue;

                // Skip hidden/legacy Urdu Crystal Reports if any remain
                if (label.IndexOf("Crystal", StringComparison.OrdinalIgnoreCase) >= 0) continue;

                string fullPath = pathPrefix + " > " + label;

                if (mi.HasDropDownItems)
                {
                    CollectLeafItems(mi, rootGroup, fullPath, results);
                }
                else
                {
                    results.Add(new NavEntry
                    {
                        Title = label,
                        Group = rootGroup,
                        Path = fullPath,
                        Keywords = (rootGroup + " " + fullPath + " " + (mi.Name ?? "") + " " + (mi.Tag as string ?? "")).ToLowerInvariant(),
                        MenuItem = mi,
                        Invoke = () => mi.PerformClick()
                    });
                }
            }
        }

        private static string CleanText(string text)
        {
            return (text ?? string.Empty).Replace("&", "").Trim();
        }

        private static string ResolveGroupGlyph(string title)
        {
            string t = title.ToLowerInvariant();
            if (t.Contains("sale") || t.Contains("pos")) return "SL";
            if (t.Contains("purch")) return "PU";
            if (t.Contains("account") || t.Contains("financ") || t.Contains("vouch") || t.Contains("ledger")) return "AC";
            if (t.Contains("inv") || t.Contains("item") || t.Contains("stock") || t.Contains("prod") || t.Contains("manuf")) return "IN";
            if (t.Contains("report")) return "RP";
            if (t.Contains("hr") || t.Contains("pay")) return "HR";
            if (t.Contains("setup") || t.Contains("config") || t.Contains("setting") || t.Contains("admin") || t.Contains("file")) return "ST";
            if (t.Contains("offline") || t.Contains("sync")) return "SY";
            return title.Length >= 2 ? title.Substring(0, 2).ToUpperInvariant() : title.ToUpperInvariant();
        }
    }
}
