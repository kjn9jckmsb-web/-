using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;

namespace DesktopPetProfiles
{
    internal sealed class PetRoster
    {
        private const string ResourcePrefix = "DesktopPet.Character.";
        private readonly Application application;
        private readonly Role[] roles;
        private Window active;
        private Role activeRole;

        internal PetRoster(Application application, Role[] roles)
        {
            this.application = application;
            this.roles = roles;
        }

        internal static void Run(Assembly entry)
        {
            Role[] roles = ReadRoles(entry);
            string mutexName = roles.Length > 1 ? @"Local\CharacterDesktopPets.Roster" : @"Local\CharacterDesktopPets." + roles[0].Id;
            bool firstInstance;
            using (var mutex = new Mutex(true, mutexName, out firstInstance))
            {
                if (!firstInstance) return;
                try
                {
                    var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                    var roster = new PetRoster(application, roles);
                    application.Startup += (sender, args) => roster.SwitchTo(roles[0]);
                    application.Run();
                }
                finally
                {
                    mutex.ReleaseMutex();
                }
            }
        }

        internal static Role[] ReadRoles(Assembly entry)
        {
            var roles = new List<Role> { ReadRole(entry) };
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { roles[0].Id };
            foreach (string resource in entry.GetManifestResourceNames())
            {
                if (!resource.StartsWith(ResourcePrefix, StringComparison.Ordinal)) continue;
                using (Stream stream = entry.GetManifestResourceStream(resource))
                using (var bytes = new MemoryStream())
                {
                    stream.CopyTo(bytes);
                    Role role = ReadRole(Assembly.Load(bytes.ToArray()));
                    if (!ids.Add(role.Id)) throw new InvalidDataException("Duplicate desktop pet ID: " + role.Id);
                    roles.Add(role);
                }
            }
            return roles.ToArray();
        }

        private static Role ReadRole(Assembly assembly)
        {
            Type entry = assembly.GetType("DesktopPetProfiles.CharacterEntry", true);
            return new Role((string)entry.GetField("Id").GetRawConstantValue(),
                (string)entry.GetField("Name").GetRawConstantValue(),
                (Func<Action, Window>)Delegate.CreateDelegate(typeof(Func<Action, Window>), entry.GetMethod("Create")));
        }

        internal void SwitchTo(Role role)
        {
            if (role == activeRole) return;
            Window old = active;
            Window next = null;
            try
            {
                next = role.Create(roles.Length > 1 ? (Action)PickRole : null);
                if (old != null) KeepPosition(old, next);
                next.Show();
            }
            catch (Exception error)
            {
                if (next != null) next.Close();
                if (old == null) throw;
                MessageBox.Show(old, "无法打开" + role.Name + "。\n" + error.GetBaseException().Message,
                    "切换角色", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            active = next;
            activeRole = role;
            application.MainWindow = next;
            next.Closed += (sender, args) =>
            {
                if (active == next) application.Shutdown();
            };
            if (old != null) old.Close();
        }

        private static void KeepPosition(Window old, Window next)
        {
            Rect work = WorkArea(old);
            next.Left = next.Width > work.Width ? work.Left + (work.Width - next.Width) / 2
                : Math.Max(work.Left, Math.Min(old.Left + old.ActualWidth - next.Width, work.Right - next.Width));
            next.Top = next.Height > work.Height ? work.Top
                : Math.Max(work.Top, Math.Min(old.Top + old.ActualHeight - next.Height, work.Bottom - next.Height));
        }

        private static Rect WorkArea(Window window)
        {
            var source = PresentationSource.FromVisual(window) as HwndSource;
            if (source == null) return SystemParameters.WorkArea;

            var info = new MonitorInfo { Size = Marshal.SizeOf(typeof(MonitorInfo)) };
            if (!GetMonitorInfo(MonitorFromWindow(source.Handle, 2), ref info)) return SystemParameters.WorkArea;
            var fromPixels = source.CompositionTarget.TransformFromDevice;
            return new Rect(fromPixels.Transform(new Point(info.Work.Left, info.Work.Top)),
                fromPixels.Transform(new Point(info.Work.Right, info.Work.Bottom)));
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect { internal int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MonitorInfo { internal int Size; internal NativeRect Monitor, Work; internal int Flags; }

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr window, uint flags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

        private void PickRole()
        {
            var rows = new ListBox { MinHeight = 62, MaxHeight = 210, Margin = new Thickness(0, 0, 0, 12) };
            foreach (Role role in roles)
            {
                var row = new ListBoxItem
                {
                    Content = role.Name + (role == activeRole ? "（当前）" : ""),
                    Tag = role, Padding = new Thickness(8, 6, 8, 6)
                };
                rows.Items.Add(row);
                if (role == activeRole) rows.SelectedItem = row;
            }
            var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            actions.Children.Add(new Button { Content = "取消", IsCancel = true, MinWidth = 64, Margin = new Thickness(0, 0, 8, 0) });
            var apply = new Button { Content = "切换", IsDefault = true, MinWidth = 64, IsEnabled = false };
            actions.Children.Add(apply);
            var panel = new StackPanel { Margin = new Thickness(16) };
            panel.Children.Add(rows);
            panel.Children.Add(actions);
            var dialog = new Window
            {
                Owner = active, Content = panel, Title = "切换角色", Width = 286, SizeToContent = SizeToContent.Height,
                ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, Topmost = true,
                WindowStartupLocation = WindowStartupLocation.CenterScreen
            };
            rows.SelectionChanged += (sender, args) =>
                apply.IsEnabled = rows.SelectedItem is ListBoxItem && ((ListBoxItem)rows.SelectedItem).Tag != activeRole;
            apply.Click += (sender, args) => dialog.DialogResult = true;
            rows.MouseDoubleClick += (sender, args) => { if (apply.IsEnabled) dialog.DialogResult = true; };
            if (dialog.ShowDialog() == true) SwitchTo((Role)((ListBoxItem)rows.SelectedItem).Tag);
        }

        internal sealed class Role
        {
            internal readonly string Id, Name;
            internal readonly Func<Action, Window> Create;

            internal Role(string id, string name, Func<Action, Window> create)
            {
                Id = id;
                Name = name;
                Create = create;
            }
        }
    }
}
