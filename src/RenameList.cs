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
            public string NewStem;
            public string NewExt;
            public string MatchedOrg;
        }

        readonly List<FileEntry> items = new List<FileEntry>();
        readonly List<List<EntryState>> undo = new List<List<EntryState>>();
        readonly List<List<EntryState>> redo = new List<List<EntryState>>();

        // 마지막 적용의 이동 한 건. 목록의 줄 번호가 아니라 파일 줄 자체를 기억한다.
        class AppliedMove
        {
            public FileEntry Entry;
            public string From, To;
        }

        // 마지막으로 적용한 이동. 목록을 바꿔도 남고, 새로 적용하면 바뀐다. null이면 적용 되돌리기를 할 수 없다.
        List<AppliedMove> lastApplied;

        public event EventHandler Changed;

        public bool HasLastApplied { get { return lastApplied != null; } }

        // 마지막 적용을 되돌릴 이동(From=지금 위치, To=원래 자리). Index는 지금 목록의 줄 번호이고, 목록에서 뺀 파일은 -1이다.
        public List<Move> UndoApplyMoves()
        {
            if (lastApplied == null) return null;
            return lastApplied.Select(a => new Move { From = a.To, To = a.From, Index = items.IndexOf(a.Entry) }).ToList();
        }

        public IList<FileEntry> Items { get { return items.AsReadOnly(); } }
        public bool CanUndo { get { return undo.Count > 0; } }
        public bool CanRedo { get { return redo.Count > 0; } }

        List<EntryState> Snapshot()
        {
            return items.Select(e => new EntryState { Entry = e, NewStem = e.NewStem, NewExt = e.NewExt, MatchedOrg = e.MatchedOrg }).ToList();
        }

        void Restore(List<EntryState> snap)
        {
            items.Clear();
            foreach (EntryState s in snap)
            {
                s.Entry.NewStem = s.NewStem;
                s.Entry.NewExt = s.NewExt;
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

        // 디스크에 적용한 결과를 목록에 반영한다. moves의 Index는 적용 직전 목록의 줄 번호다.
        // 되돌리기·다시 하기는 비우고, 이 적용을 적용 되돌리기 대상으로 삼는다.
        public void Commit(IList<Move> moves)
        {
            var applied = new List<AppliedMove>();
            foreach (Move m in moves)
            {
                if (m.Index < 0 || m.Index >= items.Count) continue;
                FileEntry e = items[m.Index];
                applied.Add(new AppliedMove { Entry = e, From = m.From, To = m.To });
                Place(e, m.To);
            }
            undo.Clear();
            redo.Clear();
            lastApplied = applied;
            RaiseChanged();
        }

        // 적용이 실패해 되돌리지 못한 파일이 생겼을 때 부른다. 디스크가 기록과 달라졌으므로 마지막 적용을 되돌리지 않는다.
        public void ForgetLastApplied()
        {
            if (lastApplied == null) return;
            lastApplied = null;
            RaiseChanged();
        }

        // 마지막 적용을 디스크에서 되돌린 뒤 목록에 남은 줄에 반영한다. 되돌리기·다시 하기는 비운다.
        public void CommitUndo()
        {
            if (lastApplied == null) return;
            foreach (AppliedMove a in lastApplied)
                if (items.Contains(a.Entry)) Place(a.Entry, a.From);
            lastApplied = null;
            undo.Clear();
            redo.Clear();
            RaiseChanged();
        }

        static void Place(FileEntry e, string path)
        {
            e.Dir = Path.GetDirectoryName(path);
            e.CurrentName = Path.GetFileName(path);
            e.SetNewName(e.CurrentName);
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
                    var entry = new FileEntry { LoadedName = name, Dir = Path.GetDirectoryName(full), CurrentName = name, MatchedOrg = null };
                    entry.SetNewName(name);
                    added.Add(entry);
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

        // 미리보기 이름의 이름 부분(stem)에 f를 적용한다. targets == null이면 전체.
        public void ApplyStem(Func<string, string> f, IList<int> targets)
        {
            Apply(e => new KeyValuePair<string, string>(f(e.NewStem), e.NewExt), targets);
        }

        // 미리보기 확장자를 바꾼다. 앞의 '.' 하나는 떼고, ""이면 확장자를 없앤다.
        public void ApplyExtension(string ext, IList<int> targets)
        {
            if (ext.StartsWith(".")) ext = ext.Substring(1);
            Apply(e => new KeyValuePair<string, string>(e.NewStem, ext), targets);
        }

        void Apply(Func<FileEntry, KeyValuePair<string, string>> f, IList<int> targets)
        {
            IEnumerable<int> idx = targets == null ? Enumerable.Range(0, items.Count) : targets.Where(i => i >= 0 && i < items.Count).Distinct();
            var changes = new List<KeyValuePair<FileEntry, KeyValuePair<string, string>>>();
            foreach (int i in idx)
            {
                KeyValuePair<string, string> n = f(items[i]);
                if (!string.Equals(n.Key, items[i].NewStem, StringComparison.Ordinal) || !string.Equals(n.Value, items[i].NewExt, StringComparison.Ordinal))
                    changes.Add(new KeyValuePair<FileEntry, KeyValuePair<string, string>>(items[i], n));
            }
            if (changes.Count == 0) return;
            PushUndo();
            foreach (var c in changes) { c.Key.NewStem = c.Value.Key; c.Key.NewExt = c.Value.Value; }
            RaiseChanged();
        }

        // 모든 미리보기 이름을 현재 이름으로 되돌린다.
        public void ResetNames()
        {
            if (!items.Any(e => e.Changed || e.MatchedOrg != null)) return;
            PushUndo();
            foreach (FileEntry e in items) { e.SetNewName(e.CurrentName); e.MatchedOrg = null; }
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
                string sep = e.NewStem.Length == 0 ? "" : o.Separator;
                e.NewStem = o.Front ? num + sep + e.NewStem : e.NewStem + sep + num;
            }
            RaiseChanged();
        }
    }
}
