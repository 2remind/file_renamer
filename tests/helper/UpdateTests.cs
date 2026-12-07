using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using FileRenamer;

static partial class Tests
{
    // 확인 스레드가 화면에 결과를 넘길 때까지 화면 메시지를 처리한다.
    static void RunCheck(MainForm form, Func<Version> latest)
    {
        var worker = form.CheckForUpdate(latest);
        var watch = Stopwatch.StartNew();
        while (worker.IsAlive && watch.ElapsedMilliseconds < 10000) { Application.DoEvents(); Thread.Sleep(20); }
        Application.DoEvents();
    }

    static void UpdateTests(string dir)
    {
        var now = new Version(1, 1, 0);
        Check("버전: 새 버전이면 알려 줌", UpdateCheck.Newer("{ \"version\": \"1.2.0\" }", now) == new Version(1, 2, 0));
        Check("버전: 자릿수는 숫자로 비교", UpdateCheck.Newer("{\"version\":\"1.10.0\"}", new Version(1, 9, 0)) == new Version(1, 10, 0));
        Check("버전: 같으면 없음", UpdateCheck.Newer("{\"version\":\"1.1.0\"}", now) == null);
        Check("버전: 낮으면 없음", UpdateCheck.Newer("{\"version\":\"1.0.9\"}", now) == null);
        Check("버전: 알 수 없는 내용이면 없음", UpdateCheck.Newer("<html>차단된 페이지</html>", now) == null && UpdateCheck.Newer("{\"version\":\"abc\"}", now) == null && UpdateCheck.Newer(null, now) == null);

        Check("주소: 이 저장소를 가리킴",
            UpdateCheck.VersionUrl == "https://raw.githubusercontent.com/2remind/file_renamer/main/version.json" &&
            UpdateCheck.ReleasePage == "https://github.com/2remind/file_renamer/releases/latest", UpdateCheck.VersionUrl);

        string here = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        var file = Path.GetFullPath(Path.Combine(here, "..", "..", "version.json"));
        Check("버전: version.json과 프로그램 버전이 같음", File.Exists(file) && UpdateCheck.Newer(File.ReadAllText(file), new Version(0, 0, 0)) == UpdateCheck.Current, UpdateCheck.Current.ToString());

        var temp = Path.Combine(dir, "remote-version.json");
        File.WriteAllText(temp, "{\"version\":\"99.0.0\"}");
        Check("확인: 주소에서 읽어 옴", UpdateCheck.Latest(new Uri(temp).AbsoluteUri, 5000) == new Version(99, 0, 0));
        Check("확인: 접속할 수 없으면 조용히 없음", UpdateCheck.Latest("http://127.0.0.1:1/version.json", 3000) == null);
        var silent = new TcpListener(IPAddress.Loopback, 0); // 연결만 받고 대답하지 않는 서버
        silent.Start();
        var watch = Stopwatch.StartNew();
        var none = UpdateCheck.Latest("http://127.0.0.1:" + ((IPEndPoint)silent.LocalEndpoint).Port + "/", 2000);
        silent.Stop();
        Check("확인: 대답이 없으면 기다리다 그만둠", none == null && watch.ElapsedMilliseconds < 8000, watch.ElapsedMilliseconds.ToString());

        using (var form = new MainForm(new OrgStore(Path.Combine(dir, "orgs.xml")), Path.Combine(dir, "settings.xml")))
        {
            var asked = new List<string>(); var opened = new List<string>(); bool answer = false;
            form.Confirm = q => { asked.Add(q); return answer; };
            form.Notify = m => { };
            form.OpenPage = u => opened.Add(u);
            ShowOffscreen(form);
            RunCheck(form, () => null);
            Check("화면: 새 버전이 없으면 묻지 않음", asked.Count == 0);
            RunCheck(form, () => new Version(99, 0, 0));
            Check("화면: 새 버전이 있으면 물음", asked.Count == 1 && asked[0].Contains("v99.0.0") && asked[0].Contains("v" + UpdateCheck.Current), string.Join("/", asked));
            Check("화면: 아니요면 열지 않음", opened.Count == 0);
            answer = true;
            RunCheck(form, () => new Version(99, 0, 0));
            Check("화면: 예면 내려받기 페이지를 엶", opened.Count == 1 && opened[0] == UpdateCheck.ReleasePage, string.Join("/", opened));
            form.OpenPage = u => { throw new InvalidOperationException("x"); };
            RunCheck(form, () => new Version(99, 0, 0));
            Check("화면: 페이지를 못 열면 알림", form.Status.Text.Contains(UpdateCheck.ReleasePage), form.Status.Text);
        }
    }
}
