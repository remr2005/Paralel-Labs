using System;
using System.Windows.Forms;
using System.Threading;

namespace Lab1
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Thread MyOwnThread = Thread.CurrentThread;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Form1());
        }
    }
}
