// The tray icon's flyout and the welcome window (WPF, XAML parsed at run time so no SDK is needed).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace PitchTap
{
    static class Theme
    {
        public static bool? Force; // for rendering screenshots

        public static bool Dark
        {
            get
            {
                if (Force != null) return Force.Value;
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                    return k != null && (int)k.GetValue("AppsUseLightTheme", 1) == 0;
            }
        }

        public static T Load<T>(string xaml) where T : FrameworkElement
        {
            var root = (T)XamlReader.Parse(xaml);
            bool dark = Dark;
            Set(root, "Bg", dark ? "#202124" : "#F7F7F8");
            Set(root, "Fg", dark ? "#F2F2F3" : "#1C1C1E");
            Set(root, "Sub", dark ? "#A9A9AF" : "#62626A");
            Set(root, "CardBg", dark ? "#2C2D31" : "#FFFFFF");
            Set(root, "Line", dark ? "#44464C" : "#D8D8DD");
            Set(root, "Amber", "#F5A84D");
            return root;
        }

        static void Set(FrameworkElement e, string key, string color)
        {
            e.Resources[key] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        }

        // Plain flat controls that follow the palette; the stock WPF ones stay light in dark mode.
        public const string Styles = @"
<Style TargetType='TextBlock'><Setter Property='TextWrapping' Value='Wrap'/></Style>
<Style TargetType='Button'>
  <Setter Property='Foreground' Value='{DynamicResource Fg}'/><Setter Property='Background' Value='{DynamicResource CardBg}'/>
  <Setter Property='Cursor' Value='Hand'/><Setter Property='Padding' Value='8,3'/>
  <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
    <Border x:Name='b' Background='{TemplateBinding Background}' BorderBrush='{DynamicResource Line}' BorderThickness='1' CornerRadius='8' Padding='{TemplateBinding Padding}'>
      <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
    <ControlTemplate.Triggers>
      <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='{DynamicResource Amber}'/></Trigger>
      <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='{DynamicResource Amber}'/><Setter TargetName='b' Property='BorderThickness' Value='2'/></Trigger>
      <Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='0.45'/></Trigger>
    </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
</Style>
<Style x:Key='Switch' TargetType='CheckBox'>
  <Setter Property='Cursor' Value='Hand'/>
  <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='CheckBox'>
    <Border x:Name='track' Width='42' Height='22' CornerRadius='11' Background='{DynamicResource Line}' BorderThickness='1' BorderBrush='Transparent'>
      <Ellipse x:Name='knob' Width='16' Height='16' Fill='White' HorizontalAlignment='Left' Margin='2,0'/></Border>
    <ControlTemplate.Triggers>
      <Trigger Property='IsChecked' Value='True'><Setter TargetName='track' Property='Background' Value='#2FA862'/><Setter TargetName='knob' Property='HorizontalAlignment' Value='Right'/></Trigger>
      <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='track' Property='BorderBrush' Value='{DynamicResource Amber}'/></Trigger>
    </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
</Style>
<Style x:Key='Card' TargetType='Border'>
  <Setter Property='Background' Value='{DynamicResource CardBg}'/><Setter Property='CornerRadius' Value='10'/>
  <Setter Property='Padding' Value='10'/><Setter Property='Margin' Value='0,8,0,0'/>
</Style>";
    }

    class Flyout
    {
        const string Xaml = @"
<Border xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
        Width='320' Background='{DynamicResource Bg}' BorderBrush='{DynamicResource Line}' BorderThickness='1' Padding='14'
        TextElement.Foreground='{DynamicResource Fg}' TextElement.FontFamily='Segoe UI' TextElement.FontSize='13'>
 <Border.Resources>STYLES</Border.Resources>
 <StackPanel>
  <DockPanel>
    <CheckBox x:Name='Power' DockPanel.Dock='Right' Style='{StaticResource Switch}' ToolTip='Pitch shift' AutomationProperties.Name='Pitch shift'/>
    <TextBlock Text='PitchTap' FontSize='17' FontWeight='SemiBold'/>
  </DockPanel>
  <DockPanel Margin='0,4,0,0'>
    <Ellipse x:Name='Dot' Width='8' Height='8' Margin='0,4,7,0' VerticalAlignment='Top'/>
    <TextBlock x:Name='StatusText' Foreground='{DynamicResource Sub}' FontSize='12'/>
  </DockPanel>
  <StackPanel x:Name='Cards'>
   <Border Style='{StaticResource Card}'><StackPanel>
     <TextBlock Text='Source' FontWeight='SemiBold' FontSize='12' Foreground='{DynamicResource Sub}'/>
     <Button x:Name='Source' Margin='0,6,0,0' AutomationProperties.Name='Source'/>
   </StackPanel></Border>
   <Border Style='{StaticResource Card}'><StackPanel>
     <DockPanel>
       <Button x:Name='Reset' DockPanel.Dock='Right' Content='↺' ToolTip='Reset to the original key' AutomationProperties.Name='Reset to the original key' Margin='6,0,0,0'/>
       <Button x:Name='PlayAlong' DockPanel.Dock='Right' Content='Play along ▾' FontSize='12'/>
       <TextBlock Text='Key' FontWeight='SemiBold' FontSize='12' Foreground='{DynamicResource Sub}' VerticalAlignment='Center'/>
     </DockPanel>
     <DockPanel Margin='0,6,0,0'>
       <Button x:Name='Down' DockPanel.Dock='Left' Content='−' Width='38' Height='38' FontSize='20' Padding='0' AutomationProperties.Name='Down a semitone'/>
       <Button x:Name='Up' DockPanel.Dock='Right' Content='+' Width='38' Height='38' FontSize='20' Padding='0' AutomationProperties.Name='Up a semitone'/>
       <StackPanel Orientation='Horizontal' HorizontalAlignment='Center'>
         <TextBlock x:Name='Big' FontSize='38' FontWeight='SemiBold'/>
         <TextBlock x:Name='BigCents' Foreground='{DynamicResource Sub}' VerticalAlignment='Bottom' Margin='4,0,0,9'/>
       </StackPanel>
     </DockPanel>
     <StackPanel Orientation='Horizontal' HorizontalAlignment='Center'>
       <TextBlock x:Name='Description' Foreground='{DynamicResource Sub}' FontSize='12' VerticalAlignment='Center'/>
       <Button x:Name='Info' Content='ⓘ' Margin='4,0,0,0' Padding='4,0' AutomationProperties.Name='Playing along hint'/>
     </StackPanel>
     <Slider x:Name='Semis' Minimum='-12' Maximum='12' TickFrequency='1' IsSnapToTickEnabled='True' Margin='0,6' AutomationProperties.Name='Key in semitones'/>
     <UniformGrid Columns='2'>
       <Button x:Name='Original' Content='Original' Margin='0,0,3,0'/>
       <Button x:Name='Shifted' Content='Shifted' Margin='3,0,0,0'/>
     </UniformGrid>
   </StackPanel></Border>
   <Border Style='{StaticResource Card}'><StackPanel>
     <DockPanel><TextBlock Text='Tuning' FontWeight='SemiBold' FontSize='12' Foreground='{DynamicResource Sub}' Width='52' VerticalAlignment='Center'/><Button x:Name='Tuning'/></DockPanel>
     <DockPanel Margin='0,8,0,0'><TextBlock x:Name='CentsText' DockPanel.Dock='Right' FontSize='12' Foreground='{DynamicResource Sub}'/><TextBlock Text='Fine tune' FontSize='12' Foreground='{DynamicResource Sub}'/></DockPanel>
     <Slider x:Name='CentsSlider' Minimum='-50' Maximum='50' TickFrequency='1' IsSnapToTickEnabled='True' AutomationProperties.Name='Fine tune in cents'/>
   </StackPanel></Border>
  </StackPanel>
  <DockPanel Margin='0,10,0,0'>
    <Button x:Name='Settings' DockPanel.Dock='Right' Content='⚙' AutomationProperties.Name='Settings'/>
    <TextBlock x:Name='VersionText' FontSize='11' Foreground='{DynamicResource Sub}' VerticalAlignment='Center'/>
  </DockPanel>
  <TextBlock x:Name='Warning' FontSize='12' Foreground='#E5534B' Visibility='Collapsed' Margin='0,6,0,0'/>
 </StackPanel>
</Border>";

        readonly Model model;
        readonly Engine engine;
        public readonly Window Window;
        FrameworkElement root;
        readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        bool updating;
        public string HotkeyWarning;
        public DateTime HiddenAt;

        public Flyout(Model model, Engine engine)
        {
            this.model = model;
            this.engine = engine;
            Window = new Window
            {
                Title = "PitchTap", WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize,
                ShowInTaskbar = false, Topmost = true, SizeToContent = SizeToContent.WidthAndHeight
            };
            Window.Deactivated += delegate { Hide(); };
            Window.PreviewKeyDown += delegate (object s, System.Windows.Input.KeyEventArgs e)
            {
                if (e.Key == System.Windows.Input.Key.Escape) Hide();
            };
            Window.SizeChanged += delegate { Place(); };
            timer.Tick += delegate { Refresh(); };
            model.Changed += Refresh;
        }

        void Build()
        {
            root = Theme.Load<Border>(Xaml.Replace("STYLES", Theme.Styles));
            Window.Content = root;
            Find<CheckBox>("Power").Click += delegate { model.SetEnabled(Find<CheckBox>("Power").IsChecked == true); };
            Click("Down", delegate { model.Nudge(-1); });
            Click("Up", delegate { model.Nudge(1); });
            Click("Reset", delegate { model.Reset(); });
            Click("Original", delegate { model.SetOriginal(true); });
            Click("Shifted", delegate { model.SetOriginal(false); });
            Find<Slider>("Semis").ValueChanged += delegate { if (!updating) model.SetSemitones((int)Find<Slider>("Semis").Value); };
            Find<Slider>("CentsSlider").ValueChanged += delegate { if (!updating) model.SetCents((int)Find<Slider>("CentsSlider").Value); };
            Click("Source", delegate { ShowSources(); });
            Click("Tuning", delegate
            {
                var menu = new ContextMenu();
                foreach (var t in Model.Tunings)
                {
                    var tuning = t;
                    Add(menu, tuning.Key, model.Cents == tuning.Value, delegate { model.SetCents(tuning.Value); });
                }
                Open(menu, "Tuning");
            });
            Click("PlayAlong", delegate
            {
                var menu = new ContextMenu();
                Heading(menu, "Read normal sheet music on");
                foreach (var p in Model.Winds) AddPreset(menu, p);
                menu.Items.Add(new Separator());
                Heading(menu, "Other tunings");
                foreach (var p in Model.Others) AddPreset(menu, p);
                Open(menu, "PlayAlong");
            });
            Click("Info", delegate
            {
                var popup = new Popup { PlacementTarget = Find<Button>("Info"), Placement = PlacementMode.Bottom, StaysOpen = false };
                popup.Child = new Border
                {
                    Background = (Brush)root.Resources["CardBg"], BorderBrush = (Brush)root.Resources["Amber"],
                    BorderThickness = new Thickness(1), Padding = new Thickness(12), Width = 260,
                    Child = new TextBlock { Text = model.Hint, TextWrapping = TextWrapping.Wrap, Foreground = (Brush)root.Resources["Fg"] }
                };
                popup.IsOpen = true;
            });
            Click("Settings", delegate
            {
                var menu = new ContextMenu();
                Add(menu, "Launch at login", Startup.Enabled, delegate { Startup.Enabled = !Startup.Enabled; });
                Heading(menu, "Shortcuts: Ctrl+Alt+↑ / ↓ key, +B original, +Home reset");
                Add(menu, "Show Welcome", false, delegate { Welcome.Show(); });
                Add(menu, "Clap for PitchTap", false, delegate { Process.Start(Model.LikeUrl); });
                menu.Items.Add(new Separator());
                Add(menu, "Check for updates…", false, delegate { Updater.Check(); });
                Add(menu, "Check automatically", Updater.Automatic, delegate { Updater.Automatic = !Updater.Automatic; });
                menu.Items.Add(new Separator());
                Add(menu, "Quit PitchTap", false, delegate { Application.Current.Shutdown(); });
                Open(menu, "Settings");
            });
        }

        void ShowSources()
        {
            var menu = new ContextMenu();
            Add(menu, "All system audio", model.Source == "", delegate { model.SetSource(""); });
            menu.Items.Add(new Separator());
            bool listed = model.Source == "";
            foreach (var a in Engine.Apps())
            {
                var app = a;
                listed |= app.Exe.Equals(model.Source, StringComparison.OrdinalIgnoreCase);
                Add(menu, app.Name + (app.Playing ? "  ♪" : ""), app.Exe.Equals(model.Source, StringComparison.OrdinalIgnoreCase),
                    delegate { model.SetSource(app.Exe); });
            }
            if (!listed) Add(menu, Processes.Friendly(model.Source) + " (not running)", true, delegate { });
            Open(menu, "Source");
        }

        void AddPreset(ContextMenu menu, Preset p)
        {
            Add(menu, p.Name + "   " + Model.Signed(p.Semitones), false, delegate { model.Play(p); });
        }

        static void Heading(ContextMenu menu, string text) { menu.Items.Add(new MenuItem { Header = text, IsEnabled = false }); }

        static void Add(ContextMenu menu, string text, bool isChecked, Action action)
        {
            var item = new MenuItem { Header = text.Replace("_", "__"), IsChecked = isChecked };
            item.Click += delegate { action(); };
            menu.Items.Add(item);
        }

        void Open(ContextMenu menu, string anchor)
        {
            menu.PlacementTarget = Find<Button>(anchor);
            menu.Placement = PlacementMode.Bottom;
            menu.IsOpen = true;
        }

        T Find<T>(string name) where T : class { return root.FindName(name) as T; }
        void Click(string name, Action action) { Find<Button>(name).Click += delegate { action(); }; }

        public void Refresh()
        {
            if (root == null || !Window.IsVisible) return;
            updating = true;
            var status = engine.Current;
            Find<CheckBox>("Power").IsChecked = model.Enabled;
            Find<TextBlock>("StatusText").Text = status.Text;
            Find<System.Windows.Shapes.Ellipse>("Dot").Fill =
                status.State == State.Active ? Brushes.MediumSeaGreen : status.State == State.Off ? Brushes.Gray :
                status.State == State.Failed ? Brushes.IndianRed : Brushes.Orange;
            Find<StackPanel>("Cards").Opacity = model.Enabled ? 1 : 0.6;
            Find<Button>("Source").Content = model.Source == "" ? "All system audio ▾" : Processes.Friendly(model.Source) + " ▾";
            Find<TextBlock>("Big").Text = Model.Signed(model.Semitones);
            Find<TextBlock>("Big").Opacity = model.Original ? 0.45 : 1;
            Find<TextBlock>("BigCents").Text = model.Cents == 0 ? "" : Model.Signed(model.Cents) + "¢";
            Find<TextBlock>("Description").Text = model.Original ? "Playing the original key" : model.Description;
            Find<Button>("Info").Visibility = !model.Original && model.Hint != null ? Visibility.Visible : Visibility.Collapsed;
            Find<Slider>("Semis").Value = model.Semitones;
            Find<Slider>("CentsSlider").Value = model.Cents;
            Find<TextBlock>("CentsText").Text = Model.Signed(model.Cents) + " cents";
            var amber = (Brush)root.Resources["Amber"];
            var card = (Brush)root.Resources["CardBg"];
            foreach (var pair in new[] { new { Name = "Original", On = model.Original }, new { Name = "Shifted", On = !model.Original } })
            {
                var button = Find<Button>(pair.Name);
                button.IsEnabled = model.Enabled;
                button.Background = pair.On ? amber : card;
                button.Foreground = pair.On ? Brushes.Black : (Brush)root.Resources["Fg"];
            }
            string tuning = null;
            foreach (var t in Model.Tunings) if (t.Value == model.Cents) tuning = t.Key;
            Find<Button>("Tuning").Content = (tuning ?? "Custom (" + Model.Signed(model.Cents) + " cents)") + " ▾";
            Find<Button>("Reset").Visibility = model.Semitones == 0 && model.Cents == 0 ? Visibility.Collapsed : Visibility.Visible;
            Find<TextBlock>("VersionText").Text = "PitchTap " + Model.Version + " for Windows";
            var warning = Find<TextBlock>("Warning");
            warning.Text = HotkeyWarning ?? "";
            warning.Visibility = HotkeyWarning == null ? Visibility.Collapsed : Visibility.Visible;
            updating = false;
        }

        void Place()
        {
            var area = SystemParameters.WorkArea;
            Window.Left = area.Right - Window.ActualWidth - 8;
            Window.Top = area.Bottom - Window.ActualHeight - 8;
        }

        public void Show()
        {
            Build(); // fresh each time, so a light/dark change is picked up
            Window.Show();
            Window.Activate();
            Refresh();
            Window.UpdateLayout();
            Place();
            timer.Start();
        }

        public void Render(string file)
        {
            Show();
            Snapshot.Save((FrameworkElement)Window.Content, file);
            Hide();
        }

        public void Hide()
        {
            if (!Window.IsVisible) return;
            timer.Stop();
            Window.Hide();
            HiddenAt = DateTime.UtcNow;
        }
    }

    static class Welcome
    {
        const string Xaml = @"
<StackPanel xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
            Width='460' Background='{DynamicResource Bg}' TextElement.Foreground='{DynamicResource Fg}'
            TextElement.FontFamily='Segoe UI' TextElement.FontSize='13'>
 <StackPanel.Resources>STYLES</StackPanel.Resources>
 <Border Padding='20,24'>
   <Border.Background><LinearGradientBrush StartPoint='0,0' EndPoint='0,1'><GradientStop Color='#262E66' Offset='0'/><GradientStop Color='#0F1230' Offset='1'/></LinearGradientBrush></Border.Background>
   <StackPanel>
     <TextBlock Text='PitchTap is in your system tray' FontSize='22' FontWeight='Bold' Foreground='White' HorizontalAlignment='Center'/>
     <TextBlock Text='Change the pitch of any song. Same tempo.' Foreground='#F5A84D' HorizontalAlignment='Center' Margin='0,4,0,0'/>
   </StackPanel>
 </Border>
 <StackPanel Margin='24,18'>
   <TextBlock Text='Look for the gold note at the bottom-right of your screen. It may be behind the ^ arrow: drag it onto the taskbar to keep it in view.'/>
   <TextBlock Margin='0,14,0,0' Text='1.  Click the icon to open the controls.'/>
   <TextBlock Margin='0,8,0,0' Text='2.  Flip the switch on, choose a Source such as Spotify, and change the Key with − and +.'/>
   <TextBlock Margin='0,8,0,0' Text='3.  PitchTap only changes the sound as it plays; nothing is recorded, saved or sent.'/>
   <TextBlock Margin='0,14,0,0' Text='Play an instrument? Open Play along in the Key card for trumpet, clarinet, sax, French horn, guitar tuned down a half step, or Baroque pitch.'/>
   <TextBlock Margin='0,14,0,0' Foreground='{DynamicResource Sub}' Text='Shortcuts from any app: Ctrl+Alt+↑ / ↓ change the key, Ctrl+Alt+B original or shifted, Ctrl+Alt+Home resets.'/>
   <Button x:Name='Done' Content='Got it' HorizontalAlignment='Right' Margin='0,18,0,0' Padding='22,6' IsDefault='True'/>
 </StackPanel>
</StackPanel>";

        static Window window;

        public static void Render(string file)
        {
            Show();
            Snapshot.Save((FrameworkElement)window.Content, file);
            window.Close();
        }

        public static void Show()
        {
            if (window != null) { window.Activate(); return; }
            var root = Theme.Load<StackPanel>(Xaml.Replace("STYLES", Theme.Styles));
            window = new Window
            {
                Title = "Welcome to PitchTap", Content = root, SizeToContent = SizeToContent.WidthAndHeight,
                ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterScreen
            };
            ((Button)root.FindName("Done")).Click += delegate { window.Close(); };
            window.Closed += delegate { window = null; };
            window.Show();
            window.Activate();
        }
    }

    static class Snapshot
    {
        public static void Save(FrameworkElement element, string file)
        {
            element.UpdateLayout();
            var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap((int)(element.ActualWidth * 1.5),
                (int)(element.ActualHeight * 1.5), 144, 144, PixelFormats.Pbgra32);
            bitmap.Render(element);
            var png = new System.Windows.Media.Imaging.PngBitmapEncoder();
            png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
            using (var stream = System.IO.File.Create(file)) png.Save(stream);
        }
    }

    static class Startup
    {
        const string Key = @"Software\Microsoft\Windows\CurrentVersion\Run";

        public static bool Enabled
        {
            get { using (var k = Registry.CurrentUser.OpenSubKey(Key)) return k != null && k.GetValue("PitchTap") != null; }
            set
            {
                using (var k = Registry.CurrentUser.CreateSubKey(Key))
                {
                    if (value) k.SetValue("PitchTap", "\"" + System.Reflection.Assembly.GetExecutingAssembly().Location + "\"");
                    else k.DeleteValue("PitchTap", false);
                }
            }
        }
    }
}
