using System;
using System.IO;
using System.Text;
using FileRenamer;

static class GenOrgs
{
    static int Main(string[] args)
    {
        if (args.Length != 2) { Console.Error.WriteLine("사용법: GenOrgs <xlsx> <tsv>"); return 1; }
        OrgData d = OrgData.FromRows(XlsxReader.ReadRows(args[0]));
        File.WriteAllText(args[1], d.ToTsv(), new UTF8Encoding(false));
        int n = 0;
        foreach (OrgRegion r in d.Regions) n += r.Orgs.Count;
        Console.WriteLine(d.Regions.Count + "개 지역, " + n + "곳 -> " + args[1]);
        return 0;
    }
}
