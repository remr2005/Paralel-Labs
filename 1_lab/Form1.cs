using System;
using System.Threading;
using System.Windows.Forms;

namespace Lab1
{
    public partial class Form1 : Form
    {
        // Глобальная переменная (по заданию)
        private int _counter;
        private readonly object _counterLock = new object();

        private Thread _thread1; // увеличивает
        private Thread _thread2; // уменьшает

        private volatile bool _run1 = true;
        private volatile bool _run2 = true;

        public Form1()
        {
            InitializeComponent();
            _counter = 0;
            CreateThreads();
        }

        private void CreateThreads()
        {
            if (_thread1 == null || !_thread1.IsAlive)
                _thread1 = new Thread(WorkerIncrease) { Name = "Поток 1 (++)" };
            if (_thread2 == null || !_thread2.IsAlive)
                _thread2 = new Thread(WorkerDecrease) { Name = "Поток 2 (--)" };
        }

        private void WorkerIncrease()
        {
            while (_run1)
            {
                try
                {
                    lock (_counterLock)
                    {
                        _counter++;
                        UpdateLabel();
                    }
                    Thread.Sleep(50);
                }
                catch (ThreadInterruptedException)
                {
                    SafeAppendLog("Поток 1: получен Interrupt");
                }
                catch (ThreadAbortException)
                {
                    SafeAppendLog("Поток 1: Abort");
                    Thread.ResetAbort();
                    return;
                }
            }
        }

        private void WorkerDecrease()
        {
            while (_run2)
            {
                try
                {
                    lock (_counterLock)
                    {
                        _counter--;
                        UpdateLabel();
                    }
                    Thread.Sleep(50);
                }
                catch (ThreadInterruptedException)
                {
                    SafeAppendLog("Поток 2: получен Interrupt");
                }
                catch (ThreadAbortException)
                {
                    SafeAppendLog("Поток 2: Abort");
                    Thread.ResetAbort();
                    return;
                }
            }
        }

        private void UpdateLabel()
        {
            if (lblValue.InvokeRequired)
                lblValue.Invoke(new Action(UpdateLabel));
            else
                lblValue.Text = _counter.ToString();
        }

        private void SafeAppendLog(string text)
        {
            if (txtLog.InvokeRequired)
                txtLog.Invoke(new Action<string>(s => txtLog.AppendText(s + "\r\n")), text);
            else
                txtLog.AppendText(text + "\r\n");
        }

        // --- Поток 1 ---
#pragma warning disable 0618
        private void btn1Start_Click(object sender, EventArgs e)
        {
            _run1 = true;
            if (_thread1 == null || !_thread1.IsAlive)
                _thread1 = new Thread(WorkerIncrease) { Name = "Поток 1 (++)" };
            _thread1.Start();
            SafeAppendLog("Поток 1: Start()");
        }

        private void btn1Suspend_Click(object sender, EventArgs e)
        {
            if (_thread1 != null && _thread1.IsAlive)
            {
                _thread1.Suspend();
                SafeAppendLog("Поток 1: Suspend()");
            }
        }

        private void btn1Resume_Click(object sender, EventArgs e)
        {
            if (_thread1 != null && _thread1.IsAlive)
            {
                _thread1.Resume();
                SafeAppendLog("Поток 1: Resume()");
            }
        }

        private void btn1Join_Click(object sender, EventArgs e)
        {
            if (_thread1 != null && _thread1.IsAlive)
            {
                SafeAppendLog("Поток 1: Join() — форма заблокируется до завершения потока");
                _thread1.Join();
                SafeAppendLog("Поток 1: Join() завершён");
            }
        }

        private void btn1Abort_Click(object sender, EventArgs e)
        {
            if (_thread1 != null && _thread1.IsAlive)
            {
                _thread1.Abort();
                SafeAppendLog("Поток 1: Abort()");
            }
        }

        private void btn1Interrupt_Click(object sender, EventArgs e)
        {
            if (_thread1 != null && _thread1.IsAlive)
            {
                _thread1.Interrupt();
                SafeAppendLog("Поток 1: Interrupt()");
            }
        }

        // --- Поток 2 ---
        private void btn2Start_Click(object sender, EventArgs e)
        {
            _run2 = true;
            if (_thread2 == null || !_thread2.IsAlive)
                _thread2 = new Thread(WorkerDecrease) { Name = "Поток 2 (--)" };
            _thread2.Start();
            SafeAppendLog("Поток 2: Start()");
        }

        private void btn2Suspend_Click(object sender, EventArgs e)
        {
            if (_thread2 != null && _thread2.IsAlive)
            {
                _thread2.Suspend();
                SafeAppendLog("Поток 2: Suspend()");
            }
        }

        private void btn2Resume_Click(object sender, EventArgs e)
        {
            if (_thread2 != null && _thread2.IsAlive)
            {
                _thread2.Resume();
                SafeAppendLog("Поток 2: Resume()");
            }
        }

        private void btn2Join_Click(object sender, EventArgs e)
        {
            if (_thread2 != null && _thread2.IsAlive)
            {
                SafeAppendLog("Поток 2: Join() — форма заблокируется");
                _thread2.Join();
                SafeAppendLog("Поток 2: Join() завершён");
            }
        }

        private void btn2Abort_Click(object sender, EventArgs e)
        {
            if (_thread2 != null && _thread2.IsAlive)
            {
                _thread2.Abort();
                SafeAppendLog("Поток 2: Abort()");
            }
        }

        private void btn2Interrupt_Click(object sender, EventArgs e)
        {
            if (_thread2 != null && _thread2.IsAlive)
            {
                _thread2.Interrupt();
                SafeAppendLog("Поток 2: Interrupt()");
            }
        }
#pragma warning restore 0618

        private void btnReset_Click(object sender, EventArgs e)
        {
            _run1 = false;
            _run2 = false;
            try
            {
                if (_thread1 != null && _thread1.IsAlive) _thread1.Abort();
                if (_thread2 != null && _thread2.IsAlive) _thread2.Abort();
            }
            catch { }
            _thread1 = null;
            _thread2 = null;
            CreateThreads();
            lock (_counterLock) { _counter = 0; }
            lblValue.Text = "0";
            txtLog.Clear();
            SafeAppendLog("Счётчик и потоки сброшены.");
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _run1 = false;
            _run2 = false;
            try { _thread1?.Abort(); _thread2?.Abort(); } catch { }
            base.OnFormClosing(e);
        }
    }
}
