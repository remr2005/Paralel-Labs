using System;
using System.Threading;

var t1 = new Thread(PrintFirst);
var t2 = new Thread(PrintSecond);
var t3 = new Thread(PrintThird);

t1.Priority = ThreadPriority.Highest;
t2.Priority = ThreadPriority.Normal;
t3.Priority = ThreadPriority.Normal;

t1.Start();
t2.Start();
t3.Start();



Console.ResetColor();

static void PrintFirst()
{
    for (int i = 0; i < 10000; i++)
    {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Я 1 поток");
    }

}

static void PrintSecond()
{
    for (int i = 0; i < 10000; i++)
    {
            Console.ForegroundColor = ConsoleColor.Blue;
            Console.WriteLine("Я 2 поток");
    }
}

static void PrintThird()
{
    for (int i = 0; i < 10000; i++)
    {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("Я 3 поток");
    }
}
