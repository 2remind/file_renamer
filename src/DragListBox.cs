using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace FileRenamer
{
    // 고른 줄을 끌어서 옮기는 목록. 놓을 자리는 Dropped(옮기기 전 목록의 끼워 넣을 자리)로 알린다.
    class DragListBox : ListBox
    {
        const int WM_PAINT = 0x0F, WM_MOUSEMOVE = 0x200, WM_LBUTTONDOWN = 0x201, WM_LBUTTONUP = 0x202, WM_LBUTTONDBLCLK = 0x203, WM_CAPTURECHANGED = 0x215;
        const int MK_LBUTTON = 1, MK_SHIFT = 4, MK_CONTROL = 8;
        static readonly string DragFormat = typeof(DragListBox).FullName;

        public event Action<int> Dropped;

        Rectangle dragBox = Rectangle.Empty;   // 누른 자리. 이 밖으로 나가야 끌기 시작
        bool holding;                          // 고른 줄을 눌러 선택을 유지하는 중
        Message held;                          // 끌지 않고 떼면 기본 동작으로 넘길 누름
        bool dragging;                         // 이 목록에서 끌기 중
        string pressedSelection;               // 누르기 전 선택. 끌기 시작할 때 바뀌었으면 알린다
        bool selectionNotified;                // 누른 뒤 SelectedIndexChanged가 났음
        int line = -1;                         // 가로선을 그린 자리
        int scroll;                            // 자동 스크롤 방향 (-1, 0, 1)
        int lastStep;                          // 마지막 자동 스크롤 시각 (TickCount)
        readonly Timer scroller = new Timer { Interval = 60 };

        public DragListBox()
        {
            AllowDrop = true;
            scroller.Tick += (s, e) => ScrollStep();
        }

        // 줄 위쪽 절반이면 그 줄, 아래쪽 절반이면 다음 줄, 마지막 줄 아래 빈 곳이면 Count
        public int DropIndexAt(Point client)
        {
            int h = Math.Max(1, ItemHeight);
            int y = Math.Max(0, client.Y);
            int row = TopIndex + y / h;
            if (row >= Items.Count) return Items.Count;
            return y % h < h / 2 ? row : row + 1;
        }

        protected override void WndProc(ref Message m)
        {
            // 두 번 누름도 누름으로 본다 (두 번 누른 뒤 끌기)
            if ((m.Msg == WM_LBUTTONDOWN || m.Msg == WM_LBUTTONDBLCLK) && (m.WParam.ToInt64() & (MK_SHIFT | MK_CONTROL)) == 0)
            {
                Point p = PointOf(m.LParam);
                int i = IndexFromPoint(p);
                if (i >= 0 && GetItemRectangle(i).Contains(p))
                {
                    pressedSelection = SelectionKey();
                    selectionNotified = false;
                    Size s = SystemInformation.DragSize;
                    dragBox = new Rectangle(p.X - s.Width / 2, p.Y - s.Height / 2, s.Width, s.Height);
                    if (GetSelected(i) && SelectedIndices.Count > 1)
                    {
                        // 기본 동작은 그 줄만 남기므로 넘기지 않는다
                        holding = true;
                        held = m;
                        Focus();
                        Capture = true;
                        return;
                    }
                }
            }
            else if (m.Msg == WM_MOUSEMOVE && dragBox != Rectangle.Empty && (m.WParam.ToInt64() & MK_LBUTTON) == 0)
            {
                Reset();   // 떼는 것을 놓쳤다
            }
            else if (m.Msg == WM_MOUSEMOVE && dragBox != Rectangle.Empty)
            {
                // 기본 동작(끌어서 범위 선택) 대신 끌기를 시작한다
                if (!dragBox.Contains(PointOf(m.LParam))) StartDrag();
                return;
            }
            else if (m.Msg == WM_LBUTTONUP && dragBox != Rectangle.Empty)
            {
                bool replay = holding;
                Reset();
                if (replay) { Message down = held; base.WndProc(ref down); }   // 그 줄만 고른다
            }
            else if (m.Msg == WM_CAPTURECHANGED && dragBox != Rectangle.Empty)
            {
                Reset();
            }
            base.WndProc(ref m);
            if (m.Msg == WM_PAINT && line >= 0) DrawLine();   // 다시 그려도 가로선이 남게
        }

        void Reset()
        {
            bool release = holding;
            dragBox = Rectangle.Empty;
            holding = false;
            if (release && Capture) Capture = false;
        }

        string SelectionKey()
        {
            return string.Join(",", SelectedIndices.Cast<int>());
        }

        protected override void OnSelectedIndexChanged(EventArgs e)
        {
            selectionNotified = true;
            base.OnSelectedIndexChanged(e);
        }

        void StartDrag()
        {
            Reset();
            if (Capture) Capture = false;
            // 고르지 않은 줄을 눌러 바로 끌면 기본 동작이 선택 바뀜을 알리지 않는다
            if (!selectionNotified && SelectionKey() != pressedSelection) OnSelectedIndexChanged(EventArgs.Empty);
            dragging = true;
            try { DoDragDrop(new DataObject(DragFormat, DragFormat), DragDropEffects.Move); }
            finally { dragging = false; EndFeedback(); }
        }

        bool Accepts(DragEventArgs e)
        {
            return dragging && e.Data != null && e.Data.GetDataPresent(DragFormat);
        }

        protected override void OnDragEnter(DragEventArgs e)
        {
            base.OnDragEnter(e);
            e.Effect = Accepts(e) ? DragDropEffects.Move : DragDropEffects.None;
        }

        protected override void OnDragOver(DragEventArgs e)
        {
            base.OnDragOver(e);
            if (!Accepts(e)) { e.Effect = DragDropEffects.None; EndFeedback(); return; }
            e.Effect = DragDropEffects.Move;
            Point p = PointToClient(new Point(e.X, e.Y));
            int edge = Math.Max(1, ItemHeight);
            scroll = p.Y < edge ? -1 : p.Y >= ClientSize.Height - edge ? 1 : 0;
            if (scroll != 0) scroller.Start(); else scroller.Stop();
            // 끌기 중 타이머가 돌지 않을 때도 있어, DragOver가 불릴 때도 시간이 되었으면 한 줄 넘긴다
            if (scroll != 0 && unchecked(Environment.TickCount - lastStep) >= scroller.Interval) ScrollStep();
            ShowLine(DropIndexAt(p));
        }

        protected override void OnDragLeave(EventArgs e)
        {
            base.OnDragLeave(e);
            EndFeedback();
        }

        protected override void OnDragDrop(DragEventArgs e)
        {
            base.OnDragDrop(e);
            EndFeedback();
            if (!Accepts(e)) return;
            int target = DropIndexAt(PointToClient(new Point(e.X, e.Y)));
            if (Dropped != null) Dropped(target);
        }

        void ScrollStep()
        {
            int last = Math.Max(0, Items.Count - ClientSize.Height / Math.Max(1, ItemHeight));   // 마지막 줄이 다 보이는 맨 위 줄
            int top = Math.Max(0, Math.Min(TopIndex + scroll, last));
            if (top == TopIndex) return;
            lastStep = Environment.TickCount;
            HideLine();
            TopIndex = top;
            Update();
            ShowLine(DropIndexAt(PointToClient(Cursor.Position)));
        }

        void EndFeedback()
        {
            scroller.Stop();
            scroll = 0;
            HideLine();
        }

        Rectangle LineRect(int index)
        {
            int thick = Math.Max(2, ItemHeight / 8);
            int y = (index - TopIndex) * ItemHeight - thick / 2;
            y = Math.Max(0, Math.Min(y, ClientSize.Height - thick));
            return new Rectangle(0, y, ClientSize.Width, thick);
        }

        void ShowLine(int index)
        {
            if (index == line) return;
            HideLine();
            Update();   // 밀린 다시 그리기가 가로선을 지우지 않게 먼저 끝낸다
            line = index;
            DrawLine();
        }

        void DrawLine()
        {
            using (Graphics g = CreateGraphics())
                g.FillRectangle(SystemBrushes.Highlight, LineRect(line));
        }

        void HideLine()
        {
            if (line < 0) return;
            Invalidate(LineRect(line));
            line = -1;
            Update();
        }

        static Point PointOf(IntPtr lParam)
        {
            int v = unchecked((int)lParam.ToInt64());
            return new Point((short)(v & 0xFFFF), (short)((v >> 16) & 0xFFFF));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) scroller.Dispose();
            base.Dispose(disposing);
        }
    }
}
