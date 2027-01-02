// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows;
using System.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using System.Windows.Threading;

partial class VivoPopup
{
    public bool Enabled = true;
    public string Address
    {
        get
        {
            return paired;
        }
    }

    public Desk MainDesk;
    public void TogglePopup()
    {
        Enabled = !Enabled;
        if (!Enabled)
            HideCard();
    }

    public void PreviewCard()
    {
        Preview();
    }

    public void Restart()
    {
        try
        {
            CancelProbe();
            CancelMove();
            candidate = -1;
            confirmed = 0;
            if (radio != null)
                radio.Stop();
            Listen();
        }
        catch
        {
            MessageBox.Show("请检查系统蓝牙开关。");
        }
    }

    [STAThread]
    public static void Main(string[] args)
    {
        bool test = args.Length > 0 && args[0] == "proof";
        try
        {
            bool owner;
            using (var single = new Mutex(true, "Local\\VivoTWSDesktop128", out owner))
            {
                if (!owner && !test)
                {
                    if (Array.IndexOf(args, "--login") >= 0)
                        return;
                    EventWaitHandle.OpenExisting("Local\\VivoTWSShow128").Set();
                    return;
                }

                Artwork.Load(test);
                var app = new Application
                {
                    ShutdownMode = ShutdownMode.OnExplicitShutdown
                };
                var v = new VivoPopup();
                if (!test)
                    v.Launch();
                v.MainDesk = new Desk(v, test);
                app.MainWindow = v.MainDesk;
                if (test)
                {
                    v.MainDesk.Proof();
                    return;
                }

                using (var show = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\VivoTWSShow128"))
                {
                    var reg = ThreadPool.RegisterWaitForSingleObject(show, (o, timeout) => app.Dispatcher.BeginInvoke(new Action(v.MainDesk.Reveal)), null, -1, false);
                    if (Array.IndexOf(args, "--tray") < 0 && !(Array.IndexOf(args, "--login") >= 0 && v.MainDesk.StartHidden))
                        v.MainDesk.Reveal();
                    if (Array.IndexOf(args, "--quick") >= 0)
                        v.MainDesk.OpenWhenReady();
                    app.Run();
                    reg.Unregister(null);
                }

                GC.KeepAlive(v);
            }
        }
        catch (Exception ex)
        {
            if (test)
                File.WriteAllText("bin/error.txt", ex.ToString());
            else
                MessageBox.Show(ex.Message, "vivo 耳机助手");
            Environment.ExitCode = 1;
        }
    }
}
