using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Xml;

namespace AppLayout
{
    internal static class PackagedLaunch
    {
        const int MoreData = 122;
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern int PackageFamilyNameFromFullName(string fullName, ref uint length, StringBuilder family);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern int GetPackagesByPackageFamily(string family, ref uint count, IntPtr names, ref uint length, IntPtr buffer);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern int GetPackagePathByFullName(string fullName, ref uint length, StringBuilder path);

        internal static string Resolve(string exePath)
        {
            if (string.IsNullOrEmpty(exePath) || !Path.IsPathRooted(exePath)) return "";
            try
            {
                string full = Path.GetFullPath(exePath);
                string marker = @"\WindowsApps\";
                int start = full.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
                if (start < 0) return "";
                start += marker.Length;
                int end = full.IndexOf('\\', start);
                if (end < 0) return "";
                string originalRoot = full.Substring(0, start - 1);
                string original = full.Substring(start, end - start);
                uint length = 256;
                var family = new StringBuilder((int)length);
                if (PackageFamilyNameFromFullName(original, ref length, family) != 0) return "";
                string relative = full.Substring(end + 1);
                uint count = 0;
                length = 0;
                if (GetPackagesByPackageFamily(family.ToString(), ref count, IntPtr.Zero, ref length, IntPtr.Zero) != MoreData) return "";
                var pointers = Marshal.AllocHGlobal(checked((int)count * IntPtr.Size));
                try
                {
                    var buffer = Marshal.AllocHGlobal(checked((int)length * 2));
                    try
                    {
                        if (GetPackagesByPackageFamily(family.ToString(), ref count, pointers, ref length, buffer) != 0) return "";
                        string selected = "";
                        for (int i = 0; i < count; i++)
                        {
                            string name = Marshal.PtrToStringUni(Marshal.ReadIntPtr(pointers, i * IntPtr.Size));
                            uint size = 0;
                            if (GetPackagePathByFullName(name, ref size, null) != MoreData) continue;
                            var directory = new StringBuilder((int)size);
                            if (GetPackagePathByFullName(name, ref size, directory) != 0) continue;
                            if (!string.Equals(originalRoot, Path.GetDirectoryName(directory.ToString()), StringComparison.OrdinalIgnoreCase)) continue;
                            string manifest = Path.Combine(directory.ToString(), "AppxManifest.xml");
                            using (var reader = XmlReader.Create(manifest, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }))
                            {
                                var document = new XmlDocument { XmlResolver = null };
                                document.Load(reader);
                                var namespaces = new XmlNamespaceManager(document.NameTable);
                                namespaces.AddNamespace("p", document.DocumentElement.NamespaceURI);
                                foreach (XmlElement app in document.SelectNodes("/p:Package/p:Applications/p:Application", namespaces))
                                {
                                    if (!string.Equals(relative, app.GetAttribute("Executable").Replace('/', '\\'), StringComparison.OrdinalIgnoreCase)) continue;
                                    string id = app.GetAttribute("Id");
                                    if (id.Length == 0 || (selected.Length != 0 && selected != id)) return "";
                                    selected = id;
                                }
                            }
                        }
                        return selected.Length == 0 ? "" : family + "!" + selected;
                    }
                    finally { Marshal.FreeHGlobal(buffer); }
                }
                finally { Marshal.FreeHGlobal(pointers); }
            }
            catch (EntryPointNotFoundException) { return ""; }
            catch (IOException) { return ""; }
            catch (UnauthorizedAccessException) { return ""; }
            catch (XmlException) { return ""; }
            catch (ArgumentException) { return ""; }
        }
    }
}
