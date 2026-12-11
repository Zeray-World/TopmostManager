// ============================================================================
// MainForm.cs  --  主界面
//
// 布局(参考 UI设计_新Key):
//   ┌──────────┬────────────────────────────────────────────┐
//   │ 标题      │  [🔍 搜索框]        [重新扫描] [全部取消]    │
//   │ 副标题    ├────────────────────────────────────────────┤
//   │          │  共 N 个置顶窗口 · 应用 A · 系统 S           │
//   │ ● 全部   │  ── 应用 ─────────────────────────────────  │
//   │ ● 应用   │  ┌──────────────────────────────────────┐  │
//   │ ● 系统   │  │▎[图标] 微信 · 标题           [取消]  │  │
//   │          │  └──────────────────────────────────────┘  │
//   │          │  ── 系统 ─────────────────────────────────  │
//   │          │  ┌──────────────────────────────────────┐  │
//   │          │  │▎[图标] 任务栏                [取消]  │  │
//   │          │  └──────────────────────────────────────┘  │
//   └──────────┴────────────────────────────────────────────┘
// 目标: .NET 2.0 + C# 3 + Win7 SP1 32 位
// ============================================================================
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TopmostTool
{
    internal class MainForm : Form
    {
        // ---------- 配色 ----------
        private static readonly Color CBg        = Color.FromArgb(244, 246, 250);
        private static readonly Color CSide      = Color.FromArgb(251, 252, 254);
        private static readonly Color CCard      = Color.White;
        private static readonly Color CText      = Color.FromArgb(30, 34, 42);
        private static readonly Color CSub       = Color.FromArgb(132, 140, 152);
        private static readonly Color CBlue      = Color.FromArgb(59, 130, 246);
        private static readonly Color CBlueLight = Color.FromArgb(232, 240, 254);
        private static readonly Color COrange    = Color.FromArgb(245, 140, 30);
        private static readonly Color CPurple    = Color.FromArgb(150, 90, 220);
        private static readonly Color CLine      = Color.FromArgb(230, 234, 241);

        // ---------- 控件 ----------
        private Panel   _side;
        private Panel   _main;        // 右侧主区
        private Panel   _topBar;      // 顶部工具条
        private Panel   _listHost;    // 卡片容器
        private TextBox _search;
        private Label   _stat;
        private Button  _btnRefresh;
        private Button  _btnAll;
        private NavItem[] _nav;

        // ---------- 数据 ----------
        private List<TopWin> _all = new List<TopWin>();
        private int    _filter  = 0;
        private string _keyword = "";

        public MainForm()
        {
            BuildUi();
            RefreshList();
        }

        // ================================================================
        // 界面骨架 —— 关键: 先加 Fill, 再加 Left/Top, 用 BringToFront 保证顺序
        // ================================================================
        private void BuildUi()
        {
            SuspendLayout();

            Text          = "置顶窗口管理";
            ClientSize    = new Size(940, 640);
            MinimumSize   = new Size(820, 500);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor     = CBg;
            Font          = new Font("Microsoft YaHei UI", 9f);
            DoubleBuffered = true;

            // ---------- 右侧主区(先加, Dock=Fill) ----------
            _main = new Panel();
            _main.Dock = DockStyle.Fill;
            _main.BackColor = CBg;
            Controls.Add(_main);

            // ---------- 左侧导航(后加, Dock=Left) ----------
            _side = new Panel();
            _side.Dock = DockStyle.Left;
            _side.Width = 200;
            _side.BackColor = CSide;
            _side.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(CLine))
                    e.Graphics.DrawLine(p, _side.Width - 1, 0, _side.Width - 1, _side.Height);
            };
            Controls.Add(_side);

            BuildSide();

            // ---------- 主区里: 列表(先加, Dock=Fill) ----------
            // 关键: WinForms 的 Dock 按 Controls 集合【逆序】布局,
            // 所以 Fill 必须先 Add, Top/Left 后 Add, 否则 Fill 会铺满整块、
            // 把 Top 区盖在下面(第一张卡片被压住就是这个原因)。
            _listHost = new Panel();
            _listHost.Dock = DockStyle.Fill;
            _listHost.BackColor = CBg;
            _listHost.AutoScroll = true;
            _listHost.Padding = new Padding(0, 6, 14, 16);
            _listHost.Resize += delegate { RebuildCards(); };
            _main.Controls.Add(_listHost);

            // ---------- 主区里: 顶部条(后加, Dock=Top) ----------
            _topBar = new Panel();
            _topBar.Dock = DockStyle.Top;
            _topBar.Height = 66;
            _topBar.BackColor = CBg;
            _main.Controls.Add(_topBar);

            BuildTopBar();

            ResumeLayout(false);
        }

        private void BuildSide()
        {
            Label title = new Label();
            title.Text = "置顶窗口";
            title.Font = new Font("Microsoft YaHei UI", 13f, FontStyle.Bold);
            title.ForeColor = CText;
            title.AutoSize = true;
            title.Location = new Point(20, 20);
            _side.Controls.Add(title);

            Label sub = new Label();
            sub.Text = "管理「总在最前」的窗口";
            sub.Font = new Font("Microsoft YaHei UI", 8f);
            sub.ForeColor = CSub;
            sub.AutoSize = true;
            sub.Location = new Point(22, 50);
            _side.Controls.Add(sub);

            Label grp = new Label();
            grp.Text = "分类";
            grp.Font = new Font("Microsoft YaHei UI", 8f);
            grp.ForeColor = CSub;
            grp.AutoSize = true;
            grp.Location = new Point(22, 84);
            _side.Controls.Add(grp);

            _nav = new NavItem[3];
            _nav[0] = new NavItem("全部", CBlue,   106, delegate { SetFilter(0); });
            _nav[1] = new NavItem("应用", COrange, 144, delegate { SetFilter(1); });
            _nav[2] = new NavItem("系统", CPurple, 182, delegate { SetFilter(2); });
            for (int i = 0; i < _nav.Length; i++) _side.Controls.Add(_nav[i]);
            _nav[0].SetActive(true);

            // 底部提示
            Label tip = new Label();
            tip.Text = "提示: 系统窗口(任务栏/输入法)\n默认保留, 取消会影响正常使用。";
            tip.Font = new Font("Microsoft YaHei UI", 7.8f);
            tip.ForeColor = CSub;
            tip.AutoSize = false;
            tip.Size = new Size(170, 44);
            tip.Location = new Point(22, _side.Height - 70);
            tip.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            _side.Controls.Add(tip);
        }

        private void BuildTopBar()
        {
            // 统计文本
            _stat = new Label();
            _stat.Text = "";
            _stat.Font = new Font("Microsoft YaHei UI", 8.5f);
            _stat.ForeColor = CSub;
            _stat.AutoSize = true;
            _stat.Location = new Point(22, 8);
            _topBar.Controls.Add(_stat);

            // 搜索框背景(自绘圆角)
            Panel searchBg = new Panel();
            searchBg.Location = new Point(20, 26);
            searchBg.Size = new Size(320, 32);
            searchBg.BackColor = CCard;
            searchBg.Paint += delegate(object s, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.Clear(CBg);
                PaintRound(e.Graphics,
                    new Rectangle(0, 0, searchBg.Width - 1, searchBg.Height - 1),
                    16, CCard, CLine);
            };
            _topBar.Controls.Add(searchBg);

            Label ph = new Label();
            ph.Text = "搜索窗口标题或进程名…";
            ph.Font = new Font("Microsoft YaHei UI", 8.5f);
            ph.ForeColor = Color.FromArgb(178, 186, 198);
            ph.AutoSize = true;
            ph.BackColor = CCard;
            ph.Location = new Point(14, 8);
            ph.Cursor = Cursors.IBeam;
            searchBg.Controls.Add(ph);

            _search = new TextBox();
            _search.BorderStyle = BorderStyle.None;
            _search.Font = new Font("Microsoft YaHei UI", 9f);
            _search.BackColor = CCard;
            _search.ForeColor = CText;
            _search.Location = new Point(14, 8);
            _search.Width = 290;
            searchBg.Controls.Add(_search);
            _search.BringToFront();

            _search.TextChanged += delegate
            {
                ph.Visible = (_search.Text.Length == 0);
                _keyword = _search.Text.Trim();
                RebuildCards();
            };
            ph.Click += delegate { _search.Focus(); };

            // 按钮
            _btnAll = MakeFlat("全部取消置顶", 118, 32, CBlue, Color.White, false);
            _btnAll.Click += delegate { CancelAllApp(); };
            _topBar.Controls.Add(_btnAll);

            _btnRefresh = MakeFlat("重新扫描", 92, 32, CCard, CText, true);
            _btnRefresh.Click += delegate { RefreshList(); };
            _topBar.Controls.Add(_btnRefresh);

            _topBar.Layout += delegate { LayoutTop(); };
            _topBar.Resize += delegate { LayoutTop(); };
        }

        private void LayoutTop()
        {
            if (_topBar == null || _btnAll == null) return;
            int right = _topBar.Width - 20;
            _btnAll.Left = right - _btnAll.Width;
            _btnAll.Top = 26;
            _btnRefresh.Left = _btnAll.Left - _btnRefresh.Width - 8;
            _btnRefresh.Top = 26;
        }

        private Button MakeFlat(string text, int w, int h, Color bg, Color fg, bool border)
        {
            Button b = new Button();
            b.Text = text;
            b.Size = new Size(w, h);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = border ? 1 : 0;
            b.FlatAppearance.BorderColor = CLine;
            b.BackColor = bg;
            b.ForeColor = fg;
            b.Font = new Font("Microsoft YaHei UI", 9f);
            b.Cursor = Cursors.Hand;
            return b;
        }

        // ================================================================
        // 圆角
        // ================================================================
        private static GraphicsPath RoundPath(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            int d = radius * 2;
            if (d > r.Height) d = r.Height;
            if (d > r.Width) d = r.Width;
            if (d <= 0) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        private static void PaintRound(Graphics g, Rectangle r, int radius, Color fill, Color border)
        {
            using (GraphicsPath p = RoundPath(r, radius))
            {
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, p);
                if (border != Color.Empty)
                    using (Pen pen = new Pen(border)) g.DrawPath(pen, p);
            }
        }

        // ================================================================
        // 数据
        // ================================================================
        private void RefreshList()
        {
            _all = Scanner.Scan();
            UpdateStat();
            RebuildCards();
        }

        private void SetFilter(int f)
        {
            _filter = f;
            for (int i = 0; i < _nav.Length; i++) _nav[i].SetActive(i == f);
            RebuildCards();
        }

        private List<TopWin> Filtered()
        {
            List<TopWin> r = new List<TopWin>();
            string kw = _keyword.ToLowerInvariant();
            for (int i = 0; i < _all.Count; i++)
            {
                TopWin w = _all[i];
                if (_filter == 1 && w.Category != Cat.App) continue;
                if (_filter == 2 && w.Category != Cat.System) continue;
                if (kw.Length > 0)
                {
                    string hay = (w.DisplayName + " " + w.ExeName + " " + w.ClassName + " " + w.Title).ToLowerInvariant();
                    if (hay.IndexOf(kw) < 0) continue;
                }
                r.Add(w);
            }
            return r;
        }

        private void UpdateStat()
        {
            int app = 0, sys = 0;
            for (int i = 0; i < _all.Count; i++)
            {
                if (_all[i].Category == Cat.App) app++; else sys++;
            }
            _stat.Text = "共 " + _all.Count + " 个置顶窗口 · 应用 " + app + " · 系统 " + sys;
            if (_nav != null)
            {
                _nav[0].SetCount(_all.Count);
                _nav[1].SetCount(app);
                _nav[2].SetCount(sys);
            }
        }

        // ================================================================
        // 卡片列表
        // ================================================================
        private void RebuildCards()
        {
            if (_listHost == null) return;
            _listHost.SuspendLayout();

            // 清掉旧卡片(只删自定义 Card, 保留滚动条)
            List<Control> old = new List<Control>();
            for (int i = 0; i < _listHost.Controls.Count; i++) old.Add(_listHost.Controls[i]);
            for (int i = 0; i < old.Count; i++) _listHost.Controls.Remove(old[i]);
            for (int i = 0; i < old.Count; i++) old[i].Dispose();

            List<TopWin> list = Filtered();

            int width = _listHost.ClientSize.Width - _listHost.Padding.Right - 4;
            if (width < 320) width = 320;

            int y = 4;
            List<TopWin> apps = new List<TopWin>();
            List<TopWin> sys  = new List<TopWin>();
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Category == Cat.App) apps.Add(list[i]); else sys.Add(list[i]);
            }

            if (apps.Count > 0)
            {
                y = AddSection("应用", apps.Count, y, COrange, width);
                for (int i = 0; i < apps.Count; i++)
                    y = AddCard(apps[i], y, width);
                y += 10;
            }
            if (sys.Count > 0)
            {
                y = AddSection("系统", sys.Count, y, CPurple, width);
                for (int i = 0; i < sys.Count; i++)
                    y = AddCard(sys[i], y, width);
                y += 10;
            }

            if (list.Count == 0)
            {
                Label empty = new Label();
                empty.Text = _all.Count == 0 ? "当前没有任何置顶窗口。" : "没有符合筛选条件的窗口。";
                empty.Font = new Font("Microsoft YaHei UI", 9.5f);
                empty.ForeColor = CSub;
                empty.AutoSize = true;
                empty.BackColor = CBg;
                empty.Location = new Point(8, 14);
                _listHost.Controls.Add(empty);
                y = 70;
            }

            // 让 AutoScroll 生效: 放一个透明占位把高度撑开
            Panel spacer = new Panel();
            spacer.BackColor = CBg;
            spacer.Left = 0;
            spacer.Top = y;
            spacer.Width = 1;
            spacer.Height = 1;
            _listHost.Controls.Add(spacer);

            _listHost.ResumeLayout(true);
        }

        private int AddSection(string title, int count, int y, Color dot, int width)
        {
            Panel p = new Panel();
            p.BackColor = CBg;
            p.Location = new Point(4, y);
            p.Size = new Size(width, 26);
            p.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            p.Paint += delegate(object s, PaintEventArgs e)
            {
                e.Graphics.Clear(CBg);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush b = new SolidBrush(dot))
                    e.Graphics.FillEllipse(b, 2, 10, 8, 8);
                using (Font f = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold))
                using (SolidBrush b2 = new SolidBrush(CText))
                    e.Graphics.DrawString(title, f, b2, 16, 3);
                using (Font f2 = new Font("Microsoft YaHei UI", 8f))
                using (SolidBrush b3 = new SolidBrush(CSub))
                    e.Graphics.DrawString(count.ToString(), f2, b3, 16 + 34, 6);
            };
            _listHost.Controls.Add(p);
            return y + 30;
        }

        private int AddCard(TopWin w, int y, int width)
        {
            int h = 58;

            Panel card = new Panel();
            card.BackColor = CBg;
            card.Location = new Point(4, y);
            card.Size = new Size(width, h);
            card.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            card.Paint += delegate(object s, PaintEventArgs e)
            {
                e.Graphics.Clear(CBg);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = new Rectangle(0, 0, card.Width - 1, card.Height - 1);
                PaintRound(e.Graphics, r, 9, CCard, CLine);

                // 左侧色条
                Color bar = w.Category == Cat.App ? COrange : CPurple;
                using (SolidBrush b = new SolidBrush(bar))
                {
                    GraphicsPath gp = RoundPath(new Rectangle(1, 13, 3, card.Height - 26), 2);
                    e.Graphics.FillPath(b, gp);
                    gp.Dispose();
                }

                // 图标
                Icon ic = Native.GetFileIcon(w.ExePath, false);
                if (ic != null) e.Graphics.DrawIcon(ic, 16, (card.Height - 16) / 2);

                // 主标题
                using (Font f1 = new Font("Microsoft YaHei UI", 9.5f))
                using (SolidBrush b2 = new SolidBrush(CText))
                    e.Graphics.DrawString(Shorten(w.DisplayName, 56), f1, b2, 44, 11);

                // 副标题
                using (Font f2 = new Font("Microsoft YaHei UI", 7.8f))
                using (SolidBrush b3 = new SolidBrush(CSub))
                    e.Graphics.DrawString(Shorten(w.SubLine, 82), f2, b3, 44, 32);

                // 右侧 TOPMOST 胶囊
                int pillW = 76, pillH = 20;
                int pillX = card.Width - pillW - 104;
                if (pillX > 300)
                {
                    Rectangle pill = new Rectangle(pillX, (card.Height - pillH) / 2, pillW, pillH);
                    using (SolidBrush b4 = new SolidBrush(CBlueLight))
                    {
                        GraphicsPath gp = RoundPath(pill, 10);
                        e.Graphics.FillPath(b4, gp);
                        gp.Dispose();
                    }
                    using (Font f3 = new Font("Microsoft YaHei UI", 7.2f))
                    using (SolidBrush b5 = new SolidBrush(CBlue))
                    {
                        StringFormat sf = new StringFormat();
                        sf.Alignment = StringAlignment.Center;
                        sf.LineAlignment = StringAlignment.Center;
                        e.Graphics.DrawString("TOPMOST", f3, b5, pill, sf);
                    }
                }
            };
            _listHost.Controls.Add(card);

            // 取消按钮
            Button btn = new Button();
            btn.Text = "取消置顶";
            btn.Size = new Size(84, 28);
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = CLine;
            btn.BackColor = CCard;
            btn.ForeColor = CText;
            btn.Font = new Font("Microsoft YaHei UI", 8.5f);
            btn.Cursor = Cursors.Hand;
            btn.Tag = w;
            btn.Click += delegate(object s, EventArgs e)
            {
                Button b = (Button)s;
                TopWin win = (TopWin)b.Tag;
                string msg;
                if (Actions.Cancel(win, out msg))
                {
                    b.Text = "已取消";
                    b.Enabled = false;
                    Timer tm = new Timer();
                    tm.Interval = 340;
                    tm.Tick += delegate { tm.Stop(); tm.Dispose(); RefreshList(); };
                    tm.Start();
                }
                else
                {
                    MessageBox.Show(this, msg, "取消置顶失败",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
            card.Controls.Add(btn);

            // 固定到卡片右侧(用 card 的 Layout 而不是 Dock)
            card.Layout += delegate
            {
                btn.Left = card.Width - btn.Width - 12;
                btn.Top = (card.Height - btn.Height) / 2;
            };
            btn.Left = width - btn.Width - 12;
            btn.Top = (h - btn.Height) / 2;
            btn.BringToFront();

            return y + h + 8;
        }

        private void CancelAllApp()
        {
            List<TopWin> list = Filtered();
            int ok = 0, fail = 0;
            string firstErr = "";
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Category != Cat.App) continue;
                string msg;
                if (Actions.Cancel(list[i], out msg)) ok++;
                else { fail++; if (firstErr.Length == 0) firstErr = msg; }
            }

            string tip = "已取消 " + ok + " 个应用窗口的置顶。";
            if (fail > 0) tip += "\n\n" + fail + " 个失败:\n" + firstErr;
            if (ok == 0 && fail == 0)
                tip = "当前筛选结果里没有可取消的应用窗口。\n(系统窗口如任务栏、输入法已自动跳过)";

            MessageBox.Show(this, tip, "全部取消置顶",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            RefreshList();
        }

        private static string Shorten(string s, int n)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Length <= n ? s : s.Substring(0, n) + "…";
        }

        // ================================================================
        // 左侧导航项
        // ================================================================
        private class NavItem : Panel
        {
            private Label _text;
            private Label _count;
            private Color _dotColor;
            private bool  _active;

            public NavItem(string text, Color dotColor, int top, EventHandler click)
            {
                _dotColor = dotColor;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                       | ControlStyles.OptimizedDoubleBuffer, true);

                Location = new Point(12, top);
                Size = new Size(176, 34);
                Cursor = Cursors.Hand;
                BackColor = CSide;

                _text = new Label();
                _text.Text = text;
                _text.Font = new Font("Microsoft YaHei UI", 9f);
                _text.ForeColor = CText;
                _text.AutoSize = true;
                _text.BackColor = Color.Transparent;
                _text.Location = new Point(30, 8);
                _text.Cursor = Cursors.Hand;
                Controls.Add(_text);

                _count = new Label();
                _count.Text = "0";
                _count.Font = new Font("Microsoft YaHei UI", 8f);
                _count.ForeColor = CSub;
                _count.AutoSize = true;
                _count.BackColor = Color.Transparent;
                _count.Location = new Point(146, 9);
                _count.Cursor = Cursors.Hand;
                Controls.Add(_count);

                Click += click;
                _text.Click += click;
                _count.Click += click;

                MouseEnter += delegate { if (!_active) { BackColor = Color.FromArgb(244, 247, 252); Invalidate(); } };
                MouseLeave += delegate { if (!_active) { BackColor = CSide; Invalidate(); } };
            }

            public void SetCount(int n) { _count.Text = n.ToString(); }

            public void SetActive(bool active)
            {
                _active = active;
                BackColor = active ? CBlueLight : CSide;
                _text.ForeColor = active ? CBlue : CText;
                _text.Font = new Font("Microsoft YaHei UI", 9f,
                    active ? FontStyle.Bold : FontStyle.Regular);
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.Clear(BackColor);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush b = new SolidBrush(_dotColor))
                    e.Graphics.FillEllipse(b, 10, 13, 8, 8);
            }
        }
    }

    // ====================================================================
    // 动作
    // ====================================================================
    internal static class Actions
    {
        public static bool Cancel(TopWin w, out string msg)
        {
            msg = "";
            if (w == null) { msg = "无效窗口"; return false; }

            bool r = Native.SetWindowPos(w.Hwnd, Native.HWND_NOTOPMOST,
                0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);

            int ex = Native.GetWindowLong(w.Hwnd, Native.GWL_EXSTYLE);
            bool stillTop = (ex & Native.WS_EX_TOPMOST) != 0;
            if (!stillTop) return true;

            msg = "窗口「" + w.DisplayName + "」仍处于置顶状态。\n\n"
                + "可能原因:\n"
                + "· 该程序以更高权限运行\n"
                + "· 该程序正在持续重设置顶\n\n"
                + "SetWindowPos 返回 = " + r;
            return false;
        }
    }
}


