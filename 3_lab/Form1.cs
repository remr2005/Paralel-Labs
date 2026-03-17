using System;
using System.Threading;
using System.Windows.Forms;

namespace Lab1
{
    public class Form1 : Form
    {
        int counter = 0;
        Thread t1, t2;
        Label lbl;
        Label lbl1Bg, lbl1Alive, lbl1State, lbl2Bg, lbl2Alive, lbl2State;
        ListBox lst1States, lst2States;
        Button btn1BgToggle, btn2BgToggle;

        public Form1()
        {
            Text = "Лаб 1 — Thread";
            Size = new System.Drawing.Size(900, 500);
            FormBorderStyle = FormBorderStyle.FixedSingle;

            lbl = new Label { Text = "0", Location = new System.Drawing.Point(12, 10), AutoSize = true, Font = new System.Drawing.Font("Arial", 14F) };
            Controls.Add(lbl);

            int y = 40;
            AddRow("Поток 1 (++)", y,
                out Button start1, out Button susp1, out Button res1,
                out Button join1, out Button abort1, out Button intr1,
                out btn1BgToggle, out lbl1Bg, out lbl1Alive, out lbl1State, out lst1States);
            start1.Click += btn1Start_Click;
            susp1.Click += btn1Suspend_Click;
            res1.Click += btn1Resume_Click;
            join1.Click += btn1Join_Click;
            abort1.Click += btn1Abort_Click;
            intr1.Click += btn1Interrupt_Click;
            btn1BgToggle.Click += btn1BgToggle_Click;

            y = 200;
            AddRow("Поток 2 (--)", y,
                out Button start2, out Button susp2, out Button res2,
                out Button join2, out Button abort2, out Button intr2,
                out btn2BgToggle, out lbl2Bg, out lbl2Alive, out lbl2State, out lst2States);
            start2.Click += btn2Start_Click;
            susp2.Click += btn2Suspend_Click;
            res2.Click += btn2Resume_Click;
            join2.Click += btn2Join_Click;
            abort2.Click += btn2Abort_Click;
            intr2.Click += btn2Interrupt_Click;
            btn2BgToggle.Click += btn2BgToggle_Click;

            var btnReset = new Button { Text = "Сброс", Location = new System.Drawing.Point(12, 150), Size = new System.Drawing.Size(60, 25) };
            btnReset.Click += btnReset_Click;
            Controls.Add(btnReset);
        }

        void AddRow(string title, int y,
            out Button start, out Button susp, out Button res,
            out Button join, out Button abort, out Button intr,
            out Button bgToggle, out Label lblBg, out Label lblAlive, out Label lblState, out ListBox lstStates)
        {
            var grp = new GroupBox { Text = title, Location = new System.Drawing.Point(12, y), Size = new System.Drawing.Size(860, 150) };
            int x = 8;
            start = Btn(grp, ref x, 20, "Start");
            susp = Btn(grp, ref x, 20, "Suspend");
            res = Btn(grp, ref x, 20, "Resume");
            bgToggle = Btn(grp, ref x, 20, "Bg toggle");
            x = 8;
            join = Btn(grp, ref x, 48, "Join");
            abort = Btn(grp, ref x, 48, "Abort");
            intr = Btn(grp, ref x, 48, "Interrupt");

            int rightX = 360;
            lblBg = new Label { Text = "IsBackground: -", Location = new System.Drawing.Point(rightX, 20), AutoSize = true };
            lblAlive = new Label { Text = "IsAlive: -", Location = new System.Drawing.Point(rightX, 40), AutoSize = true };
            lblState = new Label { Text = "State: -", Location = new System.Drawing.Point(rightX, 60), AutoSize = true };
            lstStates = new ListBox { Location = new System.Drawing.Point(rightX + 200, 15), Size = new System.Drawing.Size(260, 130) };
            grp.Controls.Add(lblBg);
            grp.Controls.Add(lblAlive);
            grp.Controls.Add(lblState);
            grp.Controls.Add(lstStates);
            Controls.Add(grp);
        }

