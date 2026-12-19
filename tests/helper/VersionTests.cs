using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;

static partial class Tests
{
    // version.json은 MSIX 버전의 원본이라 exe에 적힌 버전과 같아야 한다.
    static void VersionTests()
    {
        string here = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        string json = File.ReadAllText(Path.GetFullPath(Path.Combine(here, "..", "..", "version.json")));
        var v = Assembly.GetExecutingAssembly().GetName().Version;
        string listed = Regex.Match(json, "\"version\"\\s*:\\s*\"([0-9.]+)\"").Groups[1].Value;
        Check("버전: version.json과 프로그램 버전이 같음", listed == v.ToString(3), listed + " / " + v);
    }
}
