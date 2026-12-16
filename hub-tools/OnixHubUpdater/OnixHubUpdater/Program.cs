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
    }
}