        Button Btn(Control parent, ref int x, int y, string text)
        {
            var b = new Button();
            b.Text = text;
            b.Bounds = new System.Drawing.Rectangle(x, y, 80, 24);
            parent.Controls.Add(b);
            x += 84;
            return b;
        }

        // Поток 1 — просто функция, передаём по имени
        void Work1()
        {
            try
            {
                while (true)
                {
                    counter++;
                    UpdateLabel();
                    Thread.Sleep(80);
                }
            }
            catch (ThreadAbortException) { }
            catch (ThreadInterruptedException) { }
        }

        // Поток 2 — просто функция
        void Work2()
        {
            try
            {
                while (true)
                {
                    counter--;
                    UpdateLabel();
                    Thread.Sleep(80);
                }
            }
            catch (ThreadAbortException) { }
            catch (ThreadInterruptedException) { }
        }

        void UpdateLabel()
        {
            if (lbl.InvokeRequired)
                lbl.Invoke(new MethodInvoker(UpdateLabel));
            else
                lbl.Text = counter.ToString();
        }

        void UpdateThreadInfo(Thread t, Label lblBg, Label lblAlive, Label lblState, ListBox lst)
        {
            if (t == null)
            {
                lblBg.Text = "IsBackground: -";
                lblAlive.Text = "IsAlive: -";
                lblState.Text = "State: -";
                return;
            }

            // На Mono нельзя трогать некоторые свойства у уже «умершего» потока,
            // поэтому сначала аккуратно проверяем IsAlive.
            bool isAlive;
            try
            {
                isAlive = t.IsAlive;
            }
            catch
            {
                // Если даже сюда упали, считаем поток мёртвым.
                lblBg.Text = "IsBackground: -";
                lblAlive.Text = "IsAlive: false";
                lblState.Text = "State: Dead";
                lst.Items.Add($"{DateTime.Now:HH:mm:ss} - Dead (state not accessible)");
                lst.TopIndex = lst.Items.Count - 1;
                return;
            }

            if (!isAlive)
            {
                lblBg.Text = "IsBackground: -";
                lblAlive.Text = "IsAlive: false";
                lblState.Text = "State: Dead";
                lst.Items.Add($"{DateTime.Now:HH:mm:ss} - Dead");
                lst.TopIndex = lst.Items.Count - 1;
                return;
            }

            bool isBg = t.IsBackground;
            lblBg.Text = $"IsBackground: {isBg}";
            lblAlive.Text = $"IsAlive: {isAlive}";
            lblState.Text = $"State: {t.ThreadState}";
            lst.Items.Add($"{DateTime.Now:HH:mm:ss} - {t.ThreadState}, IsBackground={isBg}, IsAlive={isAlive}");
            lst.TopIndex = lst.Items.Count - 1;
        }

        void btn1Start_Click(object sender, EventArgs e)
        {
            // Если поток уже существует и ещё живой — просто ничего не делаем,
            // чтобы не плодить новые «плюсовые» потоки поверх старого.
            if (t1 != null && t1.IsAlive)
            {
                UpdateThreadInfo(t1, lbl1Bg, lbl1Alive, lbl1State, lst1States);
                return;
            }

            t1 = new Thread(Work1);
            t1.Name = "Увеличитель";
            UpdateThreadInfo(t1, lbl1Bg, lbl1Alive, lbl1State, lst1States);
            t1.Start();
            UpdateThreadInfo(t1, lbl1Bg, lbl1Alive, lbl1State, lst1States);
        }

        void btn1Suspend_Click(object sender, EventArgs e)
        {
            if (t1 != null && t1.IsAlive)
            {
                t1.Suspend();
                UpdateThreadInfo(t1, lbl1Bg, lbl1Alive, lbl1State, lst1States);
            }
        }

        void btn1Resume_Click(object sender, EventArgs e)
        {
            if (t1 != null && t1.IsAlive)
            {
                t1.Resume();
                UpdateThreadInfo(t1, lbl1Bg, lbl1Alive, lbl1State, lst1States);
            }
        }

