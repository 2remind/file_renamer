using System;
using System.IO;

static partial class Tests
{
    static int passed, failed;

    static void Check(string name, bool ok, string detail = "")
    {
        if (ok) { passed++; Console.WriteLine("PASS " + name); }
        else { failed++; Console.WriteLine("FAIL " + name + (detail == "" ? "" : " — " + detail)); }
    }

    static string NewTempDir()
    {
        string dir = Path.Combine(Path.GetTempPath(), "FileRenamerTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    [STAThread]
    static int Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        if (args.Length > 0 && args[0] == "screen") { ScreenShot(); return 0; }
        RulesTests();
        OrgMatcherTests();
        string orgDir = NewTempDir();
        try { OrgDataTests(orgDir); } finally { Directory.Delete(orgDir, true); }
        string storeDir = NewTempDir();
        try { StoreTests(storeDir); } finally { Directory.Delete(storeDir, true); }
        string listDir = NewTempDir();
        try { ListTests(listDir); } finally { Directory.Delete(listDir, true); }
        string numDir = NewTempDir();
        try { NumberTests(numDir); } finally { Directory.Delete(numDir, true); }
        string valDir = NewTempDir();
        try { ValidatorTests(valDir); } finally { Directory.Delete(valDir, true); }
        string appDir = NewTempDir();
        try { ApplierTests(appDir); } finally { Directory.Delete(appDir, true); }
        string formDir = NewTempDir();
        try { FormTests(formDir); } finally { Directory.Delete(formDir, true); }
        string edDir = NewTempDir();
        try { OrgEditorTests(edDir); } finally { Directory.Delete(edDir, true); }
        string upDir = NewTempDir();
        try { UpdateTests(upDir); } finally { Directory.Delete(upDir, true); }
        Console.WriteLine("PASS " + passed + " / FAIL " + failed);
        return failed == 0 ? 0 : 1;
    }
}
