using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PengingatSholat
{
    public enum TrayCommand
    {
        OpenSchedule,
        TestAdhan,
        MuteOneHour,
        MuteTwoHours,
        MuteUntilTomorrow,
        Unmute,
        AlwaysVisible,
        OpenSettings,
        Exit,
    }

    public class TrayIcon : IDisposable
    {
        private readonly NotifyIcon icon = new NotifyIcon();
        private readonly ContextMenuStrip menu = new ContextMenuStrip();
        private readonly ToolStripMenuItem muteMenu = new ToolStripMenuItem("Mute");
        private readonly ToolStripItem unmuteItem;
        private readonly ToolStripMenuItem alwaysVisibleItem;
        private Prayer? shownPrayer;

        public event EventHandler Clicked;
        public event EventHandler<TrayCommand> CommandSelected;

        public TrayIcon()
        {
            AddItem(menu.Items, "Today's schedule", TrayCommand.OpenSchedule);
            AddItem(menu.Items, "Test adhan", TrayCommand.TestAdhan);

            menu.Items.Add(muteMenu);
            AddItem(muteMenu.DropDownItems, "1 hour", TrayCommand.MuteOneHour);
            AddItem(muteMenu.DropDownItems, "2 hours", TrayCommand.MuteTwoHours);
            AddItem(muteMenu.DropDownItems, "Until tomorrow", TrayCommand.MuteUntilTomorrow);
            unmuteItem = AddItem(menu.Items, "Unmute", TrayCommand.Unmute);

            alwaysVisibleItem = AddItem(
                menu.Items,
                "Always show on screen",
                TrayCommand.AlwaysVisible
            );
            AddItem(menu.Items, "Settings", TrayCommand.OpenSettings);
            menu.Items.Add(new ToolStripSeparator());
            AddItem(menu.Items, "Exit", TrayCommand.Exit);

            icon.ContextMenuStrip = menu;
            icon.MouseClick += OnIconClicked;
        }

        public void UpdateMenu(bool isMuted, bool alwaysVisible)
        {
            muteMenu.Checked = isMuted;
            unmuteItem.Visible = isMuted;
            alwaysVisibleItem.Checked = alwaysVisible;
        }

        private ToolStripMenuItem AddItem(
            ToolStripItemCollection items,
            string text,
            TrayCommand command
        )
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text);
            item.Click += (s, e) => CommandSelected?.Invoke(this, command);
            items.Add(item);

            return item;
        }

        public void SetPrayer(Prayer prayer, string text)
        {
            if (shownPrayer != prayer)
            {
                ChangeImage(prayer);
                shownPrayer = prayer;
            }

            icon.Text = text.Length > 63 ? text.Substring(0, 63) : text;
            icon.Visible = true;
        }

        public void Dispose()
        {
            icon.Visible = false;
            icon.Icon?.Dispose();
            icon.Dispose();
            menu.Dispose();
        }

        private void OnIconClicked(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Clicked?.Invoke(this, EventArgs.Empty);
            }
        }

        private void ChangeImage(Prayer prayer)
        {
            Icon oldIcon = icon.Icon;

            using (
                Bitmap image = IslandPainter.DrawTrayIcon(
                    prayer,
                    SystemInformation.SmallIconSize.Width
                )
            )
            {
                IntPtr handle = image.GetHicon();

                using (Icon temporary = Icon.FromHandle(handle))
                {
                    icon.Icon = (Icon)temporary.Clone();
                }

                DestroyIcon(handle);
            }

            oldIcon?.Dispose();
        }

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr icon);
    }
}