        void btn1Join_Click(object sender, EventArgs e)
        {
            if (t1 != null && t1.IsAlive)
            {
                t1.Join();
                UpdateThreadInfo(t1, lbl1Bg, lbl1Alive, lbl1State, lst1States);
            }
        }

        void btn1Abort_Click(object sender, EventArgs e)
        {
            if (t1 != null && t1.IsAlive)
            {
                t1.Abort();
                // Дадим потоку чуть-чуть времени корректно завершиться,
                // чтобы IsAlive успел стать false.
                Thread.Sleep(50);
                UpdateThreadInfo(t1, lbl1Bg, lbl1Alive, lbl1State, lst1States);
            }
        }

        void btn1Interrupt_Click(object sender, EventArgs e)
        {
            if (t1 != null && t1.IsAlive)
            {
                t1.Interrupt();
                UpdateThreadInfo(t1, lbl1Bg, lbl1Alive, lbl1State, lst1States);
            }
        }

        void btn1BgToggle_Click(object sender, EventArgs e)
        {
            if (t1 == null) return;
            t1.IsBackground = !t1.IsBackground;
            UpdateThreadInfo(t1, lbl1Bg, lbl1Alive, lbl1State, lst1States);
        }

        void btn2Start_Click(object sender, EventArgs e)
        {
            if (t2 != null && t2.IsAlive)
            {
                UpdateThreadInfo(t2, lbl2Bg, lbl2Alive, lbl2State, lst2States);
                return;
            }

            t2 = new Thread(Work2);
            t2.Name = "Уменьшатель";
            UpdateThreadInfo(t2, lbl2Bg, lbl2Alive, lbl2State, lst2States);
            t2.Start();
            UpdateThreadInfo(t2, lbl2Bg, lbl2Alive, lbl2State, lst2States);
        }

        void btn2Suspend_Click(object sender, EventArgs e)
        {
            if (t2 != null && t2.IsAlive)
            {
                t2.Suspend();
                UpdateThreadInfo(t2, lbl2Bg, lbl2Alive, lbl2State, lst2States);
            }
        }

        void btn2Resume_Click(object sender, EventArgs e)
        {
            if (t2 != null && t2.IsAlive)
            {
                t2.Resume();
                UpdateThreadInfo(t2, lbl2Bg, lbl2Alive, lbl2State, lst2States);
            }
        }

        void btn2Join_Click(object sender, EventArgs e)
        {
            if (t2 != null && t2.IsAlive)
            {
                t2.Join();
                UpdateThreadInfo(t2, lbl2Bg, lbl2Alive, lbl2State, lst2States);
            }
        }

        void btn2Abort_Click(object sender, EventArgs e)
        {
            if (t2 != null && t2.IsAlive)
            {
                t2.Abort();
                Thread.Sleep(50);
                UpdateThreadInfo(t2, lbl2Bg, lbl2Alive, lbl2State, lst2States);
            }
        }

        void btn2Interrupt_Click(object sender, EventArgs e)
        {
            if (t2 != null && t2.IsAlive)
            {
                t2.Interrupt();
                UpdateThreadInfo(t2, lbl2Bg, lbl2Alive, lbl2State, lst2States);
            }
        }

        void btn2BgToggle_Click(object sender, EventArgs e)
        {
            if (t2 == null) return;
            t2.IsBackground = !t2.IsBackground;
            UpdateThreadInfo(t2, lbl2Bg, lbl2Alive, lbl2State, lst2States);
        }

        void btnReset_Click(object sender, EventArgs e)
        {
            counter = 0;
            lbl.Text = "0";
            try
            {
                if (t1 != null && t1.IsAlive)
                {
                    t1.Abort();
                    UpdateThreadInfo(t1, lbl1Bg, lbl1Alive, lbl1State, lst1States);
                }
                if (t2 != null && t2.IsAlive)
                {
                    t2.Abort();
                    UpdateThreadInfo(t2, lbl2Bg, lbl2Alive, lbl2State, lst2States);
                }
            }
            catch { }
        }
    }
}
