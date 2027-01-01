// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
class LidTests
{
    static void Check(bool ok, string label)
    {
        if (!ok)
            throw new Exception(label);
        Console.WriteLine("PASS " + label);
    }
    static void CheckRendering()
    {
        Stage.Load();
        if (Assembly.GetExecutingAssembly().GetManifestResourceStream("classic") != null)
            Check(Artwork.Ready && Artwork.Images.Length == 45 && Artwork.ClosedCase().PixelWidth == 501, "classic image pack");
        var stage = new Stage { power = new[] { 92, 87, 75 } };
        stage.Update(3, 0);
        stage.Update(0, 1800);
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
            stage.Draw(context, 3000);
        var image = new RenderTargetBitmap(Stage.W, Stage.H, 96, 96, PixelFormats.Pbgra32);
        image.Render(visual);
        foreach (int center in new[] { 114, 220, 326 })
        {
            var pixels = new byte[48 * 48 * 4];
            image.CopyPixels(new Int32Rect(center - 24, 266, 48, 48), pixels, 48 * 4, 0);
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
        Check(!s.Expired(104000), "put back cancels timer");
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        // Synthetic states only. No addresses, recordings or hardware access.
        int[][] sequences = { new[] { 0, 0, 0 }, new[] { 3, 2, 0, 1, 3, 7, 3, 7 }, new[] { 3, 7 } };
        string[] results = { "", "open state=3 state=2 state=0 state=1 state=3 state=7 open state=3 state=7", "open state=3 state=7" };
        for (int k = 0; k < sequences.Length; k++)
        {
            var target = new VivoPopup();
            var type = typeof(VivoPopup);
            type.GetField("replay", flags).SetValue(target, true);
            var listener = type.GetMethod("ReceiveAt", flags);
            var output = new StringWriter();
            var save = Console.Out;
            Console.SetOut(output);
            double time = 100;
            foreach (int state in sequences[k])
            {
                var bytes = new byte[18];
                bytes[8] = (byte)(state | 16);
                listener.Invoke(target, new object[] { bytes, time });
                listener.Invoke(target, new object[] { bytes, time + 350 });
                time += k == 0 ? 16000 : 3000;
            }
            Console.SetOut(save);
            var actions = output.ToString().Replace("\r", "").Trim().Replace("\n", " ");
            Console.WriteLine(actions);
            Check(actions == results[k], "sequence " + k);
        }
    }
}
