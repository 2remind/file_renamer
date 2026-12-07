using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace FileRenamer
{
    enum SortColumn { CurrentName, NewName, Folder }

    // 이름을 바꿀 파일 목록과, 미리보기 되돌리기·다시 하기.
    class RenameList
    {
        const int MaxUndo = 100;

        class EntryState
        {
            public FileEntry Entry;
            public string NewName;
            public string MatchedOrg;
        }

        readonly List<FileEntry> items = new List<FileEntry>();
        readonly List<List<EntryState>> undo = new List<List<EntryState>>();
        readonly List<List<EntryState>> redo = new List<List<EntryState>>();

        public event EventHandler Changed;

        public IList<FileEntry> Items { get { return items.AsReadOnly(); } }
        public bool CanUndo { get { return undo.Count > 0; } }
        public bool CanRedo { get { return redo.Count > 0; } }

        List<EntryState> Snapshot()
        {
            return items.Select(e => new EntryState { Entry = e, NewName = e.NewName, MatchedOrg = e.MatchedOrg }).ToList();
        }

        void Restore(List<EntryState> snap)
        {
            items.Clear();
            foreach (EntryState s in snap)
            {
                s.Entry.NewName = s.NewName;
                s.Entry.MatchedOrg = s.MatchedOrg;
                items.Add(s.Entry);
            }
        }

        // 바꾸기 전 스냅숏을 쌓고 다시 하기를 비운다. 바꾼 뒤에는 RaiseChanged를 부른다.
        List<EntryState> PushUndo()
        {
            List<EntryState> snap = Snapshot();
            undo.Add(snap);
            if (undo.Count > MaxUndo) undo.RemoveAt(0);
            redo.Clear();
            return snap;
        }

        void RaiseChanged()
        {
            EventHandler h = Changed;
            if (h != null) h(this, EventArgs.Empty);
        }

        public void Undo()
        {
            if (undo.Count == 0) return;
            redo.Add(Snapshot());
            List<EntryState> snap = undo[undo.Count - 1];
            undo.RemoveAt(undo.Count - 1);
            Restore(snap);
            RaiseChanged();
        }

        public void Redo()
        {
            if (redo.Count == 0) return;
            undo.Add(Snapshot());
            List<EntryState> snap = redo[redo.Count - 1];
            redo.RemoveAt(redo.Count - 1);
            Restore(snap);
            RaiseChanged();
        }

        public int AddPaths(IEnumerable<string> paths)
        {
            var known = new HashSet<string>(items.Select(e => e.FullPath), StringComparer.OrdinalIgnoreCase);
            var added = new List<FileEntry>();
            foreach (string p in paths)
            {
                var found = new List<string>();
                if (Directory.Exists(p))
                {
                    var files = new List<string>();
                    foreach (string f in Directory.GetFiles(p))
                    {
                        FileAttributes a = File.GetAttributes(f);
                        if ((a & (FileAttributes.Hidden | FileAttributes.System)) == 0) files.Add(f);
                    }
                    files.Sort((x, y) => NaturalCompare.Compare(Path.GetFileName(x), Path.GetFileName(y)));
                    found.AddRange(files);
                }
                else if (File.Exists(p)) found.Add(p);

                foreach (string f in found)
                {
                    string full = Path.GetFullPath(f);
                    if (!known.Add(full)) continue;
                    string name = Path.GetFileName(full);
                    added.Add(new FileEntry { LoadedName = name, Dir = Path.GetDirectoryName(full), CurrentName = name, NewName = name, MatchedOrg = null });
                }
            }
            if (added.Count == 0) return 0;
            PushUndo();
            items.AddRange(added);
            RaiseChanged();
            return added.Count;
        }

        public void Remove(IList<int> indices)
        {
            var set = new HashSet<int>(indices.Where(i => i >= 0 && i < items.Count));
            if (set.Count == 0) return;
            PushUndo();
            for (int i = items.Count - 1; i >= 0; i--) if (set.Contains(i)) items.RemoveAt(i);
            RaiseChanged();
        }

        public void Clear()
        {
            if (items.Count == 0) return;
            PushUndo();
            items.Clear();
            RaiseChanged();
        }

        public void Sort(SortColumn col, bool ascending)
        {
            Func<FileEntry, string> key;
            if (col == SortColumn.NewName) key = e => e.NewName;
            else if (col == SortColumn.Folder) key = e => e.Dir;
            else key = e => e.CurrentName;
            var cmp = Comparer<string>.Create((a, b) => NaturalCompare.Compare(a, b));
            List<FileEntry> sorted = (ascending ? items.OrderBy(key, cmp) : items.OrderByDescending(key, cmp)).ToList();
            if (sorted.SequenceEqual(items)) return;
            PushUndo();
            items.Clear();
            items.AddRange(sorted);
            RaiseChanged();
        }

        // 선택한 줄을 delta칸 옮기고, 옮긴 뒤 선택 위치를 돌려준다.
        public IList<int> MoveBy(IList<int> indices, int delta)
        {
            List<int> sel = indices.Where(i => i >= 0 && i < items.Count).Distinct().OrderBy(i => i).ToList();
            List<FileEntry> order = items.ToList();
            var chosen = new HashSet<FileEntry>(sel.Select(i => items[i]));
            int step = delta < 0 ? -1 : 1;
            for (int n = 0; n < Math.Abs(delta); n++)
            {
                if (step < 0)
                {
                    for (int i = 1; i < order.Count; i++)
                        if (chosen.Contains(order[i]) && !chosen.Contains(order[i - 1])) Swap(order, i, i - 1);
                }
                else
                {
                    for (int i = order.Count - 2; i >= 0; i--)
                        if (chosen.Contains(order[i]) && !chosen.Contains(order[i + 1])) Swap(order, i, i + 1);
                }
            }
            ApplyOrder(order);
            return Positions(chosen);
        }

        // 선택한 줄을 insertBefore 번째 줄 앞으로 옮긴다 (끌어 놓기).
        public IList<int> MoveTo(IList<int> indices, int insertBefore)
        {
            List<int> sel = indices.Where(i => i >= 0 && i < items.Count).Distinct().OrderBy(i => i).ToList();
            var moving = sel.Select(i => items[i]).ToList();
            var chosen = new HashSet<FileEntry>(moving);
            int at = Math.Max(0, Math.Min(insertBefore, items.Count)) - sel.Count(i => i < insertBefore);
            List<FileEntry> order = items.Where(e => !chosen.Contains(e)).ToList();
            order.InsertRange(at, moving);
            ApplyOrder(order);
            return Positions(chosen);
        }

        static void Swap(List<FileEntry> l, int a, int b)
        {
            FileEntry t = l[a]; l[a] = l[b]; l[b] = t;
        }

        void ApplyOrder(List<FileEntry> order)
        {
            if (order.SequenceEqual(items)) return;
            PushUndo();
            items.Clear();
            items.AddRange(order);
            RaiseChanged();
        }

        IList<int> Positions(HashSet<FileEntry> chosen)
        {
            var r = new List<int>();
            for (int i = 0; i < items.Count; i++) if (chosen.Contains(items[i])) r.Add(i);
            return r;
        }

        // 미리보기 이름에 f를 적용한다. targets == null이면 전체. 이름 부분(stem)에만 적용한다.
        public void ApplyStem(Func<string, string> f, IList<int> targets)
        {
            Apply(name =>
            {
                string stem, ext;
                NameParts.Split(name, out stem, out ext);
                return NameParts.Join(f(stem), ext);
            }, targets);
        }

        // 미리보기 이름 전체(확장자 포함)에 f를 적용한다.
        public void ApplyName(Func<string, string> f, IList<int> targets)
        {
            Apply(f, targets);
        }

        void Apply(Func<string, string> f, IList<int> targets)
        {
            IEnumerable<int> idx = targets == null ? Enumerable.Range(0, items.Count) : targets.Where(i => i >= 0 && i < items.Count).Distinct();
            var changes = new List<KeyValuePair<FileEntry, string>>();
            foreach (int i in idx)
            {
                string nn = f(items[i].NewName);
                if (!string.Equals(nn, items[i].NewName, StringComparison.Ordinal)) changes.Add(new KeyValuePair<FileEntry, string>(items[i], nn));
            }
            if (changes.Count == 0) return;
            PushUndo();
            foreach (var c in changes) c.Key.NewName = c.Value;
            RaiseChanged();
        }

        // 모든 미리보기 이름을 현재 이름으로 되돌린다.
        public void ResetNames()
        {
            if (!items.Any(e => e.Changed || e.MatchedOrg != null)) return;
            PushUndo();
            foreach (FileEntry e in items) { e.NewName = e.CurrentName; e.MatchedOrg = null; }
            RaiseChanged();
        }

        // 번호를 붙인다. 직제순이면 대상 자리 안에서 기관 순서로 안정 정렬한 뒤 번호를 매긴다. 되돌리기 한 단계.
        public void Number(NumberOptions o, IList<string> orgs, IList<int> targets)
        {
            List<int> pos = (targets == null ? Enumerable.Range(0, items.Count) : targets.Where(i => i >= 0 && i < items.Count).Distinct()).OrderBy(i => i).ToList();
            if (pos.Count == 0) return;
            PushUndo();
            List<FileEntry> picked = pos.Select(i => items[i]).ToList();
            if (o.OrgOrder)
            {
                var keyed = picked.Select(e => new { E = e, K = OrgMatcher.Match(e.LoadedName, orgs) }).ToList();
                picked = keyed.OrderBy(x => x.K < 0 ? int.MaxValue : x.K).Select(x => x.E).ToList();
                foreach (var x in keyed) x.E.MatchedOrg = x.K < 0 ? "" : orgs[x.K];
            }
            else
            {
                foreach (FileEntry e in picked) e.MatchedOrg = null;
            }
            int digits = o.Digits > 0 ? o.Digits : NumberOptions.AutoDigits(o.Start, o.Step, picked.Count);
            for (int k = 0; k < pos.Count; k++)
            {
                FileEntry e = picked[k];
                items[pos[k]] = e;
                string num = (o.Start + o.Step * k).ToString().PadLeft(digits, '0');
                string stem, ext;
                NameParts.Split(e.NewName, out stem, out ext);
                // 이름 부분을 모두 지운 ".hwp"는 Split이 통째로 stem으로 보므로, 불러온 파일의 확장자와 같으면 stem을 빈 값으로 본다.
                string loadedStem, loadedExt;
                NameParts.Split(e.LoadedName, out loadedStem, out loadedExt);
                if (ext == "" && loadedExt != "" && e.NewName == "." + loadedExt) { stem = ""; ext = loadedExt; }
                string sep = stem.Length == 0 ? "" : o.Separator;
                string ns = o.Front ? num + sep + stem : stem + sep + num;
                e.NewName = NameParts.Join(ns, ext);
            }
            RaiseChanged();
        }
    }
}
