using System;
using System.Windows.Forms;

namespace Lab5ColorCompare
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new ColorLabForm());
        }
    }
}
