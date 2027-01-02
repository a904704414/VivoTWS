// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Text;
using System.Collections.Generic;
using Windows.Devices.Bluetooth;
using Windows.Networking.Sockets;

class Peer
{
    public string Name;
    public byte[] Addr;
    public bool Local, Connected;
    public string Key
    {
        get
        {
            return BitConverter.ToString(Addr);
        }
    }
}

class Wire : IDisposable
{
    public const int DeepCategory = 3;
    public const int ANC = 48, EQ = 24, Scene = 57, Game = 81, Slide = 6, Keys = 80, Double = 2, Hold = 0x3105, Triple = 0x3106, Dual = 76, Devices = 73, Battery = 7, Wear = 13;
    public static readonly int[] Fields =
    {
        Battery,
        Wear,
        ANC,
        EQ,
        Scene,
        Game,
        Slide,
        Keys,
        Double,
        Hold,
        Triple,
        Dual,
        Devices
    };
    public Action<int, byte[]> Changed;
    public Action<bool, string> Link;
    public Action<string> Done;
    public Action<string> Refreshed;
    public Action<int> Missing;
    readonly HashSet<int> dirty = new HashSet<int>();
    int syncRequested;
    public string local = "";
    public volatile bool live, ended, foreground = true;
    BluetoothDevice device;
    StreamSocket socket;
    Stream input, output;
    readonly byte[] buf = new byte[4096];
    List<byte> pending = new List<byte>();
    Task<int> receive;
    public static List<Peer> DecodeDevices(byte[] v, string local)
    {
        var list = new List<Peer>();
        int p = 1;
        if (v == null || v.Length == 0)
            return list;
        for (int i = 0; i < v[0]; i++)
        {
            if (p + 11 > v.Length)
                return new List<Peer>();
            int n = v[p + 10];
            if (p + 11 + n > v.Length)
                return new List<Peer>();
            byte[] mac = v.Skip(p).Take(6).ToArray();
            string name = Encoding.UTF8.GetString(v, p + 11, n).TrimEnd('\0');
            list.Add(new Peer { Name = name, Addr = mac, Local = BitConverter.ToString(mac) == local, Connected = v[p + 9] > 0 });
            p += 11 + n;
        }

        return p == v.Length ? list : new List<Peer>();
    }

    public static byte[] Decode(byte[] f, out int key)
    {
        key = -1;
        if (f.Length < 10 || f[4] != 0 || f[5] != 27 || f[6] != 130 || f[8] != 0)
            return null;
        int k = f[7];
        byte[] data = f.Skip(9).ToArray();
        if (k == 49)
        {
            if (data.Length != 3 || (data[0] != 5 && data[0] != 6))
                return null;
            k = k * 256 + data[0];
            data = data.Skip(1).ToArray();
        }

        if (!Fields.Contains(k))
            return null;
        int size = k == Devices ? data.Length : k == Battery ? 4 : k == ANC ? 3 : (k == Scene || k == Keys || k == Double || k == Hold || k == Triple) ? 2 : 1;
        if (data.Length != size)
            return null;
        key = k;
        return data;
    }

    public static byte[] Packet(int k, byte[] v)
    {
        bool write = v != null;
        if (write && !(new int[] { ANC, EQ, Scene, Game, Slide, Keys, Double, Hold, Triple, Dual, 74 }).Contains(k))
            throw new ArgumentException();
        var data = new List<byte>();
        if (k > 255)
        {
            data.Add((byte)k);
            k >>= 8;
        }

        if (write)
            data.AddRange(v);
        var packet = new List<byte>
        {
            255,
            3,
            0,
            (byte)data.Count,
            0,
            27,
            (byte)(write ? 1 : 2),
            (byte)k
        };
        packet.AddRange(data);
        return packet.ToArray();
    }

    static Stream Wrap(string name, object stream)
    {
        return (Stream)typeof(WindowsRuntimeStreamExtensions).GetMethods().Single(m => m.Name == name && m.GetParameters().Length == 1).Invoke(null, new[] { stream });
    }

    static T Wait<T>(Windows.Foundation.IAsyncOperation<T> op)
    {
        var sw = Stopwatch.StartNew();
        while (op.Status == Windows.Foundation.AsyncStatus.Started)
        {
            if (sw.ElapsedMilliseconds > 6000)
            {
                op.Cancel();
                throw new IOException();
            }

            Thread.Sleep(20);
        }

        return op.GetResults();
    }

