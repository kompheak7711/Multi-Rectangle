using System;
using System.Threading;
using System.Windows.Forms;

namespace MultiRectangle
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            // Only one copy at a time. A second copy asks the first to show a
            // message, so double-clicking the app again isn't silent.
            using (var mutex = new Mutex(true, @"Local\MultiRectangle.Running", out bool first))
            using (var show = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\MultiRectangle.Show"))
            {
                if (!first)
                {
                    show.Set();
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TrayApp(show));
                GC.KeepAlive(mutex);
            }
        }
    }
}
