namespace FileRenamer
{
    // 파일 이름을 이름 부분(stem)과 확장자(점 제외)로 나눈다.
    // 점이 없거나 '.'으로 시작하거나 '.'으로 끝나면 전체가 stem이다.
    static class NameParts
    {
        public static void Split(string fileName, out string stem, out string ext)
        {
            int dot = fileName.LastIndexOf('.');
            if (dot <= 0 || dot == fileName.Length - 1)
            {
                stem = fileName;
                ext = "";
                return;
            }
            stem = fileName.Substring(0, dot);
            ext = fileName.Substring(dot + 1);
        }

        public static string Join(string stem, string ext)
        {
            return ext == "" ? stem : stem + "." + ext;
        }
    }
}
