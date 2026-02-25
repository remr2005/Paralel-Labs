using System;
using System.Threading;
Thread th1, th2, th3;

th1 = new Thread(Print1);
th2 = new Thread(Print2);
th3 = new Thread(Print3);

th1.Priority = ThreadPriority.Lowest;
th2.Priority = ThreadPriority.Normal;
th3.Priority = ThreadPriority.Highest;

th1.Start();
th2.Start();
th3.Start();

void Print1()
{
    PrintAll("Я 1 поток", ConsoleColor.Red);
}

void Print2()
{
    PrintAll("Я 2 поток", ConsoleColor.Blue);
}

void Print3()
{
    PrintAll("Я 3 поток", ConsoleColor.Green);
}

void PrintAll(string msg, ConsoleColor color)
{
    for (int i = 0; i < 10000;  i++)
    {
        Console.ForegroundColor = color;
        Console.WriteLine(msg);
    }

    Console.ResetColor();
}