    public void Open(string address)
    {
        if (String.IsNullOrEmpty(address))
            throw new Exception("请先在 Windows 中配对耳机");
        device = Wait(BluetoothDevice.FromBluetoothAddressAsync(Convert.ToUInt64(address, 16)));
        if (device == null || device.ConnectionStatus != BluetoothConnectionStatus.Connected)
            throw new Exception("请开盖并连接电脑");
        var lookup = Wait(device.GetRfcommServicesAsync(BluetoothCacheMode.Uncached));
        var services = lookup.Services.Where(s => s.ServiceId.Uuid == new Guid("00000837-d102-11e1-9b23-00025b00a5a5"));
        foreach (var svc in services)
        {
            try
            {
                var host = svc.ConnectionHostName;
                string sn = svc.ConnectionServiceName;
                var match = System.Text.RegularExpressions.Regex.Match(sn, @"(?i)([\da-f]{2}:){5}[\da-f]{2}");
                local = match.Success ? match.Value.ToUpperInvariant().Replace(':', '-') : "";
                socket = new StreamSocket();
                var task = socket.ConnectAsync(host, sn);
                var w = Stopwatch.StartNew();
                while (task.Status == Windows.Foundation.AsyncStatus.Started)
                {
                    if (w.ElapsedMilliseconds > 5500)
                    {
                        task.Cancel();
                        throw new IOException();
                    }

                    Thread.Sleep(20);
                }

                task.GetResults();
                input = Wrap("AsStreamForRead", socket.InputStream);
                output = Wrap("AsStreamForWrite", socket.OutputStream);
                return;
            }
            catch
            {
                if (socket != null)
                    socket.Dispose();
                socket = null;
            }
        }

        throw new Exception("耳机控制通道暂不可用");
    }

    void Send(int k, byte[] data)
    {
        var b = Packet(k, data);
        output.Write(b, 0, b.Length);
        output.Flush();
    }

    byte[] Frame(int timeout, bool idle = false)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        while (!ended)
        {
            while (pending.Count > 1 && (pending[0] != 255 || pending[1] != 3))
                pending.RemoveAt(0);
            if (pending.Count >= 8)
            {
                int n = 8 + (pending[2] << 8) + pending[3];
                if (n > 16384)
                    throw new IOException();
                if (pending.Count >= n)
                {
                    byte[] frame = pending.GetRange(0, n).ToArray();
                    pending.RemoveRange(0, n);
                    return frame;
                }
            }

            int left = timeout - (int)watch.ElapsedMilliseconds;
            if (left <= 0)
                return null;
            if (receive == null)
                receive = input.ReadAsync(buf, 0, buf.Length);
            if (idle && !receive.IsCompleted)
            {
                if (WaitHandle.WaitAny(new[] { ((IAsyncResult)receive).AsyncWaitHandle, signal }, left) != 0)
                    return null;
            }
            else if (!receive.Wait(left))
                return null;
            int count = receive.Result;
            receive = null;
            if (count == 0)
                throw new EndOfStreamException();
            pending.AddRange(new ArraySegment<byte>(buf, 0, count));
        }

