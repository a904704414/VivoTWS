// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.IO.Compression;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Reflection;

static class Artwork
{
    public static BitmapSource[] Images { get; private set; }

    public static bool Ready
    {
        get
        {
            return Images != null;
        }
    }

    public static string Status = "未导入，使用简洁电量视图";
    static readonly string LocalPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VivoTWS", "classic-images.zip");
    // Decode only exact image entries. Never extract arbitrary archive paths.
    static BitmapSource Decode(ZipArchive zip, string name, int width, int height)
    {
        var entry = zip.GetEntry(name);
        if (entry == null || entry.Length < 12 || entry.Length > 4194304)
            throw new InvalidDataException("缺少或损坏的图片 " + name);
        using (var input = entry.Open())
        using (var stream = new MemoryStream())
        {
            var buffer = new byte[8192];
            int read;
            while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
            {
                if (stream.Length + read > entry.Length)
                    throw new InvalidDataException("文件大小异常");
                stream.Write(buffer, 0, read);
            }

            stream.Position = 0;
            var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.None);
            if (decoder.Frames.Count != 1 || decoder.Frames[0].PixelWidth != width || decoder.Frames[0].PixelHeight != height)
                throw new InvalidDataException("图片尺寸不匹配 " + name);
            BitmapSource frame = decoder.Frames[0];
            var result = new WriteableBitmap(new FormatConvertedBitmap(frame, PixelFormats.Pbgra32, null, 0));
            result.Freeze();
            return result;
        }
    }

    static BitmapSource[] Read(Stream stream)
    {
        if (stream.Length > 64 * 1024 * 1024)
            throw new InvalidDataException("文件超过 64 MiB");
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Read, true))
        {
            if (zip.Entries.Count > 1500)
                throw new InvalidDataException("不是支持的素材包");
            bool compact = zip.GetEntry("case.png") != null;
            var images = new BitmapSource[45];
            for (int i = 0; i < 41; i++)
                images[i] = Decode(zip, compact ? i + ".png" : "before_tip_first/" + i.ToString("D3") + ".webp", 1440, 636);
            images[41] = Decode(zip, compact ? "155.png" : "on_tip_first_continue/155.webp", 1440, 636);
            images[42] = Decode(zip, compact ? "left.png" : "left/earbud_left.png", 252, 364);
            images[43] = Decode(zip, compact ? "right.png" : "right/earbud_right.png", 252, 364);
            images[44] = Decode(zip, compact ? "case.png" : "after_tip_circle/682.webp", 1440, 636);
            for (int i = 0; i < 41; i++)
            {
                images[i] = new WriteableBitmap(new CroppedBitmap(images[i], new Int32Rect(400, 0, 640, 636)));
                images[i].Freeze();
            }

            return images;
        }
    }

    public static BitmapSource ClosedCase()
    {
        if (!Ready)
            return null;
        var c = new CroppedBitmap(Images[44], new Int32Rect(804, 129, 501, 380));
        c.Freeze();
        return c;
    }

    public static void Load(bool embeddedOnly = false)
    {
        if (!embeddedOnly)
            foreach (string path in new[]
            {
                LocalPath,
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "VivoTWS.assets.zip")
            })
            {
                if (!File.Exists(path))
                    continue;
                try
                {
                    using (var f = File.OpenRead(path))
                        Images = Read(f);
                    Status = "已加载本地经典素材";
                    return;
                }
                catch (Exception)
                {
                    Status = "本地素材不可用，请重新导入";
                }
            }

        using (var f = Assembly.GetExecutingAssembly().GetManifestResourceStream("classic"))
        {
            if (f != null)
            {
                Images = Read(f);
                Status = "已加载内置经典素材";
            }
        }
    }

    public static void Import(string file)
    {
        ImportTo(file, LocalPath);
    }

    internal static void ImportTo(string file, string destination)
    {
        // Preserve the original file. Cache only the 45 selected images.
        string[] names =
        {
            "155.png",
            "left.png",
            "right.png",
            "case.png"
        };
        Directory.CreateDirectory(Path.GetDirectoryName(destination));
        string tmp = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var source = File.OpenRead(file))
            {
                if (source.Length > 64 * 1024 * 1024)
                    throw new InvalidDataException("文件超过 64 MiB");
                using (var input = new ZipArchive(source, ZipArchiveMode.Read))
                {
                    if (input.Entries.Count > 1500)
                        throw new InvalidDataException("不是支持的素材包");
                    bool compact = input.GetEntry("case.png") != null;
                    using (var stream = File.Open(tmp, FileMode.CreateNew, FileAccess.Write))
                    using (var output = new ZipArchive(stream, ZipArchiveMode.Create))
                    {
                        for (int i = 0; i < 45; i++)
                        {
                            string n = i < 41 ? i + ".png" : names[i - 41];
                            string path = i < 41 ? "before_tip_first/" + i.ToString("D3") + ".webp" : new[]
                            {
                                "on_tip_first_continue/155.webp",
                                "left/earbud_left.png",
                                "right/earbud_right.png",
                                "after_tip_circle/682.webp"
                            }[i - 41];
                            bool bud = i == 42 || i == 43;
                            var frame = Decode(input, compact ? n : path, bud ? 252 : 1440, bud ? 364 : 636);
                            var encoder = new PngBitmapEncoder();
                            encoder.Frames.Add(BitmapFrame.Create(frame));
                            using (var target = output.CreateEntry(n, CompressionLevel.NoCompression).Open())
                            using (var encoded = new MemoryStream())
                            {
                                encoder.Save(encoded);
                                encoded.WriteTo(target);
                            }
                        }
                    }
                }
            }

            BitmapSource[] next;
            using (var f = File.OpenRead(tmp))
                next = Read(f);
            if (File.Exists(destination))
                File.Replace(tmp, destination, null);
            else
                File.Move(tmp, destination);
            Images = next;
            Status = "已加载本地经典素材";
        }
        finally
        {
            if (File.Exists(tmp))
                File.Delete(tmp);
        }
    }
}

partial class Desk
{
    bool importing;
    async void ImportArt()
    {
        if (importing)
            return;
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "导入 TWS 4 Hi-Fi 经典图片包",
            Filter = "ZIP 文件|*.zip",
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) != true)
            return;
        importing = true;
        ShowNote("正在检查本地图片…");
        string path = dialog.FileName;
        try
        {
            await System.Threading.Tasks.Task.Run(() => Artwork.Import(path));
            art = Artwork.ClosedCase();
            Render();
            ShowNote("已导入 45 张图片");
            popup.PreviewCard();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "无法导入，请检查 ZIP 和系统 WebP 支持。原配置未更改。\n" + ex.Message, "素材导入");
        }
        finally
        {
            importing = false;
        }
    }
}
