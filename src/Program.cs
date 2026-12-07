using System;
using System.Windows.Forms;

namespace FileRenamer
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Form { Text = "파일 이름 일괄 변경 도우미" });
        }
    }
}
