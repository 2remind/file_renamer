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
            // 직제 파일이 망가졌으면 MainForm이 알리고 기본 직제로 시작한다(파일은 덮어쓰지 않는다).
            var form = new MainForm(new OrgStore(OrgStore.DefaultPath), Settings.DefaultPath);
            form.Shown += (s, e) =>
            {
                form.CheckOrgUpdate();
                form.CheckForUpdate(() => UpdateCheck.Latest(UpdateCheck.VersionUrl, 5000));
            };
            Application.Run(form);
        }
    }
}
