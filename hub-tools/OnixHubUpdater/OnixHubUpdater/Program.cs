using System.Runtime.InteropServices;

namespace OnixHubUpdater
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main(string[] args)
        {
            AddNativeLibraryFolder();

            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();
            if (!UpdaterOptions.TryParse(args, out var options, out var error))
            {
                MessageBox.Show(error, "ONIX Hub Updater", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            Application.Run(new UpdaterApp(options));
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern IntPtr AddDllDirectory(string newDirectory);

        // NB: liboni loads its drivers, such as libonidriver_riffa.dll and the
        // riffa.dll it needs, with LoadLibraryEx(LOAD_LIBRARY_SEARCH_DEFAULT_DIRS).
        // That searches the exe's folder and folders added with AddDllDirectory.
        // The portable build extracts the DLLs to a temporary folder, which
        // AppContext.BaseDirectory names, so add it. In other builds this is the
        // exe's folder, which is searched anyway.
        static void AddNativeLibraryFolder()
        {
            AddDllDirectory(AppContext.BaseDirectory);
        }
    }
}
