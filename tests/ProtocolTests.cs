// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Linq;
class ProtocolTests
{
    static int count;
    static byte[] Bytes(string s)
    {
        return s.Split('-').Select(b => Convert.ToByte(b, 16)).ToArray();
    }
    static void Check(bool ok)
    {
        if (!ok)
            throw new Exception("failed check " + count);
        count++;
    }
    static void Test(int key, string from, int slot, int val, string result, string payload)
    {
        var old = Bytes(from);
        var b = Wire.BuildValue(key, old, slot, val);
        Check(BitConverter.ToString(b) == result && BitConverter.ToString(old) == from);
        var p = Wire.Packet(key, key == Wire.Double ? new byte[] { b[slot] } : b);
        Check(BitConverter.ToString(p.Skip(7).ToArray()) == payload && p[3] == p.Length - 8 && p[6] == 1);
        var msg = Wire.Packet(key, null);
        Check(msg[6] == 2 && msg[7] == p[7]);
        var reply = msg.Take(8).Concat(new byte[] { 0 }).Concat(msg.Skip(8)).Concat(b).ToArray();
        reply[3] = (byte)(reply.Length - 8);
        reply[6] = 130;
        int code;
        Check(Wire.Decode(reply, out code).SequenceEqual(b) && code == key);
    }
    static string Hex(int n)
    {
        return n.ToString("X2");
    }
    public static void Main()
    {
        for (int j = 0; j <= 7; j++)
            Test(Wire.ANC, "01-02-01", 1, j, "00-" + Hex(j) + "-01", "30-00-" + Hex(j) + "-01");
        foreach (int j in new[] { 0, 1, 2 })
            Test(48, "00-05-02", 0, j, Hex(j) + "-05-02", "30-" + Hex(j) + "-05-02");
        foreach (int j in new[] { 1, 2 })
            Test(48, "01-03-01", 2, j, "02-03-" + Hex(j), "30-02-03-" + Hex(j));
        foreach (int j in new[] { 0, 1, 2, 3, 5 })
            Test(24, "02", 0, j, Hex(j), "18-" + Hex(j));
        for (int j = 0; j < 5; j++)
            Test(57, "01-01", 1, j, "01-" + Hex(j), "39-01-" + Hex(j));
        for (int i = 0; i < 2; i++)
        {
            Test(57, "01-01", 0, i, Hex(i) + "-01", "39-" + Hex(i) + "-01");
            Test(81, "00", 0, i, Hex(i), "51-" + Hex(i));
            foreach (int n in new[] { 1, 2, 4 })
                Test(80, "07-07", n, i, "07-" + Hex(i == 0 ? 7 - n : 7), "50-07-" + Hex(i == 0 ? 7 - n : 7));
            foreach (int n in new[] { 1, 2 })
                Test(6, "03", n, i, Hex(i == 0 ? 3 - n : 3), "06-" + Hex(i == 0 ? 3 - n : 3));
            foreach (int n in new[] { 0, 5, 6, 2, 3 })
                Test(2, "03-13", i, n, i == 0 ? Hex(n) + "-13" : "03-" + Hex(n + 16), "02-" + Hex(n + 16 * i));
            foreach (int n in new[] { 6, 7, 3, 5, 255 })
            {
                string s = i == 0 ? Hex(n) + "-06" : "06-" + Hex(n);
                Test(Wire.Triple, "06-06", i, n, s, "31-06-" + s);
            }
            foreach (int n in new[] { 11, 10, 8, 9, 255 })
            {
                string s = i == 0 ? Hex(n) + "-0B" : "0B-" + Hex(n);
                Test(Wire.Hold, "0B-0B", i, n, s, "31-05-" + s);
            }
        }
        var peers = Wire.DecodeDevices(Bytes("02-01-02-03-04-05-06-00-00-00-01-02-50-43-07-08-09-0A-0B-0C-00-00-00-00-01-41"), "01-02-03-04-05-06");
        Check(peers.Count == 2 && peers[0].Local && peers[0].Connected && !peers[1].Local && !peers[1].Connected);
        Check(Wire.DecodeDevices(new byte[] { 3, 1, 2 }, "").Count == 0);
        Check(BitConverter.ToString(Wire.Packet(Wire.Dual, peers[0].Addr.Concat(new byte[] { 1 }).ToArray())) == "FF-03-00-07-00-1B-01-4C-01-02-03-04-05-06-01");
        Check(Wire.Packet(74, new byte[14]).Length == 22);
        Console.WriteLine("PASS " + count);
    }
}
