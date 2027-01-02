// SPDX-License-Identifier: GPL-3.0-only
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System;
using System.IO;
using System.Reflection;
using System.Windows.Threading;

class LidTests
{
    static void ProbeCases()
    {
        foreach (int s in new[]
        {
            1,
            2
        })
        {
            int lid = s | (s << 4), worn = s == 1 ? 8 : 4;
            var e = new LidEvidence();
            e.Start(s, 0);
            int ticket = e.Epoch;
            Check(!e.Accept(ticket, s | worn, 10) && !e.Accept(ticket, s | worn, 340), "wear only " + s);
            Check(!e.Accept(ticket, lid, 420) && !e.Accept(ticket, lid, 490), "no duplicate frame " + s);
            Check(!e.Accept(ticket, s, 540) && !e.Accept(ticket, lid | worn, 800), "open resets evidence " + s);
            Check(e.Accept(ticket, lid, 1100), "closed plus wear " + s);
            e.Start(3 - s, 1200);
            Check(!e.Accept(ticket, lid, 1300) && !e.Accept(e.Epoch, lid, 1500) && !e.Accept(e.Epoch, lid, 1800), "switched side " + s);
            e.Start(s, 2000);
            Check(!e.Accept(e.Epoch, lid, 2200) && !e.Accept(e.Epoch, lid, 3100), "old sample " + s);
            Check(!e.Accept(e.Epoch, -1, 3300) && !e.Accept(e.Epoch, lid, 3450), "timeout clears " + s);
            Check(!e.Accept(e.Epoch, 255, 3500) && !e.Accept(e.Epoch, 51, 3800), "invalid and both " + s);
            Check(!e.Accept(e.Epoch, lid, 6800) && !e.Accept(e.Epoch, lid, 7000), "5s cutoff " + s);
            e.Reset();
            Check(!e.Active(3500) && !e.Accept(ticket, lid, 3600), "cancelled " + s);
        }
    }

    static string Replay(params int[] samples)
    {
        var target = new VivoPopup();
        var type = typeof(VivoPopup);
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        type.GetField("replay", flags).SetValue(target, true);
        var listener = type.GetMethod("ReceiveAt", flags);
        var output = new StringWriter();
        var save = Console.Out;
        try
        {
            Console.SetOut(output);
            for (int i = 0; i < samples.Length; i += 2)
            {
                var b = new byte[18];
                b[8] = (byte)samples[i + 1];
                b[14] = 127;
                listener.Invoke(target, new object[] { b, (double)samples[i] });
            }
        }
        finally
        {
            Console.SetOut(save);
        }

        return output.ToString().Replace("\r", "").Trim().Replace("\n", " ");
    }

    static void Check(bool ok, string label)
    {
        if (!ok)
            throw new Exception(label);
        Console.WriteLine("PASS " + label);
    }

    static void CheckRendering()
    {
        Artwork.Load(true);
        if (Assembly.GetExecutingAssembly().GetManifestResourceStream("classic") != null)
            Check(Artwork.Ready && Artwork.Images.Length == 45 && Artwork.ClosedCase().PixelWidth == 501, "classic image pack");
        var stage = new Stage
        {
            power = new[]
            {
                92,
                87,
                75
            }
        };
        stage.Update(3, 0);
        stage.Update(0, 1800);
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
            stage.Draw(context, 3000);
        var image = new RenderTargetBitmap(Stage.W, Stage.H, 96, 96, PixelFormats.Pbgra32);
        image.Render(visual);
        foreach (int center in new[]
        {
            81,
            203,
            325
        })
        {
            var pixels = new byte[48 * 48 * 4];
            image.CopyPixels(new Int32Rect(center - 24, 283, 48, 48), pixels, 48 * 4, 0);
            int green = 0;
            for (int j = 0; j < pixels.Length; j += 4)
                if (pixels[j + 1] > pixels[j + 2] + 50 && pixels[j + 1] > pixels[j] + 20)
                    green++;
            Check(green > 80, "battery ring at " + center);
        }
    }

