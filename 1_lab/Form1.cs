using System;
using System.Threading;
using System.Windows.Forms;

namespace Lab1
{
#pragma warning disable 0618
    public class Form1 : Form
    {
        int counter = 0;
        Thread t1, t2;
        Label lbl;

        public Form1()
        {
            Text = "Лаб 1 — Thread";
            Size = new System.Drawing.Size(540, 220);
            FormBorderStyle = FormBorderStyle.FixedSingle;

            lbl = new Label { Text = "0", Location = new System.Drawing.Point(12, 10), AutoSize = true, Font = new System.Drawing.Font("Arial", 14F) };
            Controls.Add(lbl);

            int y = 40;
            AddRow("Поток 1 (++)", y, out Button start1, out Button susp1, out Button res1, out Button join1, out Button abort1, out Button intr1);
            start1.Click += btn1Start_Click;
            susp1.Click += btn1Suspend_Click;
            res1.Click += btn1Resume_Click;
            join1.Click += btn1Join_Click;
            abort1.Click += btn1Abort_Click;
            intr1.Click += btn1Interrupt_Click;

            y = 95;
            AddRow("Поток 2 (--)", y, out Button start2, out Button susp2, out Button res2, out Button join2, out Button abort2, out Button intr2);
            start2.Click += btn2Start_Click;
            susp2.Click += btn2Suspend_Click;
            res2.Click += btn2Resume_Click;
            join2.Click += btn2Join_Click;
            abort2.Click += btn2Abort_Click;
            intr2.Click += btn2Interrupt_Click;

            var btnReset = new Button { Text = "Сброс", Location = new System.Drawing.Point(12, 150), Size = new System.Drawing.Size(60, 25) };
            btnReset.Click += btnReset_Click;
            Controls.Add(btnReset);
        }

        void AddRow(string title, int y, out Button start, out Button susp, out Button res, out Button join, out Button abort, out Button intr)
        {
            var grp = new GroupBox { Text = title, Location = new System.Drawing.Point(12, y), Size = new System.Drawing.Size(520, 55) };
            int x = 8;
            start = Btn(grp, ref x, 20, "Start");
            susp = Btn(grp, ref x, 20, "Suspend");
            res = Btn(grp, ref x, 20, "Resume");
            x = 8;
            join = Btn(grp, ref x, 38, "Join");
            abort = Btn(grp, ref x, 38, "Abort");
            intr = Btn(grp, ref x, 38, "Interrupt");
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

        void btn1Start_Click(object sender, EventArgs e)
        {
            t1 = new Thread(Work1);
            t1.Start();
        }

        void btn1Suspend_Click(object sender, EventArgs e)
        {
            if (t1 != null && t1.IsAlive) t1.Suspend();
        }

        void btn1Resume_Click(object sender, EventArgs e)
        {
            if (t1 != null && t1.IsAlive) t1.Resume();
        }

        void btn1Join_Click(object sender, EventArgs e)
        {
            if (t1 != null && t1.IsAlive) t1.Join();
        }

        void btn1Abort_Click(object sender, EventArgs e)
        {
            if (t1 != null && t1.IsAlive) t1.Abort();
        }

        void btn1Interrupt_Click(object sender, EventArgs e)
        {
            if (t1 != null && t1.IsAlive) t1.Interrupt();
        }

        void btn2Start_Click(object sender, EventArgs e)
        {
            t2 = new Thread(Work2);
            t2.Start();
        }

        void btn2Suspend_Click(object sender, EventArgs e)
        {
            if (t2 != null && t2.IsAlive) t2.Suspend();
        }

        void btn2Resume_Click(object sender, EventArgs e)
        {
            if (t2 != null && t2.IsAlive) t2.Resume();
        }

        void btn2Join_Click(object sender, EventArgs e)
        {
            if (t2 != null && t2.IsAlive) t2.Join();
        }

        void btn2Abort_Click(object sender, EventArgs e)
        {
            if (t2 != null && t2.IsAlive) t2.Abort();
        }

        void btn2Interrupt_Click(object sender, EventArgs e)
        {
            if (t2 != null && t2.IsAlive) t2.Interrupt();
        }

        void btnReset_Click(object sender, EventArgs e)
        {
            counter = 0;
            lbl.Text = "0";
            try
            {
                if (t1 != null && t1.IsAlive) t1.Abort();
                if (t2 != null && t2.IsAlive) t2.Abort();
            }
            catch { }
        }
    }
#pragma warning restore 0618
}
