using System;
using System.Windows.Forms;

namespace DashLab
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            // Налаштовуємо вигляд програми та запускаємо головну форму.
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new GameForm());
        }
    }
}
