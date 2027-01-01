// SPDX-License-Identifier: GPL-3.0-only
using System;
class PreferencesTests
{
    static int count;
    static void Check(bool ok)
    {
        if (!ok)
            throw new Exception("Test failed " + count);
        count++;
    }
    public static void Main()
    {
        Check(Wire.Gap(true, true) == 1500);
        Check(Wire.Gap(false, false) == 6000);
        Check(Wire.Gap(false, true) == 30000);
        Check(Wire.Delay(false, true, 1) == 5500);
        Check(Wire.Delay(false, true, 2) == 15000);
        Check(Wire.Delay(false, true, 8) == 30000);
        Check(Wire.Delay(true, true, 8) == 5500);
        var a = new BatteryAlert();
        Check(a.Evaluate(new[] { -1, 255, 255 }, 0, 20) == "");
        Check(a.Evaluate(new[] { 20, 21, 60 }, 0, 20) == "左耳 20%");
        Check(a.Evaluate(new[] { 19, 21, 60 }, 0, 20) == "");
        Check(a.Evaluate(new[] { 19, 17, 60 }, 2, 20) == "");
        Check(a.Evaluate(new[] { 19, 17, 60 }, 0, 20) == "右耳 17%");
        Check(a.Evaluate(new[] { 19, 17, 2 }, 0, 0) == "");
        Check(a.Evaluate(new[] { 21, 23, 2 }, 0, 20) == "充电盒 2%");
        Check(a.Evaluate(new[] { 26, 70, 88 }, 0, 20) == "");
        Check(a.Evaluate(new[] { 19, 70, 88 }, 0, 20) == "左耳 19%");
        Check(LoginEntry.Command.EndsWith("\" --login"));
        Console.WriteLine("Preferences PASS " + count);
    }
}