        throw new IOException();
    }

    // A write notification may carry just one side or mode. Only a full read
    // can confirm a change or replace a cached setting.
    public static int NotificationKey(byte[] f)
    {
        if (f.Length < 9 || f[4] != 0 || f[5] != 27 || f[8] != 0)
            return -1;
        if (f[6] == 130 && f[7] == 75)
            return Devices;
        if (f[6] != 129)
            return -1;
        int k = f[7];
        if (k == 49 && f.Length > 9)
            k = 0x3100 + f[9];
        if (k == 74)
            return Devices;
        return Fields.Contains(k) ? k : -1;
    }

    byte[] Parse(byte[] f, out int code)
    {
        byte[] b = Decode(f, out code);
        if (b != null)
        {
            dirty.Remove(code);
            Changed(code, b);
        }
        else
        {
            int k = NotificationKey(f);
            if (k >= 0)
                dirty.Add(k);
            if (k == Dual)
                dirty.Add(Devices);
        }

        return b;
    }

    void RefreshChanged()
    {
        int k = dirty.First();
        dirty.Remove(k);
        if (Query(k) == null)
            Missing(k);
    }

    byte[] Query(int key)
    {
        return QueryWithin(key, 1250);
    }

    byte[] QueryWithin(int key, int timeout)
    {
        Send(key, null);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < timeout)
        {
            var f = Frame(timeout - (int)sw.ElapsedMilliseconds);
            if (f == null)
                break;
            int code;
            byte[] b = Parse(f, out code);
            if (code == key)
                return b;
        }

        return null;
    }

    // Serialized on the existing RFCOMM worker. Only solicited, recent reads
    // can supplement the popup. Never take a write job's place in the queue.
    sealed class LidRead
    {
        public int epoch;
        public readonly Stopwatch age = Stopwatch.StartNew();
    }

    LidRead lidRead;
    public Action<int, int> LidReply;
    public void RequestLid(int epoch)
    {
        if (epoch == 0)
        {
            Interlocked.Exchange(ref lidRead, null);
            return;
        }

        if (!live || ended || reset)
            return;
        if (Interlocked.CompareExchange(ref lidRead, new LidRead { epoch = epoch }, null) == null)
            signal.Set();
    }

    void CheckLid()
    {
        var req = Interlocked.CompareExchange(ref lidRead, null, null);
        if (req == null)
            return;
        // Handle already buffered notifications before issuing a fresh read.
        for (int i = 0; i < 12 && req.age.ElapsedMilliseconds < 180; i++)
        {
            var f = Frame(1);
            if (f == null)
                break;
            int key;
            Parse(f, out key);
        }

        byte[] data = null;
        if (req.age.ElapsedMilliseconds < 180 && req == lidRead && !reset && !ended)
            data = QueryWithin(Wear, 410);
        if (Interlocked.CompareExchange(ref lidRead, null, req) == req && !reset && LidReply != null)
            LidReply(req.epoch, data == null || req.age.ElapsedMilliseconds > 500 ? -1 : data[0]);
    }

    public static byte[] BuildValue(int key, byte[] old, int slot, int val)
    {
        if (old == null)
            throw new Exception("未读取到当前值");
        var b = (byte[])old.Clone();
        switch (key)
        {
            case ANC:
                if (slot == DeepCategory)
                {
                    b[0] = 0;
                    if (b[1] != 2 && b[1] < 5)
                        b[1] = 2;
                }

                if (slot == 0)
                    b[0] = (byte)val;
                if (slot == 1)
                {
                    b[0] = 0;
                    b[1] = (byte)val;
                }

                if (slot == 2)
                {
                    b[0] = 2;
                    b[2] = (byte)val;
                }

                if (b[0] > 2 || b[1] > 7 || b[2] < 1 || b[2] > 2)
                    throw new ArgumentException();
                break;
            case EQ:
            case Game:
                b[0] = (byte)val;
                break;
            case Scene:
                if (slot == 1)
                    b[0] = 1;
                b[slot] = (byte)val;
                break;
            case Keys:
            case Slide:
                int j = key == Keys ? 1 : 0;
                if (key == Keys && b[0] != 7)
                    throw new Exception("当前机型的开关组合未验证");
                b[j] = (byte)((b[j] & ~slot) | (val == 1 ? slot : 0));
                break;
            case Hold:
            case Triple:
            case Double:
                b[slot] = (byte)(val + (key == Double ? slot * 16 : 0));
                break;
            default:
                throw new ArgumentException();
        }

        return b;
    }

    public void Change(int key, int slot, int val, string peer)
    {
        if (key == Devices || key == Dual)
        {
            var list = DecodeDevices(Query(Devices), local);
            var me = list.SingleOrDefault(p => p.Local && p.Connected);
            if (me == null)
                throw new Exception("无法确认本机连接，未发送");
            if (key == Dual)
            {
                if (list.Any(p => !p.Local && p.Connected && p.Name != "vivo X90 Pro Plus"))
                    throw new Exception("存在其他连接，未更改");
                Send(Dual, me.Addr.Concat(new byte[] { (byte)val }).ToArray());
            }
            else
            {
                var phone = list.SingleOrDefault(p => !p.Local && p.Key == peer && p.Name == "vivo X90 Pro Plus");
                if (phone == null || list.Any(p => p.Connected && !p.Local && p.Key != peer))
                    throw new Exception("设备列表有变化，请刷新");
                Send(74, me.Addr.Concat(new byte[] { 1 }).Concat(phone.Addr).Concat(new byte[] { (byte)val }).ToArray());
            }

            for (int i = 0; i < 12; i++)
            {
                Thread.Sleep(700);
                var sw = Query(Dual);
                var current = DecodeDevices(Query(Devices), local);
                if (key == Dual && sw != null && sw[0] == val)
                    return;
                if (key == Devices && current.Any(p => p.Key == peer && p.Connected == (val == 1)))
                    return;
            }

            throw new Exception("连接状态还未确认，请刷新");
        }

        byte[] old = Query(key);
        byte[] target = BuildValue(key, old, slot, val);
        if (old.SequenceEqual(target))
            return;
        Send(key, key == Double ? new byte[] { target[slot] } : target);
        Thread.Sleep(200);
        for (int i = 0; i < 3; i++)
        {
            byte[] got = Query(key);
            if (got != null && got.SequenceEqual(target))
                return;
            Thread.Sleep(280);
        }

        throw new Exception("耳机未确认此设置，已保留回读值");
    }

    readonly AutoResetEvent signal = new AutoResetEvent(false);
    Action job;
    public bool Queue(Action work)
    {
        if (!live || Interlocked.CompareExchange(ref job, work, null) != null)
            return false;
        signal.Set();
        return true;
    }

    public volatile bool eco = true, auto = true, retry = true;
    volatile bool force, reset;
    public static int Gap(bool visible, bool save)
    {
        return visible ? 1500 : save ? 30000 : 6000;
    }

    public static int Delay(bool visible, bool save, int failures)
    {
        return visible || !save ? 5500 : failures < 2 ? 5500 : failures < 4 ? 15000 : 30000;
    }

    public void Wake()
    {
        signal.Set();
    }

    public void Resume()
    {
        reset = true;
        signal.Set();
    }

    public void Refresh(bool manual = true)
    {
        if (!live)
            force = true;
        else if (manual)
            Interlocked.Exchange(ref syncRequested, 2);
        else
            Interlocked.CompareExchange(ref syncRequested, 1, 0);
        signal.Set();
    }

    void Sync(bool manual)
    {
        int read = 0;
        foreach (int k in Fields)
        {
            if (ended)
                return;
            CheckLid();
            if (Query(k) != null)
                read++;
            else
                Missing(k);
        }

        if (manual || read < Fields.Length)
            Refreshed(read == Fields.Length ? "已刷新全部设置" : read == 0 ? "刷新失败，耳机未响应" : "仅刷新了 " + read + "/" + Fields.Length + " 项，请重试");
    }

    void Close()
    {
        RequestLid(0);
        live = false;
        try
        {
            if (socket != null)
                socket.Dispose();
        }
        catch
        {
        }

        try
        {
            if (device != null)
                device.Dispose();
        }
        catch
        {
        }

        socket = null;
        device = null;
        pending.Clear();
        receive = null;
        dirty.Clear();
        Interlocked.Exchange(ref syncRequested, 0);
    }

    public void Start(Func<string> addr)
    {
        var th = new Thread(() =>
        {
            int failures = 0;
            bool once = false;
            while (!ended)
            {
                if (!force && !(once ? retry : auto))
                {
                    Link(false, "等待手动连接");
                    signal.WaitOne();
                    continue;
                }

                force = false;
                reset = false;
                try
                {
                    Open(addr());
                    Thread.Sleep(280);
                    if (Query(Wear) == null && Query(ANC) == null)
                        throw new IOException();
                    live = true;
                    once = true;
                    failures = 0;
                    Link(true, "已连接");
                    Sync(false);
                    int index = 0;
                    int misses = 0;
                    var lastPoll = Stopwatch.StartNew();
                    while (!ended)
                    {
                        if (reset)
                            throw new IOException();
                        var j = Interlocked.Exchange(ref job, null);
                        if (j != null)
                        {
                            try
                            {
                                j();
                                Done("已从耳机确认");
                            }
                            catch (Exception ex)
                            {
                                Done(ex.GetType() == typeof(Exception) ? ex.Message : "操作未确认，请重试");
                                if (ex is IOException)
                                    throw;
                            }
                        }

                        int request = Interlocked.Exchange(ref syncRequested, 0);
                        if (request != 0)
                            Sync(request == 2);
                        CheckLid();
                        if (lastPoll.ElapsedMilliseconds >= Gap(foreground, eco))
                        {
                            int k = eco && !foreground ? Battery : Fields[index++ % Fields.Length];
                            if (Query(k) == null)
                                misses++;
                            else
                                misses = 0;
                            if (misses >= 3 || device.ConnectionStatus != BluetoothConnectionStatus.Connected)
                                throw new IOException();
                            lastPoll.Restart();
                        }

                        if (dirty.Count > 0)
                        {
                            RefreshChanged();
                            continue;
                        }

                        var f = Frame(Math.Max(1, Gap(foreground, eco) - (int)lastPoll.ElapsedMilliseconds), true);
                        int c;
                        if (f != null)
                            Parse(f, out c);
                    }
                }
                catch (Exception e)
                {
                    if (!ended)
                        Link(false, e.GetType() == typeof(Exception) ? e.Message : "等待蓝牙连接");
                }
                finally
                {
                    Close();
                    if (Interlocked.Exchange(ref job, null) != null)
                        Done("连接已断开");
                }

                if (!ended && !force && !reset && (once ? retry : auto))
                    signal.WaitOne(Delay(foreground, eco, ++failures));
            }
        });
        th.IsBackground = true;
        th.Start();
    }

    public void Dispose()
    {
        ended = true;
        signal.Set();
        try
        {
            if (socket != null)
                socket.Dispose();
        }
        catch
        {
        }
    }
}
