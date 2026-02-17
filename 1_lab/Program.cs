using System;
using System.Threading;

var colors = new[] { ConsoleColor.White, ConsoleColor.Red, ConsoleColor.Blue, ConsoleColor.Green };
var lockObj = new object();

var t1 = new Thread(() => PrintMessages(1, colors, lockObj));
var t2 = new Thread(() => PrintMessages(2, colors, lockObj));
var t3 = new Thread(() => PrintMessages(3, colors, lockObj));

t1.Start();
t2.Start();
t3.Start();

t1.Join();
t2.Join();
t3.Join();

Console.ResetColor();

static void PrintMessages(int threadNum, ConsoleColor[] colors, object lockObj)
{
    for (int i = 0; i < 1000; i++)
    {
        lock (lockObj)
        {
            Console.ForegroundColor = colors[threadNum];
            Console.WriteLine($"Я поток {threadNum}");
        }
    }
}
