using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Nocturne
{
    // The gallery may be previewing a different scene from the running wallpaper.
    // Store both, so an unapplied preview never becomes the background on login.
    sealed class Preferences
    {
        public Options Selection = new Options();
        public Options Applied;
        public bool Paused;

        public void Load(string path)
        {
            if (!File.Exists(path)) return;
            var lines = File.ReadAllLines(path);
            Selection.Read(lines);
            Paused = lines.Contains("Paused=True");
            if (lines.Contains("Resume=True"))
            {
                Applied = Selection.Copy();
                Applied.Read(lines.Where(x => x.StartsWith("Applied.", StringComparison.Ordinal))
                    .Select(x => x.Substring(8)).ToArray());
            }
        }
        public void Save(string path)
        {
            var data = Selection.Lines().Concat(new[] { "Paused=" + Paused, "Resume=" + (Applied != null) });
            if (Applied != null) data = data.Concat(Applied.Lines().Select(x => "Applied." + x));
            string scratch = path + ".tmp";
            File.WriteAllLines(scratch, data);
            if (File.Exists(path)) File.Replace(scratch, path, null);
            else File.Move(scratch, path);
        }
    }

    // Opt-in, per-user Windows Startup shortcut. Do not touch the machine-wide folder.
    sealed class SignInShortcut
    {
        const string Description = "Nocturne ASCII wallpapers";
        readonly string linkPath;
        readonly string target = Assembly.GetExecutingAssembly().Location;
        public SignInShortcut(string directory)
        {
            linkPath = Path.Combine(directory, "Nocturne - ASCII wallpapers.lnk");
        }
        public bool Enabled { get { return File.Exists(linkPath) && Shortcut(false); } }
        public void Set(bool enable)
        {
            if (enable) Shortcut(true);
            else if (Enabled) File.Delete(linkPath);
        }
        bool Shortcut(bool create)
        {
            object app = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", true));
            object item = null;
            try
            {
                item = ((dynamic)app).CreateShortcut(linkPath);
                dynamic link = item;
                if (File.Exists(linkPath) && link.Description != Description)
                {
                    if (create) throw new IOException("A different shortcut already uses this name.");
                    return false;
                }
                if (create)
                {
                    link.TargetPath = target;
                    link.WorkingDirectory = Path.GetDirectoryName(target);
                    link.Arguments = "--sign-in";
                    link.Description = Description;
                    link.IconLocation = target + ",0";
                    link.Save();
                }
                return string.Equals((string)link.TargetPath, target, StringComparison.OrdinalIgnoreCase)
                    && link.Arguments == "--sign-in";
            }
            finally
            {
                if (item != null) Marshal.FinalReleaseComObject(item);
                Marshal.FinalReleaseComObject(app);
            }
        }
    }
}
