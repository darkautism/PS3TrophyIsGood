using System;
using System.Collections;
using System.Globalization;
using System.Windows.Forms;

namespace PS3TrophyIsGood
{
    public sealed class TrophyListViewSorter : IComparer
    {
        private readonly string _dateFormat;
        private readonly string _yesText;
        private readonly CultureInfo _culture;

        public int SortColumn { get; private set; }
        public SortOrder Order { get; private set; }

        public TrophyListViewSorter(string dateFormat, string yesText, CultureInfo culture)
        {
            _dateFormat = dateFormat ?? string.Empty;
            _yesText = yesText ?? "yes";
            _culture = culture ?? CultureInfo.CurrentCulture;
            SortColumn = -1;
            Order = SortOrder.None;
        }

        public void ToggleColumn(int column)
        {
            if (column != SortColumn || Order == SortOrder.None)
            {
                SortColumn = column;
                Order = SortOrder.Ascending;
            }
            else if (Order == SortOrder.Ascending)
            {
                Order = SortOrder.Descending;
            }
            else
            {
                SortColumn = -1;
                Order = SortOrder.None;
            }
        }

        public void Reset()
        {
            SortColumn = -1;
            Order = SortOrder.None;
        }

        public int Compare(object x, object y)
        {
            ListViewItem itemX = x as ListViewItem;
            ListViewItem itemY = y as ListViewItem;

            if (ReferenceEquals(itemX, itemY))
                return 0;
            if (itemX == null)
                return -1;
            if (itemY == null)
                return 1;

            // ImageIndex matches the PS3 XMB trophy ID order populated in MainAPP.RefreshComponents.
            if (Order == SortOrder.None || SortColumn < 0)
                return itemX.ImageIndex.CompareTo(itemY.ImageIndex);

            int direction = (Order == SortOrder.Descending) ? -1 : 1;
            string textX = GetSubItemText(itemX, SortColumn);
            string textY = GetSubItemText(itemY, SortColumn);
            int result;

            switch (SortColumn)
            {
                case 2:
                    result = CompareTrophyType(textX, textY, direction);
                    break;
                case 3:
                case 4:
                case 5:
                    result = IsYes(textX).CompareTo(IsYes(textY)) * direction;
                    break;
                case 6:
                    result = CompareDate(textX, textY, direction);
                    break;
                case 7:
                    result = CompareGroup(textX, textY, direction);
                    break;
                case 0:
                case 1:
                default:
                    result = string.Compare(textX, textY, true, _culture) * direction;
                    break;
            }

            if (result == 0)
                return itemX.ImageIndex.CompareTo(itemY.ImageIndex);

            return result;
        }

        private static string GetSubItemText(ListViewItem item, int column)
        {
            if (column < 0 || column >= item.SubItems.Count)
                return string.Empty;
            return item.SubItems[column].Text ?? string.Empty;
        }

        private int CompareTrophyType(string textX, string textY, int direction)
        {
            int rankX = GetTrophyTypeRank(textX);
            int rankY = GetTrophyTypeRank(textY);

            if (rankX != rankY)
                return rankX.CompareTo(rankY) * direction;
            if (rankX == 0)
                return string.Compare(textX, textY, true, _culture) * direction;

            return 0;
        }

        private static int GetTrophyTypeRank(string text)
        {
            string normalized = (text ?? string.Empty).Trim().ToUpperInvariant();
            switch (normalized)
            {
                case "B":
                case "BRONZE":
                    return 1;
                case "S":
                case "SILVER":
                    return 2;
                case "G":
                case "GOLD":
                    return 3;
                case "P":
                case "PLATINUM":
                    return 4;
                default:
                    return 0;
            }
        }

        private bool IsYes(string text)
        {
            string trimmed = (text ?? string.Empty).Trim();
            return _culture.CompareInfo.Compare(trimmed, _yesText, CompareOptions.IgnoreCase) == 0;
        }

        private int CompareDate(string textX, string textY, int direction)
        {
            DateTime dtX;
            DateTime dtY;
            bool hasX = TryParseDate(textX, out dtX);
            bool hasY = TryParseDate(textY, out dtY);

            // Keep unearned trophies pinned at the bottom regardless of sort direction.
            if (hasX && !hasY)
                return -1;
            if (!hasX && hasY)
                return 1;
            if (hasX && hasY)
                return DateTime.Compare(dtX, dtY) * direction;

            return 0;
        }

        private bool TryParseDate(string text, out DateTime result)
        {
            result = DateTime.MinValue;
            string trimmed = (text ?? string.Empty).Trim();
            if (trimmed.Length == 0)
                return false;

            if (_dateFormat.Length > 0 &&
                DateTime.TryParseExact(trimmed, _dateFormat, _culture, DateTimeStyles.AllowWhiteSpaces, out result))
            {
                return true;
            }

            if (DateTime.TryParse(trimmed, _culture, DateTimeStyles.AllowWhiteSpaces, out result))
                return true;

            if (DateTime.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out result))
                return true;

            return false;
        }

        private int CompareGroup(string textX, string textY, int direction)
        {
            int groupX;
            int groupY;
            bool knownX = TryGetGroupRank(textX, out groupX);
            bool knownY = TryGetGroupRank(textY, out groupY);

            if (knownX && !knownY)
                return -1;
            if (!knownX && knownY)
                return 1;
            if (knownX && knownY)
                return groupX.CompareTo(groupY) * direction;

            return string.Compare(textX, textY, true, _culture) * direction;
        }

        private static bool TryGetGroupRank(string text, out int rank)
        {
            rank = -1;
            string trimmed = (text ?? string.Empty).Trim();
            if (string.Equals(trimmed, "BaseGame", StringComparison.OrdinalIgnoreCase))
            {
                rank = 0;
                return true;
            }

            if (trimmed.StartsWith("DLC", StringComparison.OrdinalIgnoreCase))
            {
                int dlcNumber;
                if (int.TryParse(trimmed.Substring(3), NumberStyles.None, CultureInfo.InvariantCulture, out dlcNumber))
                {
                    rank = dlcNumber;
                    return true;
                }
            }

            return false;
        }
    }
}
