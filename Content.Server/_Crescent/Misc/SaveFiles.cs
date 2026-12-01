using System.IO;
using System.Text;
using Robust.Shared.ContentPack;
using Robust.Shared.Utility;

namespace Content.Server._Crescent.Misc;

public enum SaveRead : byte
{
    Missing,
    Loaded,
    Broken,
}

// write to .tmp and swap it in, old file stays as .bak
public static class SaveFiles
{
    public static ResPath Backup(ResPath path)
    {
        return path.WithName($"{path.FilenameWithoutExtension}.bak.{path.Extension}");
    }

    public static void Write(IWritableDirProvider dir, ResPath path, string text)
    {
        var temp = path.WithName(path.Filename + ".tmp");
        dir.CreateDir(path.Directory);

        using (var stream = dir.Open(temp, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            stream.Write(Encoding.UTF8.GetBytes(text));
            if (stream is FileStream file)
                file.Flush(true);
        }

        Swap(dir, temp, path, Backup(path));
    }

    public static void Swap(IWritableDirProvider dir, ResPath temp, ResPath path, ResPath backup)
    {
        if (dir.RootDir is not { } root)
        {
            // in memory (tests)
            if (dir.Exists(path))
            {
                if (dir.Exists(backup))
                    dir.Delete(backup);

                dir.Rename(path, backup);
            }

            dir.Rename(temp, path);
            return;
        }

        var from = FullPath(root, temp);
        var to = FullPath(root, path);
        var old = FullPath(root, backup);

        // flush first
        using (var file = new FileStream(from, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            file.Flush(true);
        }

        if (!File.Exists(to))
        {
            File.Move(from, to);
            return;
        }

        try
        {
            File.Replace(from, to, old, ignoreMetadataErrors: true);
        }
        catch (IOException)
        {
            // replace fails if the file is open somewhere
            File.Copy(to, old, true);
            File.Move(from, to, true);
        }
    }

    // broken files get moved aside
    public static SaveRead Read(IWritableDirProvider dir, ResPath path, ISawmill log, Action<string> read)
    {
        var broken = false;
        foreach (var file in new[] { path, Backup(path) })
        {
            if (!dir.Exists(file) || !dir.TryReadAllText(file, out var text))
                continue;

            try
            {
                read(text);
                if (file != path)
                    log.Warning($"{path} was missing or broken, loaded {file} instead.");

                return SaveRead.Loaded;
            }
            catch (Exception e)
            {
                broken = true;
                log.Error($"Could not read {file}, moving it aside: {e}");
                SetAside(dir, file, log);
            }
        }

        return broken ? SaveRead.Broken : SaveRead.Missing;
    }

    public static void SetAside(IWritableDirProvider dir, ResPath path, ISawmill log)
    {
        try
        {
            dir.Rename(path, path.WithName($"{path.FilenameWithoutExtension}.broken-{DateTime.UtcNow:yyyyMMdd-HHmmss}.{path.Extension}"));
        }
        catch (Exception e)
        {
            log.Error($"Could not move {path} aside: {e}");
        }
    }

    private static string FullPath(string root, ResPath path)
    {
        return Path.GetFullPath(Path.Join(root, path.Clean().ToRelativeSystemPath()));
    }
}
