using System;
using System.Windows.Forms;
using NotesApp.UI;

namespace NotesApp
{
    internal static class Program
    {
        /// <summary>
        /// Starting point of the application: opens the main window.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.SetHighDpiMode(HighDpiMode.SystemAware);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // If something unexpected goes wrong (for example the notes file cannot be
            // written), show a message instead of crashing the whole application.
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += OnUnexpectedError;

            Application.Run(new MainForm());
        }

        private static void OnUnexpectedError(object sender, System.Threading.ThreadExceptionEventArgs e)
        {
            MessageBox.Show(
                "Something went wrong:\n" + e.Exception.Message,
                "Personal Notes Manager",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
