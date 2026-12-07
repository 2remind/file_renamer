using System;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace FileRenamer
{
    // 이 저장소의 version.json을 읽어 새 버전이 있는지 본다. 읽기만 하며 아무 내용도 보내지 않는다.
    public static class UpdateCheck
    {
        public const string VersionUrl = "https://raw.githubusercontent.com/2remind/file_renamer/main/version.json";
        public const string ReleasePage = "https://github.com/2remind/file_renamer/releases/latest";

        public static Version Current
        {
            get { var v = Assembly.GetExecutingAssembly().GetName().Version; return new Version(v.Major, v.Minor, v.Build); }
        }

        // 내용에 current보다 높은 버전이 적혀 있으면 그 버전, 아니면 null
        public static Version Newer(string json, Version current)
        {
            var m = Regex.Match(json ?? "", "\"version\"\\s*:\\s*\"(\\d{1,5})\\.(\\d{1,5})\\.(\\d{1,5})\"");
            if (!m.Success) return null;
            var found = new Version(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value));
            return found > current ? found : null;
        }

        // 새 버전을 돌려준다. 인터넷이 안 되거나 차단되어 있으면 알리지 않고 null.
        public static Version Latest(string url, int timeoutMs)
        {
            try
            {
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; // TLS 1.2 (GitHub)
                using (var client = new TimedClient { TimeoutMs = timeoutMs, Encoding = Encoding.UTF8 })
                    return Newer(client.DownloadString(url), Current);
            }
            catch (Exception) { return null; }
        }

        class TimedClient : WebClient
        {
            public int TimeoutMs;

            protected override WebRequest GetWebRequest(Uri address)
            {
                var request = base.GetWebRequest(address);
                request.Timeout = TimeoutMs;
                return request;
            }
        }
    }
}
