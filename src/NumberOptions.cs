using System;

namespace FileRenamer
{
    // 번호 붙이기 설정.
    class NumberOptions
    {
        public bool OrgOrder = true;
        public int Start = 1, Step = 1, Digits = 0;
        public bool Front = true;
        public string Separator = "_";

        // 자릿수 자동: 가장 큰 번호의 자릿수, 최소 2.
        public static int AutoDigits(int start, int step, int count)
        {
            long last = (long)start + (long)step * Math.Max(0, count - 1);
            long max = Math.Max(Math.Abs((long)start), Math.Abs(last));
            return Math.Max(2, max.ToString().Length);
        }
    }
}
