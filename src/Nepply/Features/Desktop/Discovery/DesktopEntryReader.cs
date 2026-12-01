using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Nepply.Modules.Desktop;
using DesktopIconModel = Nepply.Models.DesktopIcon;
using static Nepply.Helpers.NativeInterop;

namespace Nepply.Services;

/// <summary>What a Desktop read asks the system for; tests replace these to fail one entry on purpose.</summary>
internal sealed record DesktopReadSource(string[] Roots,
    Func<bool, DesktopScanIssues, IReadOnlyList<NativeDesktopNamespace.Entry>> Namespace,
    Func<string, FileAttributes> Attributes);

/// <summary>One STA operation owns native discovery and all temporary icon/COM resources.</summary>
internal static class DesktopEntryReader
{
    // 44 DIP Large icon at 200% 4K DPI = 88 px (30,976 B/icon -> >1,080 icons fit inside the 32 MiB budget).
    internal const int HighDpiIconPixels = 88;
    internal const int LegacyCornerThreshold = 48;

    internal static string[] GetDesktopRoots() => [Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
        Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory)];
    internal static Task<List<DesktopIconModel>> ReadNativeAsync(DesktopScanOptions options, string[]? paths, DesktopScanIssues? issues = null) => ShellDesktopReader.RunSta(() =>
        ReadNative(options, paths, new(GetDesktopRoots(), NativeDesktopNamespace.Read, File.GetAttributes), issues ?? new()));
    internal static List<DesktopIconModel> ReadNative(DesktopScanOptions options, string[]? paths, DesktopReadSource source, DesktopScanIssues issues)
    {
        var roots = source.Roots;
        var list = new List<DesktopIconModel>();
        var cache = new Dictionary<int, BitmapSource>();
        long remainingPixels = DesktopImageBudget.MaximumDecodedBytes;
        IImageList? imageList = null;
        IImageList? jumboList = null;
        try
        {
            Guid iid = IID_IImageList;
            SHGetImageList(SHIL_EXTRALARGE, ref iid, out imageList);
            SHGetImageList(SHIL_JUMBO, ref iid, out jumboList);
            if (paths == null)
            {
                foreach (var root in roots.Distinct(StringComparer.OrdinalIgnoreCase)) ScanFolder(root, list, cache, imageList, jumboList, options, ref remainingPixels, source.Attributes, issues);
                var known = list.Select(i => i.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
                foreach (var item in ShellDesktopReader.ReadFrom(source, options.ShowHiddenFiles, options.ShowSystemIcons, issues))
                {
                    if (!known.Add(item.Path)) continue;
                    RequireItemCapacity(list.Count);
                    if (remainingPixels > 0) item.Icon = RetainImage(GetShellIcon(item.Path) ?? GetFileIcon(item.Path, cache, imageList, jumboList), cache, ref remainingPixels);
                    list.Add(item);
                }
                // Nothing readable while something failed is not an empty Desktop.
                if (list.Count == 0 && issues.Count > 0) throw new IOException("No Desktop entry could be read.");
            }
            else
            {
                if (paths.Length > DesktopChangeBatch.MaximumPaths || paths.Any(p => !DesktopChangeBatch.IsDirectChild(p, roots)))
                    throw new InvalidDataException("Partial Desktop request escapes its roots.");
                foreach (var root in roots) _ = File.GetAttributes(root);
                int alreadySkipped = issues.Count;
                foreach (var path in paths) ReadEntryIsolated(path, Path.GetDirectoryName(path)!, list, cache, imageList, jumboList, options, ref remainingPixels, source.Attributes, issues);
                DesktopScanIssues.RequireSomeRead(paths.Length, issues.Count - alreadySkipped, "the changed Desktop entries");
                foreach (var root in roots) _ = File.GetAttributes(root);
            }
            foreach (var item in list)
                item.GroupIdentity = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(
                    options.MergeEquivalentShortcuts ? ShellDesktopReader.DestinationIdentity(item) : ShellDesktopReader.Identity(item))));
            return list;
        }
        finally
        {
            if (jumboList != null) Marshal.ReleaseComObject(jumboList);
            if (imageList != null) Marshal.ReleaseComObject(imageList);
        }
    }

    internal static void ScanFolder(string folderPath, List<DesktopIconModel> list, Dictionary<int, BitmapSource> cache, IImageList? imageList, DesktopScanOptions options, ref long remainingPixels,
        Func<string, FileAttributes> attributes, DesktopScanIssues issues)
        => ScanFolder(folderPath, list, cache, imageList, null, options, ref remainingPixels, attributes, issues);

    internal static void ScanFolder(string folderPath, List<DesktopIconModel> list, Dictionary<int, BitmapSource> cache, IImageList? imageList, IImageList? jumboList, DesktopScanOptions options, ref long remainingPixels,
        Func<string, FileAttributes> attributes, DesktopScanIssues issues)
    {
        // An unavailable source is not an empty Desktop. Abort publication so
        // the last complete snapshot survives access errors and redirection gaps.
        if (string.IsNullOrWhiteSpace(folderPath)) throw new IOException("Desktop location is unavailable.");

        try
        {
            var entries = ReadFolderEntries(folderPath);
            int alreadySkipped = issues.Count;

            foreach (var entry in entries)
                ReadEntryIsolated(entry, folderPath, list, cache, imageList, jumboList, options, ref remainingPixels, attributes, issues);
            DesktopScanIssues.RequireSomeRead(entries.Length, issues.Count - alreadySkipped, folderPath);
            // Losing the source is not equivalent to an empty, successful scan.
            _ = File.GetAttributes(folderPath);
        }
        catch (Exception ex) { throw new IOException("Desktop source could not be read completely: " + folderPath, ex); }
    }

    private static void ReadEntryIsolated(string entry, string root, List<DesktopIconModel> list, Dictionary<int, BitmapSource> cache, IImageList? imageList, IImageList? jumboList, DesktopScanOptions options, ref long remainingPixels,
        Func<string, FileAttributes> attributes, DesktopScanIssues issues)
    {
        try { ReadFileEntry(entry, root, list, cache, imageList, jumboList, options, ref remainingPixels, attributes); }
        catch (InvalidDataException) { throw; } // The item budget limits the whole read, not this entry.
        catch (Exception ex)
        {
            // This throws when the root went too: then the source is lost, not one entry.
            _ = File.GetAttributes(root);
            issues.Skip(entry, ex);
        }
    }

    private static void ReadFileEntry(string entry, string root, List<DesktopIconModel> list, Dictionary<int, BitmapSource> cache, IImageList? imageList, IImageList? jumboList, DesktopScanOptions options, ref long remainingPixels,
        Func<string, FileAttributes> readAttributes)
    {
        var attributes = ReadEntryAttributes(entry, root, readAttributes);
        if (attributes == null || (!options.ShowHiddenFiles && (attributes.Value & FileAttributes.Hidden) != 0)) return;
        string name = Path.GetFileName(entry);
        if (name.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)) return;
        RequireItemCapacity(list.Count);
        bool isDirectory = (attributes.Value & FileAttributes.Directory) != 0;
        if (!isDirectory && Path.GetExtension(entry).ToLowerInvariant() is ".lnk" or ".url") name = Path.GetFileNameWithoutExtension(entry);
        var icon = remainingPixels > 0 ? RetainImage(GetFileIcon(entry, cache, imageList, jumboList), cache, ref remainingPixels) : null;
        list.Add(new DesktopIconModel { Name = name, Path = entry, Icon = icon, IsSystemIcon = false, IsDirectory = isDirectory });
    }
    internal static ImageSource? RetainImage(ImageSource? image, Dictionary<int, BitmapSource> cache, ref long remaining)
    {
        if (image is not BitmapSource bitmap) return null;
        if (bitmap.PixelWidth is <= 0 or > DesktopImageBudget.MaximumDimension
            || bitmap.PixelHeight is <= 0 or > DesktopImageBudget.MaximumDimension)
        {
            cache.Clear(); // Release any newly cached image rejected by dimension limits without exhausting remaining budget.
            return null;
        }
        long bytes = (long)bitmap.PixelWidth * bitmap.PixelHeight * 4;
        if (bytes > remaining)
        {
            cache.Clear(); // Release any newly cached image rejected by the producer budget.
            remaining = 0;
            return null;
        }
        remaining -= bytes; // Conservative: count each presented item, even when a bitmap is shared.
        return bitmap;
    }

    internal static string[] ReadFolderEntries(string path) => ReadBoundedEntries(Directory.EnumerateFileSystemEntries(path));
    internal static string[] ReadBoundedEntries(IEnumerable<string> entries)
    {
        var result = new List<string>();
        foreach (var entry in entries)
        {
            RequireItemCapacity(result.Count);
            result.Add(entry);
        }
        return result.ToArray();
    }
    private static void RequireItemCapacity(int count)
    {
        if (count >= DesktopImageBudget.MaximumEntries) throw new InvalidDataException("Desktop enumeration exceeds the item budget.");
    }
    internal static FileAttributes? ReadEntryAttributes(string entry, string root, Func<string, FileAttributes>? read = null)
    {
        try { return read != null ? read(entry) : File.GetAttributes(entry); }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            _ = File.GetAttributes(root); // Preserve root access/unavailability failures.
            return null;
        }
    }
    private static ImageSource? GetShellIcon(string path)
    {
        IntPtr pidl = IntPtr.Zero; var info = new SHFILEINFO();
        try
        {
            if (SHParseDisplayName(path, IntPtr.Zero, out pidl, 0, out _) != 0) return null;
            if (SHGetFileInfoPidl(pidl, 0, ref info, (uint)Marshal.SizeOf<SHFILEINFO>(), 0x100 | 0x8) == IntPtr.Zero || info.hIcon == IntPtr.Zero) return null;
            var image = Imaging.CreateBitmapSourceFromHIcon(info.hIcon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            image.Freeze(); return image;
        }
        catch { return null; }
        finally { if (info.hIcon != IntPtr.Zero) DestroyIcon(info.hIcon); if (pidl != IntPtr.Zero) Marshal.FreeCoTaskMem(pidl); }
    }

    internal static bool HasPixelsOutsideTopLeft(BitmapSource bitmap, int threshold = LegacyCornerThreshold)
    {
        int width = bitmap.PixelWidth, height = bitmap.PixelHeight;
        if (width <= threshold && height <= threshold) return false;
        BitmapSource bgra = bitmap.Format == PixelFormats.Bgra32 || bitmap.Format == PixelFormats.Pbgra32
            ? bitmap
            : new FormatConvertedBitmap(bitmap, PixelFormats.Bgra32, null, 0);
        int stride = width * 4;
        var pixels = System.Buffers.ArrayPool<byte>.Shared.Rent(stride * height);
        try
        {
            bgra.CopyPixels(pixels, stride, 0);
            for (int y = 0; y < height; y++)
            {
                int xStart = y < threshold ? Math.Min(threshold, width) : 0;
                int rowOffset = y * stride;
                for (int x = xStart; x < width; x++)
                {
                    if (pixels[rowOffset + x * 4 + 3] > 8) return true;
                }
            }
            return false;
        }
        finally { System.Buffers.ArrayPool<byte>.Shared.Return(pixels); }
    }

    internal static BitmapSource DownscaleIcon(BitmapSource source, int targetPixels = HighDpiIconPixels)
    {
        if (source.PixelWidth <= targetPixels && source.PixelHeight <= targetPixels)
        {
            if (!source.IsFrozen) source.Freeze();
            return source;
        }
        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
        using (var context = visual.RenderOpen())
        {
            context.DrawImage(source, new Rect(0, 0, targetPixels, targetPixels));
        }
        var scaled = new RenderTargetBitmap(targetPixels, targetPixels, 96, 96, PixelFormats.Pbgra32);
        scaled.Render(visual);
        scaled.Freeze();
        return scaled;
    }

    private static ImageSource? GetFileIcon(string path, Dictionary<int, BitmapSource>? cache = null, IImageList? imageList = null, IImageList? jumboList = null)
    {
        var shinfo = new SHFILEINFO();
        IntPtr hIcon = IntPtr.Zero;
        IntPtr jumboIcon = IntPtr.Zero;
        bool localImageList = false;

        try
        {
            // 1. Get the icon index from SHGetFileInfo
            if (SHGetFileInfo(path, 0, ref shinfo, (uint)Marshal.SizeOf(shinfo), SHGFI_SYSICONINDEX) == IntPtr.Zero) return null;

            if (cache != null && cache.TryGetValue(shinfo.iIcon, out var cachedIcon))
            {
                return cachedIcon;
            }

            if (jumboList != null && jumboList.GetIcon(shinfo.iIcon, ILD_TRANSPARENT, out jumboIcon) == 0 && jumboIcon != IntPtr.Zero)
            {
                var jumboSource = Imaging.CreateBitmapSourceFromHIcon(
                    jumboIcon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                // Legacy executables without a 256x256 icon render only in the top-left 48x48 corner of SHIL_JUMBO.
                if (HasPixelsOutsideTopLeft(jumboSource))
                {
                    var crisp = DownscaleIcon(jumboSource);
                    if (cache != null) cache[shinfo.iIcon] = crisp;
                    return crisp;
                }
            }

            if (imageList == null)
            {
                Guid iid = IID_IImageList;
                int hResult = SHGetImageList(SHIL_EXTRALARGE, ref iid, out imageList);
                localImageList = (hResult == 0 && imageList != null);
            }

            if (imageList != null)
            {
                // 3. Extract hIcon from IImageList
                imageList.GetIcon(shinfo.iIcon, ILD_TRANSPARENT, out hIcon);
            }

            // --- FALLBACK ---
            if (hIcon == IntPtr.Zero)
            {
                // If SHGetImageList fails, fall back to the default SHGetFileInfo icon (32x32)
                SHGetFileInfo(path, 0, ref shinfo, (uint)Marshal.SizeOf(shinfo), SHGFI_ICON | SHGFI_LARGEICON);
                hIcon = shinfo.hIcon;

                // Clear shinfo.hIcon after taking ownership in hIcon to avoid a double-free
                shinfo.hIcon = IntPtr.Zero;
            }

            if (hIcon == IntPtr.Zero) return null;

            // 4. Create the BitmapSource
            var iconSource = Imaging.CreateBitmapSourceFromHIcon(
                hIcon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            iconSource.Freeze();

            if (cache != null)
            {
                cache[shinfo.iIcon] = iconSource;
            }
            return iconSource;
        }
        catch { return null; }
        finally
        {
            if (jumboIcon != IntPtr.Zero)
            {
                DestroyIcon(jumboIcon);
            }

            // Release the GDI object (hIcon)
            if (hIcon != IntPtr.Zero)
            {
                DestroyIcon(hIcon);
            }

            // Ensure shinfo.hIcon is released if an exception occurred before ownership was transferred
            if (shinfo.hIcon != IntPtr.Zero)
            {
                DestroyIcon(shinfo.hIcon);
            }

            // Release the COM object (IImageList)
            if (localImageList && imageList != null)
            {
                Marshal.ReleaseComObject(imageList);
            }
        }
    }
}
