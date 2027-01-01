using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PS3TrophyIsGood
{
    public partial class MainAPP
    {
        private const int LVM_GETHEADER = 0x101F;
        private const int HDM_GETITEMW = 0x120B;
        private const int HDM_SETITEMW = 0x120C;
        private const uint HDI_FORMAT = 0x0004;
        private const int HDF_SORTDOWN = 0x0200;
        private const int HDF_SORTUP = 0x0400;

        [StructLayout(LayoutKind.Sequential)]
        private struct HDITEM
        {
            public uint mask;
            public int cxy;
            public IntPtr pszText;
            public IntPtr hbm;
            public int cchTextMax;
            public int fmt;
            public IntPtr lParam;
            public int iImage;
            public int iOrder;
            public uint type;
            public IntPtr pvFilter;
            public uint state;
        }

        [DllImport("user32.dll", EntryPoint = "SendMessageW")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", EntryPoint = "SendMessageW")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, ref HDITEM lParam);

        private TrophyListViewSorter trophyListViewSorter;

        private void InitializeColumnSorting()
        {
            trophyListViewSorter = new TrophyListViewSorter(
                Properties.strings.DateFormatString,
                Properties.strings.yes,
                CultureInfo.CurrentCulture
            );
            listViewEx1.ColumnClick += listViewEx1_ColumnClick;
        }

        private void listViewEx1_ColumnClick(object sender, ColumnClickEventArgs e)
        {
            if (!isOpen || listViewEx1.Items.Count == 0 || trophyListViewSorter == null)
                return;

            if (listViewEx1.IsEditing)
                listViewEx1.EndEditing(true);

            trophyListViewSorter.ToggleColumn(e.Column);

            listViewEx1.BeginUpdate();
            try
            {
                // Assigning ListViewItemSorter triggers a sort automatically when the reference changes.
                if (!ReferenceEquals(listViewEx1.ListViewItemSorter, trophyListViewSorter))
                    listViewEx1.ListViewItemSorter = trophyListViewSorter;
                else
                    listViewEx1.Sort();

                if (trophyListViewSorter.Order == SortOrder.None)
                    listViewEx1.ListViewItemSorter = null;
            }
            finally
            {
                listViewEx1.EndUpdate();
            }

            UpdateColumnSortArrows(listViewEx1, trophyListViewSorter.SortColumn, trophyListViewSorter.Order);
        }

        private void SuspendColumnSortForPopulate()
        {
            listViewEx1.ListViewItemSorter = null;
        }

        private void ReapplyColumnSortAfterPopulate()
        {
            if (trophyListViewSorter == null || trophyListViewSorter.Order == SortOrder.None)
            {
                UpdateColumnSortArrows(listViewEx1, -1, SortOrder.None);
                return;
            }

            if (!ReferenceEquals(listViewEx1.ListViewItemSorter, trophyListViewSorter))
                listViewEx1.ListViewItemSorter = trophyListViewSorter;
            else
                listViewEx1.Sort();

            UpdateColumnSortArrows(listViewEx1, trophyListViewSorter.SortColumn, trophyListViewSorter.Order);
        }

        private void ResetColumnSort()
        {
            if (trophyListViewSorter != null)
                trophyListViewSorter.Reset();

            listViewEx1.ListViewItemSorter = null;
            UpdateColumnSortArrows(listViewEx1, -1, SortOrder.None);
        }

        private static void UpdateColumnSortArrows(ListView listView, int sortColumn, SortOrder order)
        {
            if (listView == null || !listView.IsHandleCreated)
                return;

            IntPtr headerHandle = SendMessage(listView.Handle, LVM_GETHEADER, IntPtr.Zero, IntPtr.Zero);
            if (headerHandle == IntPtr.Zero)
                return;

            for (int i = 0; i < listView.Columns.Count; i++)
            {
                HDITEM item = new HDITEM();
                item.mask = HDI_FORMAT;
                if (SendMessage(headerHandle, HDM_GETITEMW, new IntPtr(i), ref item) == IntPtr.Zero)
                    continue;

                item.fmt &= ~(HDF_SORTUP | HDF_SORTDOWN);
                if (i == sortColumn)
                {
                    if (order == SortOrder.Ascending)
                        item.fmt |= HDF_SORTUP;
                    else if (order == SortOrder.Descending)
                        item.fmt |= HDF_SORTDOWN;
                }

                SendMessage(headerHandle, HDM_SETITEMW, new IntPtr(i), ref item);
            }
        }
    }
}
