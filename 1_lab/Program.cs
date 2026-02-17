using System;
using System.Threading;


var t1 = new Thread(() => PrintMessages(1));
var t2 = new Thread(() => PrintMessages(2));
var t3 = new Thread(() => PrintMessages(3));

t1.Start();
t2.Start();
t3.Start();

t1.Join();
t2.Join();
t3.Join();

Console.ResetColor();

static ConsoleColor GetColor(int threadNum) => threadNum switch
{
    1 => ConsoleColor.Red,
    2 => ConsoleColor.Blue,
    3 => ConsoleColor.Green,
    _ => ConsoleColor.White
};

static void PrintMessages(int threadNum)
{
    for (int i = 0; i < 1000; i++)
    {

            Console.ForegroundColor = GetColor(threadNum);
            Console.WriteLine($"Я поток {threadNum}");
    }
}