    [STAThread]
    public static void Main()
    {
        CheckRendering();
        ProbeCases();
        Check(Replay(0, 3, 250, 3, 3000, 18, 3120, 18, 3500, 19) == "open state=3 state=2", "two frames suffice without third");
        Check(Replay(0, 3, 250, 3, 3000, 18, 3120, 18, 3190, 19, 3600, 19) == "open state=3", "reverse before deadline");
        Check(Replay(0, 3, 250, 3, 3000, 18, 3120, 18, 3190, 23, 3300, 23) == "open state=3 state=7", "close cancels move");
        Check(Replay(0, 3, 250, 3, 3000, 18, 3500, 19) == "open state=3", "single frame ignored");
        Check(Replay(0, 3, 250, 3, 400, 18, 520, 18, 790, 19) == "open state=3", "no new timer during startup");
        Check(Replay(0, 3, 250, 3, 3000, 18, 3080, 18, 3190, 18, 3220, 19, 3340, 19, 3600, 19) == "open state=3 state=2 state=3", "extra samples do not postpone");
        TestDispatcher();
        Check(Replay(0, 3, 250, 3, 440, 2, 720, 2, 960, 18) == "open state=3 state=2", "quick connected left removal");
        Check(Replay(0, 3, 250, 3, 440, 1, 720, 1, 960, 17) == "open state=3 state=1", "quick connected right removal");
        foreach (int side in new[]
        {
            1,
            2
        })
        {
            Check(Replay(0, 3, 134, 3, 478, side, 581, side, 714, side, 822, side, 1062, side, 1201, 3, 1304, 3, 1657, 3) == "open state=3", "five packet opening transient " + side);
            Check(Replay(0, 3, 134, 3, 478, side, 581, side, 714, side, 1062, side, 1280, side) == "open state=3 state=" + side, "sustained early removal " + side);
        }

        Check(Replay(0, 3, 250, 3, 440, 2, 720, 2, 860, 3) == "open state=3", "startup jitter");
        Check(Replay(0, 3, 250, 3, 3000, 7, 5600, 19, 5980, 19) == "open state=3 open", "single close then silence");
        Check(Replay(0, 3, 250, 3, 3000, 7, 19000, 19, 19380, 19) == "open state=3 open", "single close then long silence");
        Check(Replay(0, 3, 250, 3, 3000, 7, 3100, 19, 3450, 19) == "open state=3", "spurious close");
        Check(Replay(0, 3, 250, 3, 19000, 19, 19380, 19) == "open state=3", "gap alone");
        Check(Replay(0, 3, 250, 3, 19000, 3, 19380, 3) == "open state=3 open", "fresh opening after lost close");
        foreach (int side in new[]
        {
            1,
            2
        })
        {
            Check(Replay(0, 3, 250, 3, 19000, 3, 19414, 3, 19775, side, 20000, side, 20118, 3, 20720, 3) == "open state=3 open", "lost close jitter " + side);
            Check(Replay(0, 3, 250, 3, 3000, 7, 5600, 3, 6014, 3, 6375, side, 6600, side, 6718, 3, 7320, 3) == "open state=3 open", "single close jitter " + side);
            Check(Replay(0, 2, 250, 2, 19000, 3, 19414, 3, 19775, side, 20000, side, 20230, side + 16) == "open state=2 open state=3 state=" + side, "fast removal after recovery " + side);
        }

        Check(Replay(0, 3, 250, 3, 3000, 16, 3300, 16, 19000, 16, 19380, 16) == "open state=3 state=0", "no popup while out");
        var s = new LidSession();
        Check(!s.Update(0, 0) && !s.Update(0, 18000) && !s.Update(0, 36000), "out on startup and gaps");
        Check(!s.Update(7, 37000) && s.Update(3, 38000), "real open");
        Check(!s.Update(2, 39000) && !s.Update(0, 41000) && !s.Expired(45999) && s.Expired(46000), "5s hide");
        s.Dismiss();
        Check(!s.Update(0, 68000) && !s.Update(1, 69000) && !s.Update(3, 70000), "no redisplay");
        Check(!s.Update(7, 71000) && s.Update(3, 73000), "reopen");
        s.Dismiss();
        Check(!s.Update(3, 90000) && !s.Update(2, 92000) && !s.Update(0, 93000), "manual dismiss");
        Check(!s.Update(6, 94000) && s.Update(2, 95000), "one ear in box");
        s.Update(0, 96000);
        s.Update(1, 97000);
        Check(!s.Expired(101999) && s.Expired(102000), "put back restarts timer");
        foreach (int single in new[]
        {
            1,
            2
        })
        {
            s = new LidSession();
            Check(s.Update(3, 0) && !s.Expired(6000), "opening with both docked does not start timer");
            s.Update(single, 7000);
            s.Update(single, 11999);
            Check(!s.Expired(11999) && s.Expired(12000), "single removal, repeated packets do not extend " + single);
            s.Update(3, 13000);
            s.Update(3, 17000);
            Check(!s.Expired(17999) && s.Expired(18000), "returning last bud restarts timer " + single);
            s.Update(7, 19000);
            Check(!s.Expired(25000) && s.Update(single, 26000) && s.Expired(31000), "open with one outside " + single);
            s.Update(7, 32000);
            s.Update(3, 33000);
            s.Update(single, 34000);
            s.Update(3, 37000);
            Check(!s.Expired(39000) && s.Expired(42000), "return before original deadline " + single);
            s.Dismiss();
            Check(!s.Update(single, 43000) && !s.Update(3, 44000), "dismissed stays hidden " + single);
        }

        Check(Replay(100, 16, 450, 16, 16100, 16, 16450, 16) == "", "gaps with both outside");
        Check(Replay(0, 3, 200, 3, 3000, 18, 3300, 18, 6000, 16, 6300, 16, 9000, 17, 9300, 17, 12000, 19, 12300, 19, 14000, 23, 14200, 23) == "open state=3 state=2 state=0 state=1 state=3 state=7", "full synthetic cycle");
    }

    static void TestDispatcher()
    {
        var target = new VivoPopup();
        var type = typeof(VivoPopup);
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        type.GetField("stable", flags).SetValue(target, 3);
        var listener = type.GetMethod("Receive", flags);
        var packet = new byte[18];
        packet[8] = 18;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        listener.Invoke(target, new object[] { packet });
        System.Threading.Thread.Sleep(60);
        listener.Invoke(target, new object[] { packet });
        type.GetField("replay", flags).SetValue(target, true);
        var frame = new DispatcherFrame();
        var poll = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(5)
        };
        poll.Tick += (s, e) =>
        {
            if ((int)type.GetField("stable", flags).GetValue(target) == 2 || sw.ElapsedMilliseconds > 1200)
                frame.Continue = false;
        };
        poll.Start();
        Dispatcher.PushFrame(frame);
        poll.Stop();
        Check(sw.ElapsedMilliseconds >= 210 && sw.ElapsedMilliseconds < 650, "real dispatcher without more BLE " + sw.ElapsedMilliseconds + " ms");
        Check(!((DispatcherTimer)type.GetField("debounce", flags).GetValue(target)).IsEnabled, "one shot stops");
    }
}
