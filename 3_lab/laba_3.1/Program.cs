using System;
using System.Threading;
using System.Collections.Generic;

const int MAX_ITERATIONS = 100;
int[] completedThreads = new int[1];
List<string> results = new List<string>();
object lockObject = new object();

object resource1 = new object();
object resource2 = new object();

Thread thread1 = new Thread(ThreadWithResources1);
Thread thread2 = new Thread(ThreadWithResources2);
Thread thread3 = new Thread(NormalThread);

thread1.Priority = ThreadPriority.Highest;
thread2.Priority = ThreadPriority.AboveNormal;
thread3.Priority = ThreadPriority.Normal;

thread1.Start();
thread2.Start();
thread3.Start();

thread1.Join();
thread2.Join();
thread3.Join();

foreach (string result in results)
{
    Console.WriteLine(result);
}

Console.ReadKey();

void ThreadWithResources1()
{
    int threadId = 1;
    ConsoleColor color = ConsoleColor.Red;

    PrintColored("Поток " + threadId + " начал работу", color);
    lock (resource1)
    {
        PrintColored("Поток " + threadId + " захватил resource1", color);
        Thread.Sleep(50);
        PrintColored("Поток " + threadId + " пытается захватить resource2...", color);

        lock (resource2)
        {
            PrintColored("Поток " + threadId + " захватил resource2", color);
            DoWork(threadId, color);
        }
    }
}

void ThreadWithResources2()
{
    int threadId = 2;
    ConsoleColor color = ConsoleColor.Green;

    PrintColored("Поток " + threadId + " начал работу", color);
    lock (resource2)
    {
        PrintColored("Поток " + threadId + " захватил resource1", color);
        Thread.Sleep(50);
        PrintColored("Поток " + threadId + " пытается захватить resource2...", color);

        lock (resource1)
        {
            PrintColored("Поток " + threadId + " захватил resource2", color);
            DoWork(threadId, color);
        }
    }
}

void NormalThread()
{
    int threadId = 3;
    ConsoleColor color = ConsoleColor.Blue;

    PrintColored("Поток " + threadId + " начал работу", color);
    DoWork(threadId, color);
}

void DoWork(int threadId, ConsoleColor color)
{
    Random rand = new Random(threadId + Environment.TickCount);

    for (int iteration = 1; iteration <= MAX_ITERATIONS; iteration++)
    {
        PrintColored(
            "Поток " + threadId +
            " (" + Thread.CurrentThread.Priority + ")" +
            " - итерация " + iteration + "/" + MAX_ITERATIONS,
            color
        );

        for (int i = 0; i < 5000; i++)
        {
            double calc = Math.Sin(rand.NextDouble()) * Math.Cos(rand.NextDouble());
        }
    }

    int order = Interlocked.Increment(ref completedThreads[0]);

    lock (lockObject)
    {
        results.Add(
            "Поток " + threadId +
            " (" + Thread.CurrentThread.Priority + ")" +
            " завершился " + order +
            " порядковым номером"
        );
    }
}

void PrintColored(string message, ConsoleColor color)
{
    Console.ForegroundColor = color;
    Console.WriteLine(message);
    Console.ResetColor();
}