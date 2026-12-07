using System;
using System.IO;

namespace FileRenamer
{
    // 목록의 파일 한 줄.
    class FileEntry
    {
        public string LoadedName;   // 불러올 때의 이름. 목록에서 빠질 때까지 바뀌지 않는다.
        public string Dir;
        public string CurrentName;  // 디스크의 현재 이름
        public string NewStem;      // 미리보기 이름의 이름 부분
        public string NewExt;       // 미리보기 이름의 확장자(점 제외)
        public string MatchedOrg;   // null=번호를 직제순으로 붙이지 않음, ""=못 찾음

        public string NewName { get { return NameParts.Join(NewStem, NewExt); } }

        public void SetNewName(string name)
        {
            string stem, ext;
            NameParts.Split(name, out stem, out ext);
            NewStem = stem;
            NewExt = ext;
        }

        public string FullPath { get { return Path.Combine(Dir, CurrentName); } }
        public bool Changed { get { return !string.Equals(NewName, CurrentName, StringComparison.Ordinal); } }
    }
}
