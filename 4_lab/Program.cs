using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;

const long upperBound = 10000000000;
long totalSum = 0;
object sumLock = new object();

int prCount = Environment.ProcessorCount;
List<Tuple<long, long>> bounds = [];
List<Thread> threads = [];
long portion = upperBound / prCount;
long curBound = 0;

for (int i = 0; i < prCount; i++)
{
    long nextBound = (upperBound - curBound <= portion + 1) ? upperBound : curBound + portion;
    bounds.Add(new Tuple<long, long>(curBound + 1, nextBound));
    curBound = nextBound;
}

Stopwatch sw = new Stopwatch();
sw.Start();
for (long i = 0; i <= upperBound; i++)
{
    totalSum += i;
}
sw.Stop();
Console.WriteLine("Общая сумма (Single thread): " + totalSum + " Время выполнения: " + sw.ElapsedMilliseconds + " ms");

totalSum = 0;
sw = new Stopwatch();
sw.Start();
for (int i = 0; i < prCount; i++)
{
    threads.Add(new Thread(SumNumRange));
}
for (int i = 0; i < prCount; i++)
{
    threads[i].Start(bounds[i]);
}
foreach (Thread t in threads)
{
    t.Join();
}
sw.Stop();
Console.WriteLine("Общая сумма (Raw threads): " + totalSum + " Время выполнения: " + sw.ElapsedMilliseconds + " ms");

totalSum = 0;
sw = new Stopwatch();
sw.Start();
Parallel.For(0, prCount, i =>
{
    SumNumRange(bounds[i]);
});
sw.Stop();
Console.WriteLine("Общая сумма (Parallel.For): " + totalSum + " Время выполнения: " + sw.ElapsedMilliseconds + " ms");

void SumNumRange(object b)
{
    Tuple<long, long> localBounds = (Tuple<long, long>)b;
    long sum = 0;
    for (long j = localBounds.Item1; j <= localBounds.Item2; j++)
    {
        sum += j;
    }
    lock (sumLock)
    {
        totalSum += sum;
    }
}