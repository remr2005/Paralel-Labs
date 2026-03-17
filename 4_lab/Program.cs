using System;
using System.Threading;
using System.Diagnostics;
using System.Runtime.InteropServices;

// Ограничиваем выполнение на одном ядре (первом),
// чтобы поведение приоритетов было ближе к теоретическому.
if (!RuntimeInformation.IsOSPlatform(OSPlatform.OSX)) // на Mono/Windows/Linux работает через ProcessorAffinity
{
    try
    {
        Process.GetCurrentProcess().ProcessorAffinity = (IntPtr)1; 
    }
    catch
    {
       Console.WriteLine("Ошибка при ограничении выполнения на одном ядре");
    }
}

Thread th1, th2, th3, th4, th5;
object locker = new object();

th1 = new Thread(Print1);
th2 = new Thread(Print2);
th3 = new Thread(Print3);
th4 = new Thread(Print4);
th5 = new Thread(Print5);

th1.Priority = ThreadPriority.Lowest;
th2.Priority = ThreadPriority.BelowNormal;
th3.Priority = ThreadPriority.Normal;
th4.Priority = ThreadPriority.AboveNormal;
th5.Priority = ThreadPriority.Highest;

th1.Start();
th2.Start();
th3.Start();
th4.Start();
th5.Start();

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

void Print4()
{
    PrintAll("Я 4 поток", ConsoleColor.Yellow);
}

void Print5()
{
    PrintAll("Я 5 поток", ConsoleColor.Magenta);
}

void PrintAll(string msg, ConsoleColor color)
{
    for (int i = 0; i < 1; i++)
    {
        lock (locker)
        {
            Console.ForegroundColor = color;
            Console.WriteLine(msg);
        }
    }

    Console.ResetColor();
}
